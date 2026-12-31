using System;using System.Collections.Generic;using System.Linq;using System.Windows;using System.Windows.Automation;using System.Windows.Controls;using System.Windows.Media;
namespace Psychotic{
/// Картинка устройства: размеры заданы в условных клетках и растягиваются по ширине. Каждая деталь настоящая кнопка: работает и с клавиатуры, и с экранным диктором
class Board:Panel{
 readonly double w,h;readonly Dictionary<UIElement,Rect> at=new Dictionary<UIElement,Rect>();public Action<DrawingContext> Back;public double MaxUnit=46;
 public Board(double w,double h){this.w=w;this.h=h;}
 public T Add<T>(T e,double x,double y,double ew,double eh)where T:UIElement{at[e]=new Rect(x,y,ew,eh);Children.Add(e);return e;}
 double U(double width){return Math.Min(MaxUnit,double.IsInfinity(width)?MaxUnit:width/w);}
 protected override Size MeasureOverride(Size s){double u=U(s.Width);foreach(UIElement e in Children)e.Measure(new Size(at[e].Width*u,at[e].Height*u));return new Size(w*u,h*u);}
 protected override Size ArrangeOverride(Size s){double u=U(s.Width);foreach(UIElement e in Children){var r=at[e];e.Arrange(new Rect(r.X*u,r.Y*u,r.Width*u,r.Height*u));}return s;}
 protected override void OnRender(DrawingContext d){d.DrawRectangle(Brushes.Transparent,null,new Rect(RenderSize));if(Back==null)return;double u=U(ActualWidth);d.PushTransform(new ScaleTransform(u,u));Back(d);d.Pop();}
}
/// Клавиатура, мышь и геймпад с отметками, что занято
class DeviceViews{
 public static readonly Brush Free=Look.B("#16121E"),Used=Look.B("#4A3E61"),Mine=Look.B("#E4D8FF"),DarkInk=Look.B("#16121E"),Body=Look.B("#2B2338"),BodyEdge=Look.B("#4A3E61");
 readonly Dictionary<string,Button> keys=new Dictionary<string,Button>();readonly Action<string> click;readonly Style style;readonly bool ru;
 public DeviceViews(Style style,bool ru,Action<string> click){this.style=style;this.ru=ru;this.click=click;}
 Button Key(string code,string text,string name,double font,double corner){var t=new TextBlock{Text=text,FontSize=font,TextAlignment=TextAlignment.Center,TextTrimming=TextTrimming.None,Margin=new Thickness(-6)};
  var b=new Button{Style=style,Content=t,Padding=new Thickness(0),Margin=new Thickness(corner>=6||font<9?.5:1.5),HorizontalContentAlignment=HorizontalAlignment.Center};AutomationProperties.SetName(b,name);b.Click+=(o,e)=>click(code);keys[code]=b;return b;}
 /// Цвет по назначению: те же пять групп, что в описаниях действий
 public static readonly Dictionary<char,Brush> Fill=new Dictionary<char,Brush>{{'f',Look.B("#CF3F38")},{'t',Look.B("#F2C230")},{'m',Look.B("#74D08A")},{'v',Look.B("#5CC3E8")},{'o',Look.B("#6B5A8C")}};
 public static readonly Brush Combo=Look.B("#2B2338"),ComboEdge=Look.B("#8F80AD");
 static Brush InkOn(char c){return c=='f'||c=='o'?Look.Ink:DarkInk;}
 /// Вид детали: f t m v o цвет назначения, + только в сочетаниях, 0 свободна, * выбрана щелчком и удерживается, - не сочетается с выбранной
 public void Paint(Func<string,char> look,Func<string,string> tip,ICollection<string> mine,string picked){foreach(var k in keys){char c=look(k.Key);var b=k.Value;Brush f;bool own=mine.Contains(k.Key)&&c!='-',on=k.Key==picked;
   b.Background=Fill.TryGetValue(c,out f)?f:c=='*'?Mine:c=='+'?Combo:Free;b.Foreground=f!=null?InkOn(c):c=='*'?DarkInk:c=='+'?Look.Ink:Look.Soft;b.BorderBrush=on?Look.Warn:own?Brushes.White:c=='+'?ComboEdge:f??Used;b.BorderThickness=new Thickness(on||own?2.5:1.5);b.Opacity=c=='-'?.4:1;
   var s=tip(k.Key);b.ToolTip=new TextBlock{TextWrapping=TextWrapping.Wrap,MaxWidth=360,Text=AutomationProperties.GetName(b)+"\n"+s};AutomationProperties.SetHelpText(b,s);}}
 public Board Keyboard(){var b=new Board(22.5,6.25);foreach(var k in KeyName.Board){string t=k.Name;b.Add(Key("k"+k.Code,t,KeyName.Key(k.Code,ru),t.Length>3?9:t.Length>2?10:12,5),k.X,k.Y,k.W,k.H);}return b;}
 public Board Mouse(){var b=new Board(8,11){MaxUnit=24};
  b.Back=d=>{var p=Look.P(BodyEdge,.08);d.DrawRoundedRectangle(Body,p,new Rect(1.2,.3,5.8,10.4),2.9,2.9);d.DrawLine(p,new Point(1.2,4.6),new Point(7,4.6));};
  b.Add(Key("m0",ru?"Лев.":"Left",KeyName.Mouse(0,ru),11,14),1.35,.45,2.05,4);b.Add(Key("m1",ru?"Прав.":"Right",KeyName.Mouse(1,ru),11,14),4.8,.45,2.05,4);
  b.Add(Key("m5","▲",KeyName.Mouse(5,ru),9,5),3.45,.6,1.3,1.15);b.Add(Key("m2","●",KeyName.Mouse(2,ru),9,5),3.45,1.75,1.3,1.4);b.Add(Key("m6","▼",KeyName.Mouse(6,ru),9,5),3.45,3.15,1.3,1.15);
  b.Add(Key("m4","4",KeyName.Mouse(4,ru),11,5),.35,4.8,1.3,1.7);b.Add(Key("m3","3",KeyName.Mouse(3,ru),11,5),.35,6.5,1.3,1.7);
  b.Add(Key("M0","↔",ru?"Движение мыши влево и вправо":"Mouse movement left and right",15,5),2.6,6,3,1.4);b.Add(Key("M1","↕",ru?"Движение мыши вверх и вниз":"Mouse movement up and down",15,5),2.6,7.5,3,1.4);return b;}
 static Geometry pad;static Geometry PadBody(){if(pad==null){pad=Geometry.Parse("M 4.6,2.1 C 6,1.75 10,1.75 11.4,2.1 C 12.6,2 14,2.4 14.5,3.6 C 15.3,5.6 15.9,8 15.7,9.7 C 15.5,11 13.9,11.1 13.1,10 C 12.4,9 11.9,8.4 11,8.3 L 5,8.3 C 4.1,8.4 3.6,9 2.9,10 C 2.1,11.1 0.5,11 0.3,9.7 C 0.1,8 0.7,5.6 1.5,3.6 C 2,2.4 3.4,2 4.6,2.1 Z");pad.Freeze();}return pad;}
 /// Коды геймпада: B и название кнопки; оси: X и название оси
 public Board Gamepad(bool sony){var b=new Board(16,11.2){MaxUnit=30};b.Back=d=>{d.DrawGeometry(Body,Look.P(BodyEdge,.08),PadBody());d.DrawEllipse(Free,Look.P(BodyEdge,.08),new Point(5.7,6.7),1.35,1.35);d.DrawEllipse(Free,Look.P(BodyEdge,.08),new Point(10.3,6.7),1.35,1.35);};
  Action<string,string,double,double,double,double,double> k=(s,t,x,y,w,h,c)=>b.Add(Key("B"+s,t,KeyName.Nice(s,ru),t.Length>2?8.5:11,c),x,y,w,h);
  k("L2","L2",2.1,.05,2.3,1.05,6);k("L1","L1",2.1,1.1,2.3,.85,5);k("R2","R2",11.6,.05,2.3,1.05,6);k("R1","R1",11.6,1.1,2.3,.85,5);
  k("DU","↑",2.75,3.05,1,1,4);k("DL","←",1.8,3.95,1,1,4);k("DR","→",3.7,3.95,1,1,4);k("DD","↓",2.75,4.85,1,1,4);
  k("Triangle","△",12.25,3.0,1.1,1.1,20);k("Square","□",11.25,3.95,1.1,1.1,20);k("Circle","○",13.25,3.95,1.1,1.1,20);k("Cross","✕",12.25,4.9,1.1,1.1,20);
  k("Share","",4.75,2.5,.65,1.05,8);k("Options","",10.6,2.5,.65,1.05,8);if(sony){k("TouchClick",ru?"Тачпад":"Touch",5.65,2.35,4.7,2.35,8);k("PS","PS",7.4,6.2,1.2,1,12);}
  k("L3","L3",4.9,5.9,1.6,1.6,30);k("R3","R3",9.5,5.9,1.6,1.6,30);return b;}
}
/// Отклик оси в игре: по горизонтали движение ручки, по вертикали ответ
class AxisCurve:FrameworkElement{public Func<double,double> F;public bool Zero;
 protected override void OnRender(DrawingContext d){double w=ActualWidth,h=ActualHeight,p=10;d.DrawRoundedRectangle(Look.Bg,null,new Rect(0,0,w,h),5,5);if(F==null)return;Func<double,Point> at=x=>new Point(p+(x+1)/2*(w-2*p),h/2-F(x)*(h/2-p));
  var g=Look.P(Look.Track,1);d.DrawLine(g,new Point(p,h/2),new Point(w-p,h/2));d.DrawLine(g,new Point(w/2,p),new Point(w/2,h-p));var c=new StreamGeometry();using(var q=c.Open()){q.BeginFigure(at(-1),false,false);for(int i=1;i<=100;i++)q.LineTo(at(-1+i/50.0),true,false);}c.Freeze();d.DrawGeometry(null,Look.P(Look.Axis[2],2),c);}
}
}
