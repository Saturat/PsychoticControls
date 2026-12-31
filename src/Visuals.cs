using System;using System.Windows;using System.Windows.Media;
namespace Psychotic{
static class Look{
 public static Brush B(string c){var b=(SolidColorBrush)new BrushConverter().ConvertFromString(c);b.Freeze();return b;}
 public static readonly Brush[] Axis={B("#FF5C8A"),B("#FFB547"),B("#4FD1C5")};public static readonly Brush Track=B("#3B314D"),Ink=B("#F1ECF7"),Soft=B("#B3A8C4"),Bg=B("#16121E"),Good=B("#7BE0A3"),Warn=B("#FFB547"),Bad=B("#FF7A7A");
 public static readonly FontFamily Head=new FontFamily("Bahnschrift, Segoe UI");
 public static Pen P(Brush b,double w,bool round=true){var p=new Pen(b,w);if(round)p.StartLineCap=p.EndLineCap=PenLineCap.Round;p.Freeze();return p;}
}
/// Простая перспектива: взгляд пилота сверху и сзади. x вправо, y вверх, z вперёд от пилота
abstract class Scene:FrameworkElement{
 public double[] V=new double[3];public bool[] Off=new bool[3];public bool Hit;protected double F,Cx,Cy;
 string seen;/// Перерисовка только когда на экране правда что-то сдвинется
 public void Refresh(){var k=string.Join(" ",Math.Round(V[0],3),Math.Round(V[1],3),Math.Round(V[2],3),Off[0],Off[1],Off[2],Hit);if(k!=seen){seen=k;InvalidateVisual();}}
 static readonly System.Collections.Generic.Dictionary<string,Pen> pens=new System.Collections.Generic.Dictionary<string,Pen>();
 protected struct P3{public double X,Y,Z;public P3(double x,double y,double z){X=x;Y=y;Z=z;}}
 protected static double Clamp(double v){return Math.Max(-1,Math.Min(1,v));}
 /// Глаз зрителя: из этой точки построена перспектива
 protected static readonly P3 Eye=new P3(0,2.6,-3.4);
 protected static double Depth(P3 p){return(2.6-p.Y)*.516+(p.Z+3.4)*.856;}
 protected double Zoom(P3 p){return F/Depth(p);}
 protected Point At(P3 p){double k=Zoom(p);return new Point(Cx+p.X*k,Cy-((p.Y-2.6)*.856+(p.Z+3.4)*.516)*k);}
 protected Point At(double x,double y,double z){return At(new P3(x,y,z));}
 protected static Geometry Poly(params Point[] a){var g=new StreamGeometry();using(var q=g.Open()){q.BeginFigure(a[0],true,true);for(int i=1;i<a.Length;i++)q.LineTo(a[i],true,true);}g.Freeze();return g;}
 protected static Pen Soft(Brush b,double w){Pen p;var k=b.GetHashCode()+"/"+w;if(pens.TryGetValue(k,out p))return p;p=new Pen(b,w){LineJoin=PenLineJoin.Round,StartLineCap=PenLineCap.Round,EndLineCap=PenLineCap.Round};p.Freeze();return pens[k]=p;}
 protected static Brush Shade(string l,string m,string r){var b=new LinearGradientBrush();b.StartPoint=new Point(0,.5);b.EndPoint=new Point(1,.5);foreach(var s in new[]{new{c=l,o=0.0},new{c=m,o=.45},new{c=r,o=1.0}})b.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString(s.c),s.o));b.Freeze();return b;}
 protected static readonly Brush Plate=Look.B("#241D30"),Edge=Look.B("#4A3E61"),Dark=Look.B("#1B1625"),Grip=Shade("#7E6FA0","#665887","#524670"),Metal=Shade("#D9D0E6","#8F83A3","#4A4157"),Rubber=Shade("#4A3E61","#352B45","#1F1929");
}
/// Ручка самолёта: крен наклоняет вбок, тангаж на себя (плюс) и от себя (минус)
class StickView:Scene{
 protected override void OnRender(DrawingContext d){F=Math.Min(ActualHeight*1.78,ActualWidth*1.55);Cx=ActualWidth/2;Cy=ActualHeight*.53;
  double r=Off[0]?0:Clamp(V[0]),p=Off[1]?0:Clamp(V[1]);const double B=.98;
  // основание и две шкалы: спереди крен, справа тангаж
  d.DrawGeometry(Dark,Soft(Dark,8),Poly(At(-B,-.16,-B),At(B,-.16,-B),At(B,0,-B),At(-B,0,-B)));
  d.DrawGeometry(Plate,Soft(Hit?Look.Ink:Edge,Hit?2.5:1.5),Poly(At(-B,0,-B),At(B,0,-B),At(B,0,B),At(-B,0,B)));
  Scale(d,0,r,v=>At(v*.62,0,-.8));Scale(d,1,p,v=>At(.8,0,-v*.62));
  // ручка: свои оси «вправо», «вдоль», «вперёд»
  double tx=Math.Tan(r*27*Math.PI/180),tz=-Math.Tan(p*27*Math.PI/180),n=Math.Sqrt(tx*tx+1+tz*tz),m=Math.Sqrt(1+tx*tx);
  var up=new P3(tx/n,1/n,tz/n);var ri=new P3(1/m,-tx/m,0);var fw=new P3(ri.Y*up.Z-ri.Z*up.Y,ri.Z*up.X-ri.X*up.Z,ri.X*up.Y-ri.Y*up.X);
  Func<double,double,double,P3> L=(a,b,c)=>new P3(a*ri.X+b*up.X+c*fw.X,a*ri.Y+b*up.Y+c*fw.Y,a*ri.Z+b*up.Z+c*fw.Z);
  d.PushOpacity(Off[0]&&Off[1]?.4:1);
  // гофра: стопка колец, которая тянется за ручкой
  for(int i=0;i<7;i++){double h=i*.055,q=.44-i*.045;var c=Mix(L(0,h,0),h,i/7.0);d.DrawGeometry(i%2==0?Fold1:Fold2,null,Disc(c,q));}
  Tube(d,Metal,new[]{L(0,.36,0),L(0,.66,0)},new[]{.06,.06});
  // рукоятка: объёмное тело из четырёх сечений в глубину. Видны только грани, повёрнутые к зрителю, дальние рисуются первыми
  int N=Shape.Length;var v=new P3[4,N];for(int k=0;k<4;k++)for(int i=0;i<N;i++){var s=k==0||k==3?Inner[i]:Shape[i];v[k,i]=L(s.X,s.Y,Deep[k]);}
  var faces=new System.Collections.Generic.List<Tuple<double,Brush,Geometry>>();
  for(int k=0;k<3;k++)for(int i=0;i<N;i++){int j=(i+1)%N;P3 a=v[k,i],b=v[k,j],c=v[k+1,j],e=v[k+1,i];var w=Shape[j]-Shape[i];
   var nr=Cross(Sub(b,a),Sub(e,a));var o=L(w.Y,-w.X,0);if(Dot3(nr,o)<0)nr=new P3(-nr.X,-nr.Y,-nr.Z);var mid=new P3((a.X+b.X+c.X+e.X)/4,(a.Y+b.Y+c.Y+e.Y)/4,(a.Z+b.Z+c.Z+e.Z)/4);
   if(Dot3(nr,Sub(Eye,mid))<=0)continue;faces.Add(Tuple.Create(Depth(mid),Lit(nr),Poly(At(a),At(b),At(c),At(e))));}
  faces.Sort((a,b)=>b.Item1.CompareTo(a.Item1));foreach(var q in faces)d.DrawGeometry(q.Item2,Soft(q.Item2,1),q.Item3);
  var f=new Point[N];for(int i=0;i<N;i++)f[i]=At(v[0,i]);d.DrawGeometry(Grip,Soft(GripEdge,1),Poly(f));
  for(int i=0;i<4;i++)d.DrawLine(Soft(Side,2),At(L(-.05,.84+i*.075,Deep[0])),At(L(.055,.84+i*.075,Deep[0])));
  Dot(d,L(-.13,1.44,-.155),.068,Dark,Look.Ink);Dot(d,L(.1,1.48,-.155),.045,Look.Axis[0],null);Dot(d,L(.09,1.33,-.155),.035,Dark,null);d.Pop();}
 // контур рукоятки со стороны пилота: упор для ладони, хват, широкая головка
 static readonly Point[] Shape={new Point(-.15,.62),new Point(.19,.62),new Point(.25,.68),new Point(.23,.73),new Point(.11,.78),new Point(.10,1.12),new Point(.20,1.26),new Point(.21,1.52),new Point(.14,1.6),new Point(-.17,1.6),new Point(-.26,1.52),new Point(-.26,1.36),new Point(-.12,1.18),new Point(-.10,.78),new Point(-.18,.72),new Point(-.19,.66)};
 // сечения по глубине: у переднего и заднего контур меньше, отсюда скошенные кромки
 static readonly double[] Deep={-.15,-.1,.1,.15};static readonly Point[] Inner=Inset(Shape,.03);
 static Point[] Inset(Point[] a,double k){int n=a.Length;var r=new Point[n];for(int i=0;i<n;i++){Vector p=a[i]-a[(i+n-1)%n],q=a[(i+1)%n]-a[i];p.Normalize();q.Normalize();var m=new Vector(-p.Y-q.Y,p.X+q.X);r[i]=a[i]+m*(k/(1+p.X*q.X+p.Y*q.Y));}return r;}
 // свет сверху слева, со стороны пилота. Оттенки готовятся заранее: кисти на каждый кадр не создаются
 static readonly P3 Sun=new P3(-.5,.75,-.43);static readonly Brush[] Tones=MakeTones();
 static Brush[] MakeTones(){var r=new Brush[33];for(int i=0;i<33;i++){double t=i/32.0;r[i]=new SolidColorBrush(Color.FromRgb((byte)(70+t*113),(byte)(57+t*111),(byte)(98+t*113)));r[i].Freeze();}return r;}
 static Brush Lit(P3 n){double l=Math.Sqrt(Dot3(n,n));return Tones[l<1e-9?0:(int)Math.Round(32*Math.Max(0,Math.Min(1,.22+.78*Dot3(n,Sun)/l)))];}
 static P3 Sub(P3 a,P3 b){return new P3(a.X-b.X,a.Y-b.Y,a.Z-b.Z);}static double Dot3(P3 a,P3 b){return a.X*b.X+a.Y*b.Y+a.Z*b.Z;}
 static P3 Cross(P3 a,P3 b){return new P3(a.Y*b.Z-a.Z*b.Y,a.Z*b.X-a.X*b.Z,a.X*b.Y-a.Y*b.X);}
 static readonly Brush Side=Look.B("#3A3050"),GripEdge=Look.B("#8C7DAE"),Fold1=Look.B("#3F3553"),Fold2=Look.B("#2B2338");
 Geometry Disc(P3 c,double r){var a=new Point[28];for(int i=0;i<28;i++){double t=i*Math.PI/14;a[i]=At(c.X+r*Math.Cos(t),c.Y,c.Z+r*Math.Sin(t));}return Poly(a);}
 static P3 Mix(P3 a,double y,double k){return new P3(a.X*k,y+(a.Y-y)*k,a.Z*k);}
 void Dot(DrawingContext d,P3 p,double r,Brush b,Brush inner){var c=At(p);double k=r*Zoom(p);d.DrawEllipse(b,null,c,k,k);if(inner!=null)d.DrawEllipse(inner,null,c,k*.45,k*.45);}
 void Scale(DrawingContext d,int i,double v,Func<double,Point> at){d.PushOpacity(Off[i]?.35:1);d.DrawLine(Soft(Look.Track,5),at(-1),at(1));if(Math.Abs(v)>.01)d.DrawLine(Soft(Look.Axis[i],5),at(0),at(v));d.DrawEllipse(Look.Ink,null,at(Off[i]?0:v),4,4);d.Pop();}
 void Tube(DrawingContext d,Brush b,P3[] a,double[] r){var g=new GeometryGroup{FillRule=FillRule.Nonzero};
  for(int i=0;i<a.Length;i++){var c=At(a[i]);double k=r[i]*Zoom(a[i]);g.Children.Add(new EllipseGeometry(c,k,k));if(i==0)continue;var o=At(a[i-1]);double q=r[i-1]*Zoom(a[i-1]);var v=c-o;if(v.Length<.01)continue;v.Normalize();var s=new Vector(-v.Y,v.X);
   // обход всегда в одну сторону с кругами, иначе внутри появятся дыры
   g.Children.Add(Poly(o+s*q,o-s*q,c-s*k,c+s*k));}
  g.Freeze();d.DrawGeometry(b,null,g);}
}
/// Педали: вправо (плюс) уходит вперёд правая, влево левая
class PedalsView:Scene{
 protected override void OnRender(DrawingContext d){F=Math.Min(ActualHeight*2.9,ActualWidth*1.5);Cx=ActualWidth/2;Cy=ActualHeight*.42;double v=Off[2]?0:Clamp(V[2]);d.PushOpacity(Off[2]?.4:1);
  var rail=Soft(Look.Track,4);foreach(int s in new[]{-1,1}){d.DrawLine(rail,At(s*.52,0,-.7),At(s*.52,0,.8));}
  d.DrawLine(Soft(Edge,5),At(-.52,.03,-v*.5),At(.52,.03,v*.5));d.DrawEllipse(Hit?Look.Ink:Edge,null,At(0,.03,0),5,5);
  foreach(int s in new[]{-1,1}){double z=s*v*.5,x=s*.52,w=.24,h=.52,t=.2;
   Func<double,double,Point> q=(a,b)=>At(x+a*w,.05+b*h,z+b*t);var plate=Poly(q(-1,0),q(1,0),q(1,1),q(-1,1));
   d.DrawGeometry(Rubber,Soft(Edge,5),plate);double on=Math.Max(0,s*v);
   if(on>.01){d.PushOpacity(.25+.75*on);d.DrawGeometry(Look.Axis[2],Soft(Look.Axis[2],5),plate);d.Pop();}
   var rib=Soft(on>.5?Dark:Look.Soft,2);for(int i=1;i<4;i++)d.DrawLine(rib,q(-.72,i*.25),q(.72,i*.25));}
  d.Pop();}
}
/// Знак программы: три кольца, каждая дуга растёт от верха вправо или влево
class Rings:FrameworkElement{
 public double[] V=new double[3];public bool[] Off=new bool[3];public bool Hit;public double Weight=11;
 static readonly Pen[] Arc={null,null,null};
 protected override void OnRender(DrawingContext d){double s=Math.Min(ActualWidth,ActualHeight),w=Weight*s/230,cx=ActualWidth/2,cy=ActualHeight/2;var c=new Point(cx,cy);
  for(int i=0;i<3;i++){double r=s/2-w/2-1-i*w*1.95;if(r<=0)break;var tr=Look.P(Look.Track,w,false);d.PushOpacity(Off[i]?.35:1);d.DrawEllipse(null,tr,c,r,r);d.Pop();
   double a=Math.Max(-1,Math.Min(1,V[i]))*170*Math.PI/180;if(Off[i])continue;
   if(Math.Abs(a)<.02){d.DrawEllipse(Look.Axis[i],null,new Point(cx,cy-r),w/2,w/2);continue;}
   var g=new StreamGeometry();using(var x=g.Open()){x.BeginFigure(new Point(cx,cy-r),false,false);x.ArcTo(new Point(cx+r*Math.Sin(a),cy-r*Math.Cos(a)),new Size(r,r),0,Math.Abs(a)>Math.PI,a>0?SweepDirection.Clockwise:SweepDirection.Counterclockwise,true,false);}
   g.Freeze();d.DrawGeometry(null,Look.P(Look.Axis[i],w),g);}
  double k=s/2-w-2-2*w*1.95-w*1.2;if(k>2)d.DrawEllipse(Hit?Look.Ink:Look.Track,null,c,k*.38,k*.38);}
}
/// Загрузка: кольца знака крутятся с разной скоростью. Крутятся и при выключенных эффектах Windows: иначе похоже на зависание
class Loader:System.Windows.Controls.Grid{
 static readonly double[] Sweep={250,170,110},Sec={1.5,1.1,.8};
 public Loader(double size){Width=Height=size;double w=size*.085;for(int i=0;i<3;i++){double r=size/2-w/2-i*w*1.9,a=Sweep[i]*Math.PI/180,c=size/2;
   var g=new StreamGeometry();using(var x=g.Open()){x.BeginFigure(new Point(c,c-r),false,false);x.ArcTo(new Point(c+r*Math.Sin(a),c-r*Math.Cos(a)),new Size(r,r),0,a>Math.PI,SweepDirection.Clockwise,true,false);}g.Freeze();
   Children.Add(new System.Windows.Shapes.Ellipse{Width=2*r+w,Height=2*r+w,Stroke=Look.Track,StrokeThickness=w,HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center});
   var t=new RotateTransform(i*70,c,c);var p=new System.Windows.Shapes.Path{Data=g,Stroke=Look.Axis[i],StrokeThickness=w,StrokeStartLineCap=PenLineCap.Round,StrokeEndLineCap=PenLineCap.Round,RenderTransform=t};Children.Add(p);
   double from=i*70,turn=i%2==0?360:-360,sec=Sec[i];
   Loaded+=(o,e)=>{t.BeginAnimation(RotateTransform.AngleProperty,new System.Windows.Media.Animation.DoubleAnimation(from,from+turn,TimeSpan.FromSeconds(sec)){RepeatBehavior=System.Windows.Media.Animation.RepeatBehavior.Forever});};
   Unloaded+=(o,e)=>t.BeginAnimation(RotateTransform.AngleProperty,null);}}
}
/// Полоса оси: ноль посередине
class Meter:FrameworkElement{public double V;public Brush Fill=Look.Ink;
 protected override void OnRender(DrawingContext d){double w=ActualWidth,h=ActualHeight,m=w/2;d.DrawRoundedRectangle(Look.Track,null,new Rect(0,0,w,h),3,3);double x=Math.Max(-1,Math.Min(1,V))*(m-1);
  if(Math.Abs(x)>.5)d.DrawRectangle(Fill,null,new Rect(x<0?m+x:m,0,Math.Abs(x),h));d.DrawRectangle(Look.Ink,null,new Rect(m-1,-3,2,h+6));}}
/// График отклика: по горизонтали движение геймпада, по вертикали отклонение; точка показывает, где ты сейчас
class Curve:FrameworkElement{public AxisCfg C;public double X;public Brush Fill=Look.Ink;
 protected override void OnRender(DrawingContext d){double w=ActualWidth,h=ActualHeight;d.DrawRoundedRectangle(Look.Bg,null,new Rect(0,0,w,h),5,5);if(C==null||C.Mode=="off")return;
  double top=Math.Max(1,Motion.Full(C)*1.25),p=10;var g=new StreamGeometry();Func<double,Point> at=x=>new Point(p+x/top*(w-2*p),h-p-Math.Abs(Motion.Shape(C,x))*(h-2*p));
  d.DrawLine(Look.P(Look.Track,1),new Point(p,h-p),new Point(w-p,h-p));using(var q=g.Open()){q.BeginFigure(at(0),false,false);for(int i=1;i<=60;i++)q.LineTo(at(top*i/60),true,false);}g.Freeze();d.DrawGeometry(null,Look.P(Fill,2),g);
  d.DrawEllipse(Look.Ink,null,at(Math.Min(top,Math.Abs(X))),4,4);}}
}
