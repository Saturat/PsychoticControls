using System;using System.Collections.Generic;using System.Diagnostics;using System.Globalization;using System.IO;using System.Linq;using System.Windows;using System.Windows.Controls;using System.Windows.Input;using System.Windows.Markup;using System.Windows.Media;using System.Windows.Threading;
namespace Psychotic{
partial class MainWindow:Window{
 readonly Store store;readonly Engine eng;readonly Monitor mon;Settings S{get{return store.S;}}Profile P{get{return S.Current;}}bool ru{get{return S.Language=="ru";}}
 public static string Version="1.0";
 readonly DispatcherTimer tick=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(33)},save=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(500)};
 System.Windows.Forms.NotifyIcon tray;public string Tab="axes";readonly bool[] more=new bool[3];public bool Quiet,ReallyClose;
 readonly List<Action> live=new List<Action>();string capture;uint captured;bool captureArmed;int lastResets,flash;string saveError;
 string T(string r,string e){return ru?r:e;}
 public MainWindow(Store s,Engine e,Monitor m){store=s;eng=e;mon=m;m.Changed=x=>{if(!Quiet)Dispatcher.BeginInvoke(new Action(()=>Seen(x)));};Title="Psychotic Controls";Width=Math.Min(1200,SystemParameters.WorkArea.Width);Height=Math.Min(860,SystemParameters.WorkArea.Height);MinWidth=900;MinHeight=560;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Look.Bg;UseLayoutRounding=true;
  using(var r=typeof(MainWindow).Assembly.GetManifestResourceStream("Styles.xaml"))Resources=(ResourceDictionary)XamlReader.Load(r);
  FontFamily=new FontFamily("Segoe UI");FontSize=13.5;Foreground=Look.Ink;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  tick.Tick+=(a,b)=>Tick();save.Tick+=(a,b)=>{save.Stop();DoSave();};PreviewKeyDown+=OnKey;if(s.Fresh)Tab="setup";Build();}
 public void Run(){using(var i=typeof(MainWindow).Assembly.GetManifestResourceStream("icon.ico")){var m=new MemoryStream();i.CopyTo(m);m.Position=0;Icon=System.Windows.Media.Imaging.BitmapFrame.Create(m,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);m.Position=0;
   tray=new System.Windows.Forms.NotifyIcon{Icon=new System.Drawing.Icon(m,System.Windows.Forms.SystemInformation.SmallIconSize),Text="Psychotic Controls",Visible=true};}
  tray.DoubleClick+=(a,b)=>Front();TrayMenu();tick.Start();Dispatcher.BeginInvoke(new Action(()=>{var t=FindDs4(true);}));StateChanged+=(a,b)=>{if(WindowState==WindowState.Minimized)Hide();};
  Closing+=(a,b)=>{if(S.CloseToTray&&!ReallyClose){b.Cancel=true;Hide();if(!told){told=true;TrayTip();}return;}if(WtDirty&&!Quiet){Front();if(!Sure(T("В редакторе War Thunder есть несохранённые изменения. Закрыть программу без сохранения?","The War Thunder editor has unsaved changes. Close the app without saving?"))){b.Cancel=true;ReallyClose=false;return;}}Keyboard.ClearFocus();if(save.IsEnabled){save.Stop();DoSave();}tray.Visible=false;tray.Dispose();};}
 bool told;public void TrayTip(){if(tray!=null)tray.ShowBalloonTip(4000,"Psychotic Controls",T("Программа работает в области уведомлений. Двойной щелчок по значку открывает окно.","The app is running in the tray. Double-click the icon to open the window."),System.Windows.Forms.ToolTipIcon.Info);}
 public void Front(){Show();WindowState=WindowState.Normal;Activate();}
 void TrayMenu(){if(tray==null)return;var m=new System.Windows.Forms.ContextMenuStrip();m.Items.Add(T("Открыть","Open"),null,(a,b)=>Front());m.Items.Add(T("Сбросить в центр","Re-center"),null,(a,b)=>eng.Center());
  foreach(var p in S.Profiles){var n=p.Name;var i=new System.Windows.Forms.ToolStripMenuItem(n){Checked=n==P.Name};i.Click+=(a,b)=>Pick(n);m.Items.Add(i);}
  m.Items.Add(T("Выход","Exit"),null,(a,b)=>{ReallyClose=true;Close();});var old=tray.ContextMenuStrip;tray.ContextMenuStrip=m;if(old!=null)old.Dispose();}
 void DoSave(){saveError=store.Save()?null:T("Не удалось сохранить настройки: ","Could not save settings: ")+store.Path;}
 void Changed(){save.Stop();save.Start();}
 void Pick(string n){S.Use(S.Profiles.First(p=>p.Name==n));Changed();eng.Center();Build();TrayMenu();}
 // ---------- мелкие детали ----------
 TextBlock Txt(string s,double size=13.5,Brush c=null,bool head=false){var t=new TextBlock{Text=s,FontSize=size,Foreground=c??Look.Ink,TextWrapping=TextWrapping.Wrap};if(head)t.FontFamily=Look.Head;return t;}
 static T Put<T>(T e,double l=0,double t=0,double r=0,double b=0)where T:UIElement{((FrameworkElement)(UIElement)e).Margin=new Thickness(l,t,r,b);return e;}
 static StackPanel Col(params UIElement[] a){var p=new StackPanel();foreach(var x in a)if(x!=null)p.Children.Add(x);return p;}
 static WrapPanel Line(params UIElement[] a){var p=new WrapPanel();foreach(var x in a)if(x!=null)p.Children.Add(x);return p;}
 Border Card(UIElement c){return new Border{Background=(Brush)Resources["Panel"],CornerRadius=new CornerRadius(8),Padding=new Thickness(18,14,18,16),Margin=new Thickness(0,0,0,12),Child=c};}
 Button Btn(string s,Action f,string style=null){var b=new Button{Content=s};if(style!=null)b.Style=(Style)Resources[style];b.Click+=(a,e)=>f();return b;}
 Border Seg(string[] keys,string[] names,string cur,Action<string> f){var p=new StackPanel{Orientation=Orientation.Horizontal};var g=Guid.NewGuid().ToString();
  for(int i=0;i<keys.Length;i++){var k=keys[i];var r=new RadioButton{Content=names[i],GroupName=g,IsChecked=k==cur};r.Checked+=(a,b)=>f(k);p.Children.Add(r);}return new Border{Background=Look.Bg,CornerRadius=new CornerRadius(6),Padding=new Thickness(3),Child=p,HorizontalAlignment=HorizontalAlignment.Left};}
 CheckBox Sw(string s,bool v,Action<bool> f){var c=new CheckBox{Content=s,IsChecked=v};c.Checked+=(a,b)=>{f(true);Changed();};c.Unchecked+=(a,b)=>{f(false);Changed();};return c;}
 /// Название, ползунок и число, которое можно вписать руками
 FrameworkElement Num(string name,string hint,double lo,double hi,double step,string unit,Func<double> get,Action<double> set,Brush col=null){
  var g=new Grid{Margin=new Thickness(0,5,0,5)};g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=GridLength.Auto});g.RowDefinitions.Add(new RowDefinition());g.RowDefinitions.Add(new RowDefinition());
  var t=Txt(name);t.VerticalAlignment=VerticalAlignment.Center;var tb=new TextBox{Width=52,TextAlignment=TextAlignment.Right,FontFamily=Look.Head};var un=Txt(unit,13,Look.Soft);un.Width=30;un.VerticalAlignment=VerticalAlignment.Center;Put(un,6);
  var box=new StackPanel{Orientation=Orientation.Horizontal};box.Children.Add(tb);box.Children.Add(un);Grid.SetColumn(box,1);var sl=new Slider{Minimum=lo,Maximum=hi,SmallChange=step,LargeChange=step*5};if(col!=null)sl.Foreground=col;Grid.SetRow(sl,1);Grid.SetColumnSpan(sl,2);
  if(hint!=null){t.ToolTip=new TextBlock{Text=hint,TextWrapping=TextWrapping.Wrap};sl.ToolTip=new TextBlock{Text=hint,TextWrapping=TextWrapping.Wrap};}
  System.Windows.Automation.AutomationProperties.SetName(sl,name);System.Windows.Automation.AutomationProperties.SetName(tb,name);
  bool busy=false;Action show=()=>{busy=true;sl.Value=get();tb.Text=Math.Round(get(),2).ToString(CultureInfo.CurrentCulture);busy=false;};show();
  sl.ValueChanged+=(a,b)=>{if(busy)return;set(Math.Max(lo,Math.Min(hi,Math.Round(sl.Value/step)*step)));tb.Text=Math.Round(get(),2).ToString(CultureInfo.CurrentCulture);Changed();};
  Action enter=()=>{double v;if(double.TryParse(tb.Text.Replace(',','.').Trim(),NumberStyles.Float,CultureInfo.InvariantCulture,out v)&&!double.IsNaN(v)){set(Math.Max(lo,Math.Min(hi,v)));Changed();}show();};
  tb.LostKeyboardFocus+=(a,b)=>enter();tb.KeyDown+=(a,b)=>{if(b.Key==Key.Enter){enter();tb.SelectAll();}};
  g.Children.Add(t);g.Children.Add(box);g.Children.Add(sl);return g;}
 void Menu(FrameworkElement at,params MenuItem[] items){var m=new ContextMenu{PlacementTarget=at,Placement=System.Windows.Controls.Primitives.PlacementMode.Bottom};m.Resources=Resources;m.FontSize=13.5;foreach(var i in items)m.Items.Add(i);m.IsOpen=true;}
 MenuItem It(string s,Action f,bool on=false,bool enabled=true){var i=new MenuItem{Header=s,IsChecked=on,IsEnabled=enabled};i.Click+=(a,b)=>f();return i;}
 // ---------- сборка окна ----------
 string AxisName(int i){return new[]{T("Крен","Roll"),T("Тангаж","Pitch"),T("Рыскание","Yaw")}[i];}
 string MoveName(int i){return new[]{T("Наклон влево-вправо","Tilt left-right"),T("Наклон вперёд-назад","Tilt forward-back"),T("Поворот","Turn")}[i];}
 string OutName(string o){switch(o){case"LX+RY":return T("War Thunder: крен","War Thunder: roll");case"LY+RX":return T("War Thunder: тангаж","War Thunder: pitch");case"L2+R2":return T("War Thunder: рыскание","War Thunder: yaw");
  case"LX":return T("Левый стик ↔","Left stick ↔");case"LY":return T("Левый стик ↕","Left stick ↕");case"RX":return T("Правый стик ↔","Right stick ↔");case"RY":return T("Правый стик ↕","Right stick ↕");case"L2":return T("Курок L2","L2 trigger");default:return T("Курок R2","R2 trigger");}}
 public void Build(){live.Clear();capture=null;var root=new Grid{Background=Look.Bg};root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});root.RowDefinitions.Add(new RowDefinition());root.Children.Add(TopBar());
  var tabs=Line();string[] k={"axes","buttons","wt","program","setup"},n={T("Оси","Axes"),T("Кнопки","Buttons"),"War Thunder",T("Настройки","Settings"),"Setup Wizard"};
  for(int i=0;i<k.Length;i++){var key=k[i];var r=new RadioButton{Style=(Style)Resources["Tab"],Content=n[i],IsChecked=Tab==key,GroupName="tabs"};r.Checked+=(a,b)=>{StopCapture();Tab=key;Build();};tabs.Children.Add(r);}
  Put(tabs,22,0,12,12);Grid.SetRow(tabs,1);root.Children.Add(tabs);
  // редактору нужна вся ширина окна: панель состояния слева на этой вкладке не показывается
  if(Tab=="wt"){var ed=EditorPage();Put(ed,22,0,22,14);Grid.SetRow(ed,2);root.Children.Add(ed);Content=root;Tick();return;}
  fileHost=noteHost=listHost=boardHost=detailHost=null;views=null;
  var body=new Grid{Margin=new Thickness(22,0,12,12)};Grid.SetRow(body,2);body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(270)});body.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(20)});body.ColumnDefinitions.Add(new ColumnDefinition());root.Children.Add(body);
  body.Children.Add(new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=Side()});
  var right=new DockPanel();Grid.SetColumn(right,2);body.Children.Add(right);
  var page=Tab=="axes"?Col(AxisCard(0),AxisCard(1),AxisCard(2)):Tab=="buttons"?ButtonsPage():Tab=="program"?ProgramPage():SetupPage();page.Margin=new Thickness(0,page.Margin.Top,10,0);
  var sc=new ScrollViewer{VerticalScrollBarVisibility=ScrollBarVisibility.Auto,Content=page};var keep=scroll!=null&&scrollTab==Tab?scroll.VerticalOffset:0;scroll=sc;scrollTab=Tab;if(keep>0)sc.Loaded+=(a,b)=>sc.ScrollToVerticalOffset(keep);
  right.Children.Add(sc);Content=root;Tick();}
 ScrollViewer scroll;string scrollTab;
 UIElement TopBar(){var g=new DockPanel{Margin=new Thickness(22,16,22,14)};var logo=new Rings{Width=30,Height=30,Weight=24,V=new[]{.62,-.45,.3}};
  var name=Txt("PSYCHOTIC CONTROLS",20,null,true);name.VerticalAlignment=VerticalAlignment.Center;Put(name,12);var l=Line(logo,name);DockPanel.SetDock(l,Dock.Left);
  var pb=new Button{HorizontalContentAlignment=HorizontalAlignment.Left,MaxWidth=340};var pt=Txt(T("Профиль: ","Profile: ")+P.Name+"  ▾");pt.TextWrapping=TextWrapping.NoWrap;pt.TextTrimming=TextTrimming.CharacterEllipsis;pb.Content=pt;pb.Click+=(a,b)=>ProfileMenu(pb);pb.HorizontalAlignment=HorizontalAlignment.Right;
  var lang=Seg(new[]{"ru","en"},new[]{"RU","EN"},S.Language,v=>{S.Language=v;Changed();Build();TrayMenu();});lang.Background=(Brush)Resources["Panel"];lang.VerticalAlignment=VerticalAlignment.Center;System.Windows.Automation.AutomationProperties.SetName(lang,T("Язык","Language"));DockPanel.SetDock(pb,Dock.Right);Put(lang,0,0,10);lang.HorizontalAlignment=HorizontalAlignment.Right;
  g.Children.Add(l);g.Children.Add(pb);g.Children.Add(lang);return g;}
 void ProfileMenu(FrameworkElement at){var l=S.Profiles.Select(p=>It(p.Name,()=>Pick(p.Name),p==P)).ToList();
  l.Add(It(T("Создать базовый пресет","Create basic preset"),()=>{var b=Presets.Make(ru).First();b.Name=S.Free(b.Name);S.Profiles.Add(b);Pick(b.Name);}));
  l.Add(It(T("Создать копию профиля…","Duplicate profile…"),()=>Ask(T("Название нового профиля","New profile name"),S.Free(P.Name),n=>{var c=P.Copy(S.Free(n));S.Profiles.Add(c);Pick(c.Name);})));
  l.Add(It(T("Переименовать…","Rename…"),()=>Ask(T("Новое название","New name"),P.Name,n=>{if(n==P.Name)return;var p=P;n=S.Free(n);p.Name=n;Pick(n);})));
  l.Add(It(T("Восстановить значения по умолчанию","Restore defaults"),()=>{if(Sure(T("Восстановить значения по умолчанию для профиля «","Restore defaults for the profile “")+P.Name+T("»?","”?"))){var i=S.Profiles.IndexOf(P);S.Profiles[i]=new Profile{Name=P.Name};Pick(S.Active);}}));
  l.Add(It(T("Сохранить в файл…","Export to file…"),Export));l.Add(It(T("Загрузить из файла…","Import from file…"),Import));
  l.Add(It(T("Удалить","Delete"),()=>{if(Sure(T("Удалить профиль «","Delete profile “")+P.Name+T("»? Действие необратимо.","”? This cannot be undone."))){S.Profiles.Remove(P);Pick(S.Profiles[0].Name);}},false,S.Profiles.Count>1));Menu(at,l.ToArray());}
 bool Sure(string s){return MessageBox.Show(this,s,"Psychotic Controls",MessageBoxButton.OKCancel,MessageBoxImage.Question)==MessageBoxResult.OK;}
 void Export(){var d=new Microsoft.Win32.SaveFileDialog{Filter="Psychotic Controls (*.psycho.json)|*.psycho.json",FileName=string.Join("_",P.Name.Split(Path.GetInvalidFileNameChars()))+".psycho.json"};if(d.ShowDialog(this)==true)try{File.WriteAllText(d.FileName,Json.Text(P));}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){MessageBox.Show(this,e.Message,"Psychotic Controls");}}
 void Import(){var d=new Microsoft.Win32.OpenFileDialog{Filter="Psychotic Controls (*.psycho.json)|*.psycho.json|*.json|*.json"};if(d.ShowDialog(this)==true)try{var p=Json.Parse<Profile>(File.ReadAllText(d.FileName));p.Fix();p.Name=S.Free(p.Name);S.Profiles.Add(p);Pick(p.Name);}
  catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is System.Runtime.Serialization.SerializationException||e is FormatException||e is System.Xml.XmlException){MessageBox.Show(this,T("Файл не является профилем Psychotic Controls.","The file is not a Psychotic Controls profile."),"Psychotic Controls");}}
 void Ask(string title,string val,Action<string> ok){var w=new Window{Title=title,Owner=this,WindowStartupLocation=WindowStartupLocation.CenterOwner,SizeToContent=SizeToContent.WidthAndHeight,ResizeMode=ResizeMode.NoResize,Background=Look.Bg,Foreground=Look.Ink,FontFamily=FontFamily,FontSize=FontSize,ShowInTaskbar=false};w.Resources=Resources;
  var t=new TextBox{Text=val,Width=320,MaxLength=60};var b=new Button{Content=T("Сохранить","Save"),IsDefault=true,Style=(Style)Resources["Primary"]};b.Click+=(x,y)=>{if(t.Text.Trim()!="")w.DialogResult=true;};var c=new Button{Content=T("Отмена","Cancel"),IsCancel=true};Put(c,8);
  w.Content=Put(Col(Put(Txt(title),0,0,0,8),t,Put(Line(b,c),0,14)),20,18,20,18);w.Loaded+=(x,y)=>{t.Focus();t.SelectAll();};if(w.ShowDialog()==true)ok(t.Text.Trim());}
 int calEnd;
 UIElement Side(){var ring=new StickView{Height=196};var ped=new PedalsView{Height=94,Margin=new Thickness(0,2,0,6)};System.Windows.Automation.AutomationProperties.SetName(ring,T("Ручка","Stick"));System.Windows.Automation.AutomationProperties.SetName(ped,T("Педали","Pedals"));var state=Txt("",13,Look.Soft);state.TextAlignment=TextAlignment.Center;state.MinHeight=36;
  live.Add(()=>{ring.V=ped.V=(double[])eng.Last.Clone();for(int i=0;i<3;i++)ring.Off[i]=ped.Off[i]=P[i].Mode=="off";if(eng.Resets!=lastResets){lastResets=eng.Resets;flash=8;}if(flash>0)flash--;ring.Hit=ped.Hit=flash>0||eng.ResetHeld;ring.Refresh();ped.Refresh();
   int w=eng.WiggleAxis;state.Text=w>=0?(eng.WiggleMs<Engine.WiggleDelay?T("Перейдите в игру и начните назначение оси: ","Switch to the game and start binding the axis: ")+(1+(Engine.WiggleDelay-eng.WiggleMs)/1000):T("Активна только ось: ","Active axis only: ")+AxisName(w).ToLower()):
    eng.Paused?T("Пауза","Paused"):ring.Hit?T("Центр установлен","Re-centered"):P.ResetBind==""?"":T("Сброс в центр: ","Re-center: ")+Bind.Label(P.ResetBind,ru);});
  var legend=new StackPanel();for(int i=0;i<3;i++){int k=i;var v=Txt("",13,null,true);v.HorizontalAlignment=HorizontalAlignment.Right;v.VerticalAlignment=VerticalAlignment.Center;var row=new Grid{Margin=new Thickness(0,2,0,2)};
   var dot=new Border{Width=9,Height=9,CornerRadius=new CornerRadius(5),Background=Look.Axis[i],VerticalAlignment=VerticalAlignment.Center};row.Children.Add(Line(dot,Put(Txt(AxisName(i)),9)));row.Children.Add(v);legend.Children.Add(row);
   live.Add(()=>v.Text=P[k].Mode=="off"?T("выкл","off"):Math.Round(eng.Last[k]*100).ToString("+0;-0;0")+" %");}
  var c=Btn(T("Сбросить в центр","Re-center now"),()=>eng.Center(),"Primary");Put(c,0,14,0,0);
  var rc=Btn("",()=>{calEnd=0;eng.M.Recalibrate();});Put(rc,0,8,0,0);var rh=Txt("",12.5,Look.Soft);Put(rh,0,6,0,0);
  live.Add(()=>{bool data=Environment.TickCount-eng.LastPacket<1000;int s=eng.M.Cal;if(s>1&&calEnd==0)calEnd=Environment.TickCount|1;bool fresh=s>1&&Environment.TickCount-calEnd<6000;rc.IsEnabled=data&&s!=1;
   rc.Content=s==1?T("Калибровка… ","Calibrating… ")+Math.Ceiling(eng.M.CalLeft)+T(" с"," s"):T("Рекалибровка гироскопа","Recalibrate gyro");
   rh.Text=s==1?T("Положите геймпад на стол и не трогайте.","Put the controller on a table and do not touch it."):!fresh?"":s==2?T("Гироскоп откалиброван, центр установлен.","Gyro calibrated and re-centered."):T("Не удалось: геймпад двигался или пропала связь. Положите его на стол и повторите.","Failed: the controller moved or disconnected. Put it on a table and try again.");
   rh.Foreground=s==1?Look.Ink:s==2?Look.Good:Look.Warn;rh.Visibility=rh.Text==""?Visibility.Collapsed:Visibility.Visible;});
  var d4=Btn("",StartDs4);Put(d4,0,8,0,0);live.Add(()=>{bool off=mon.Last!=null&&!mon.Last.Ds4Running;if(!off)ds4Start=0;bool wait=ds4Start!=0&&Environment.TickCount-ds4Start<15000;d4.Visibility=off&&Ds4Exe!=""?Visibility.Visible:Visibility.Collapsed;d4.IsEnabled=!wait;d4.Content=wait?T("Запуск DS4Windows…","Starting DS4Windows…"):T("Запустить DS4Windows","Start DS4Windows");});
  return Put(Col(ring,ped,state,legend,c,rc,rh,d4,Put(Status(),0,16)),0,0,6);}
 /// Строка панели состояния. Level: 0 норма, 1 требует внимания, 2 ошибка, -1 справочно
 class Check{public readonly string Name,Value,Hint;public readonly int Level;public readonly bool Setup;public Check(string n,string v,int l,string h=null,bool setup=true){Name=n;Value=v;Level=l;Hint=h;Setup=setup&&h!=null;}}
 string KindName{get{return S.Controller=="x360"?"Xbox 360":"DualShock 4";}}
 string PadPower(){int b=eng.Battery;return b==0xEE?T(", зарядка",", charging"):b==0xEF?T(", заряжен",", charged"):b>=1&&b<=5?T(", заряд ",", battery ")+b*20+" %":"";}
 List<Check> Checks(){var l=new List<Check>();int n=Environment.TickCount;bool data=n-eng.LastPacket<1000,srv=n-eng.LastServer<3500;var m=mon.Last;string p=eng.Pad.State,no=T("Нет данных","No data");
  string vn=T("Виртуальный джойстик","Virtual controller");
  l.Add(p==""?new Check(vn,KindName,0):p=="wait"?new Check(vn,T("Подключение…","Connecting…"),1):p=="bus"?new Check(vn,T("Нет драйвера","No driver"),2,T("Установите драйвер ViGEmBus: шаг 2.","Install the ViGEmBus driver: step 2.")):p=="dll"?new Check(vn,T("Нет библиотеки","Library missing"),2,T("Рядом с программой отсутствует vigemclient.dll. Распакуйте архив повторно.","vigemclient.dll is missing next to the app. Unpack the archive again."),false):new Check(vn,T("Ошибка","Error"),2,T("Код ошибки драйвера: ","Driver error code: ")+p+T(". Перезагрузите компьютер.",". Restart the computer."),false));
  if(m==null)return l;string dn="DS4Windows";
  l.Add(!m.Ds4Running&&!srv&&ds4Known&&Ds4Exe==""?new Check(dn,T("Не установлен","Not installed"),2,T("Установите DS4Windows: шаг 3.","Install DS4Windows: step 3.")):!m.Ds4Running?new Check(dn,srv?T("Другой источник","Other source"):T("Не запущен","Not running"),srv?-1:2,srv?null:T("Нажмите «Запустить DS4Windows».","Press “Start DS4Windows”."),false):m.Profile==null||m.Profile.Contains("?")?new Check(dn,T("Запущен","Running"),0):m.Profile==""?new Check(dn,T("Профиль не выбран","No profile"),1,T("Выберите профиль WT Air Sim в DS4Windows.","Select the WT Air Sim profile in DS4Windows."),false):
   m.Profile=="WT Air Sim"?new Check(dn,m.Profile,0):new Check(dn,m.Profile,1,T("Для полётов выберите в DS4Windows профиль WT Air Sim.","Select the WT Air Sim profile in DS4Windows for flying."),false));
  l.Add(data?new Check(T("Геймпад","Controller"),(eng.Link==2?"Bluetooth":eng.Link==1?"USB":T("Подключён","Connected"))+PadPower(),eng.Battery==1?1:0,eng.Battery==1?T("Низкий заряд: подключите кабель.","Low battery: connect the cable."):null,false):new Check(T("Геймпад","Controller"),srv?T("Не подключён","Not connected"):no,srv?2:-1,srv?T("Подключите геймпад и проверьте, что DS4Windows его отображает.","Connect the controller and check that DS4Windows lists it."):null,false));
  l.Add(data?new Check(T("Гироскоп","Gyro"),eng.Hz+T(" замеров/с"," samples/s"),eng.Hz<100&&eng.Hz>0?1:0,eng.Hz<100&&eng.Hz>0?T("Низкая частота: проверьте качество связи Bluetooth.","Low rate: check the Bluetooth connection."):null,false):new Check(T("Гироскоп","Gyro"),no,2,srv||!m.Ds4Running?null:T("Нет ответа по адресу ","No response from ")+S.Host+":"+S.Port+T(". Выполните шаг 3.",". Complete step 3.")));
  string gn=T("Дублирование","Duplicates");l.Add(m.Double==""?new Check(gn,T("Не обнаружено","None"),0):new Check(gn,T("Обнаружено","Detected"),2,DoubleText(m)));
  string sn="Steam Input";l.Add(m.Steam=="none"?new Check(sn,T("Steam не установлен","Steam not installed"),0):m.Steam=="off"||S.SteamOk?new Check(sn,T("Отключён","Off"),0):new Check(sn,m.Steam=="on"?T("Включён","On"):T("Не проверен","Not verified"),m.Steam=="on"?2:1,T("Отключите Steam Input: шаг 1.","Turn off Steam Input: step 1.")));
  l.Add(!m.GameRunning?new Check("War Thunder",T("Не запущена","Not running"),-1):m.GameEarly?new Check("War Thunder",T("Нужен перезапуск","Restart needed"),1,T("Состав джойстиков изменился после запуска игры. Перезапустите War Thunder.","The set of controllers changed after the game started. Restart War Thunder."),false):new Check("War Thunder",T("Запущена","Running"),0));
  return l;}
 string DoubleText(Snapshot m){return m.Double=="physical"?T("Игра видит и физический, и виртуальный геймпад: всё срабатывает дважды.","The game sees both the physical and the virtual controller: everything fires twice."):m.Double=="twin"?T("Есть второй виртуальный DualShock 4, игра путает его с первым.","There is a second virtual DualShock 4 and the game mixes them up."):
  T("Лишние виртуальные геймпады: ","Extra virtual controllers: ")+(m.ForeignDs4+m.ForeignX360-1)+(m.Emulators==""?T(". Закройте другие программы эмуляции геймпада.",". Close other controller emulation apps."):T(". Закройте: ",". Close: ")+m.Emulators+".");}
 UIElement Status(){var box=new StackPanel();var err=Txt("",12.5,Look.Bad);string key=null;int next=0;
  live.Add(()=>{int n=Environment.TickCount;if(key!=null&&n-next<0)return;next=n+400;var l=Checks();var k=string.Join("|",l.Select(c=>c.Name+c.Value+c.Level+c.Hint));if(k!=key){key=k;box.Children.Clear();int bad=l.Count(c=>c.Level>0);
    var h=new DockPanel();var st=Txt(bad==0?T("Готово к работе","Ready"):T("Замечаний: ","Issues: ")+bad,13,bad==0?Look.Good:l.Any(c=>c.Level==2)?Look.Bad:Look.Warn);st.VerticalAlignment=VerticalAlignment.Bottom;DockPanel.SetDock(st,Dock.Right);h.Children.Add(st);h.Children.Add(Txt(T("Состояние","Status"),16,null,true));box.Children.Add(Put(h,0,0,0,6));
    foreach(var c in l)box.Children.Add(Row3(c));}
   err.Text=saveError??(store.Note==""?"":T("Файл настроек повреждён и заменён. Копия: ","The settings file was damaged and replaced. Copy: ")+store.Note);err.Visibility=err.Text==""?Visibility.Collapsed:Visibility.Visible;});
  return Col(box,Put(err,0,8));}
 UIElement Row3(Check c){var col=c.Level==0?Look.Good:c.Level==1?Look.Warn:c.Level==2?Look.Bad:Look.Soft;var g=new Grid{Margin=new Thickness(0,2,0,2)};g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(18)});g.ColumnDefinitions.Add(new ColumnDefinition());g.RowDefinitions.Add(new RowDefinition());g.RowDefinitions.Add(new RowDefinition{Height=GridLength.Auto});
  g.Children.Add(new Border{Width=8,Height=8,CornerRadius=new CornerRadius(4),Background=col,HorizontalAlignment=HorizontalAlignment.Left,VerticalAlignment=VerticalAlignment.Top,Margin=new Thickness(0,6,0,0)});
  var d=new DockPanel();var v=Txt(c.Value,13,c.Level>0?col:Look.Ink);v.TextAlignment=TextAlignment.Right;v.TextWrapping=TextWrapping.NoWrap;v.TextTrimming=TextTrimming.CharacterEllipsis;v.ToolTip=c.Value;var t=Txt(c.Name,13,Look.Soft);t.TextWrapping=TextWrapping.NoWrap;Put(t,0,0,8);DockPanel.SetDock(t,Dock.Left);d.Children.Add(t);d.Children.Add(v);Grid.SetColumn(d,1);g.Children.Add(d);
  if(c.Hint!=null){var h=Col(Txt(c.Hint,12.5,Look.Ink));if(c.Setup&&Tab!="setup"){var b=Btn(T("Открыть Setup Wizard","Open Setup Wizard"),()=>{Tab="setup";Build();},"Link");b.HorizontalAlignment=HorizontalAlignment.Left;h.Children.Add(b);}Put(h,0,2,0,4);Grid.SetColumn(h,1);Grid.SetRow(h,1);g.Children.Add(h);}return g;}
 UIElement AxisCard(int i){var c=P[i];var col=Look.Axis[i];var head=new DockPanel();
  var nm=Txt(AxisName(i),19,col,true);
  var seg=Seg(new[]{"position","speed","off"},new[]{T("Угол","Angle"),T("Скорость","Speed"),T("Выкл","Off")},c.Mode,m=>{c.Mode=m;Changed();Build();});DockPanel.SetDock(seg,Dock.Right);head.Children.Add(seg);head.Children.Add(nm);
  if(c.Mode=="off")return Card(head);bool sp=c.Mode=="speed";
  var ex=Txt(sp?T("Ось отклоняется, только пока геймпад движется.","The axis deflects only while the controller is moving."):T("Ось держится, пока вы держите угол.","The axis holds for as long as you hold the angle."),13,Look.Soft);
  var mt=new Meter{Height=12,Fill=col};var val=Txt("",13,null,true);val.Width=150;val.TextAlignment=TextAlignment.Right;var mg=new DockPanel{Margin=new Thickness(0,12,0,8)};DockPanel.SetDock(val,Dock.Right);mg.Children.Add(val);mg.Children.Add(mt);mt.VerticalAlignment=VerticalAlignment.Center;
  live.Add(()=>{mt.V=eng.Last[i];mt.InvalidateVisual();val.Text=(sp?Math.Round(eng.M.Rate[i])+" °/"+T("с","s"):Math.Round(eng.M.Angle[i])+"°")+"  →  "+Math.Round(eng.Last[i]*100).ToString("+0;-0;0")+" %";});
  var sens=Num(T("Чувствительность","Sensitivity"),null,10,500,5,"%",()=>c.Sensitivity*100,v=>c.Sensitivity=v/100,col);
  var inv=Sw(T("Инвертировать","Invert"),c.Invert,v=>c.Invert=v);var mb=Btn(more[i]?T("Скрыть тонкую настройку ▴","Hide fine tuning ▴"):T("Тонкая настройка ▾","Fine tuning ▾"),()=>{more[i]=!more[i];Build();},"Link");
  var wb=Btn(T("Определить ось в игре","Identify axis in game"),()=>eng.Wiggle(i));wb.ToolTip=new TextBlock{TextWrapping=TextWrapping.Wrap,Text=T("Через 3 секунды программа 5 секунд двигает только эту ось. Назначьте её в это время в игре.","After 3 seconds the app moves only this axis for 5 seconds. Bind it in the game during that time.")};
  var foot=new DockPanel{Margin=new Thickness(0,8,0,0)};DockPanel.SetDock(wb,Dock.Right);foot.Children.Add(wb);inv.VerticalAlignment=mb.VerticalAlignment=VerticalAlignment.Center;foot.Children.Add(Line(inv,Put(mb,18)));
  UIElement adv=null;if(more[i]){var a=new List<UIElement>();
   if(!sp){a.Add(Num(T("Полное отклонение при угле","Full deflection at angle"),T("При чувствительности 100 %.","At 100% sensitivity."),5,90,1,"°",()=>c.Range,v=>c.Range=v,col));a.Add(Num(T("Мёртвая зона","Dead zone"),null,0,20,.5,"°",()=>c.Deadzone,v=>c.Deadzone=v,col));
    if(c.Move==2)a.Add(Num(T("Возврат к центру","Return to center"),(c.Frame=="pad"?T("Действует только вблизи центра. ","Works only near the center. "):"")+T("0: не возвращать, но тогда поворот со временем смещается.","0: no return, but the turn then drifts over time."),0,120,1,T("с","s"),()=>c.ReturnSeconds,v=>c.ReturnSeconds=v,col));}
   else{a.Add(Num(T("Полное отклонение на скорости","Full deflection at speed"),T("При чувствительности 100 %.","At 100% sensitivity."),20,720,5,T("°/с","°/s"),()=>c.FullSpeed,v=>c.FullSpeed=v,col));a.Add(Num(T("Мёртвая зона","Dead zone"),null,0,30,.5,T("°/с","°/s"),()=>c.SpeedDeadzone,v=>c.SpeedDeadzone=v,col));
    a.Add(Num(T("Возврат после остановки","Return after stopping"),null,0,1000,10,T("мс","ms"),()=>c.ReleaseMs,v=>c.ReleaseMs=v,col));}
   a.Add(Num(T("Кривая","Curve"),T("Выше 1: мягче около центра. Ниже 1: резче.","Above 1: softer near center. Below 1: sharper."),.4,3,.05,"",()=>c.Curve,v=>c.Curve=v,col));
   a.Add(Num(T("Плавность","Smoothing"),T("Меньше дрожания рук, но больше задержка.","Less hand jitter, more delay."),0,300,5,T("мс","ms"),()=>c.SmoothMs,v=>c.SmoothMs=v,col));a.Add(Num(T("Предел отклонения","Maximum deflection"),null,10,100,5,"%",()=>c.Limit*100,v=>c.Limit=v/100,col));
   var ob=Btn(OutName(c.Output)+"  ▾",()=>{});ob.Click+=(x,y)=>Menu(ob,Outputs.All.Select(o=>It(OutName(o),()=>{c.Output=o;Changed();Build();},o==c.Output)).ToArray());ob.HorizontalAlignment=HorizontalAlignment.Left;
   a.Add(Put(Col(Put(Txt(T("Выход оси","Axis output")),0,0,0,6),ob),0,5));
   var cv=new Curve{Height=130,C=c,Fill=col};live.Add(()=>{cv.X=sp?eng.M.Rate[i]:eng.M.Angle[i];cv.InvalidateVisual();});a.Add(Put(Col(Put(Txt(T("Отклик: движение → отклонение","Response: movement → deflection"),13,Look.Soft),0,0,0,6),cv),0,5));
   var g=new Grid{Margin=new Thickness(0,10,0,0)};g.ColumnDefinitions.Add(new ColumnDefinition());g.ColumnDefinitions.Add(new ColumnDefinition{Width=new GridLength(28)});g.ColumnDefinitions.Add(new ColumnDefinition());var l=new StackPanel();var r=new StackPanel();Grid.SetColumn(r,2);for(int k=0;k<a.Count;k++)(k<a.Count-3?l:r).Children.Add(a[k]);g.Children.Add(l);g.Children.Add(r);adv=g;}
  // что считывать и относительно чего. Отсчёт угла начинается заново, поэтому выбор сразу сбрасывает центр
  Func<string,UIElement,UIElement> pick=(s,x)=>{var t=Txt(s);t.Width=150;t.VerticalAlignment=VerticalAlignment.Center;return Put(Line(t,x),0,0,0,8);};bool turn=c.Move==2;
  var src=Seg(AxisCfg.Moves,Enumerable.Range(0,3).Select(MoveName).ToArray(),c.Source,v=>{if(v=="yaw"&&c.ReturnSeconds==0)c.ReturnSeconds=60;if(v!="yaw"&&c.Frame=="handle")c.Frame="pad";c.Source=v;eng.Center();Changed();Build();});
  var frm=Seg(turn?new[]{"pad","handle","world"}:new[]{"pad","world"},turn?new[]{T("Геймпада","Controller"),T("Ручки джойстика","Joystick handle"),T("Мира","World")}:new[]{T("Геймпада","Controller"),T("Мира","World")},c.Frame,v=>{c.Frame=v;eng.Center();Changed();Build();});
  string note=c.Frame=="pad"?c.Move==0?T("Наклон вбок. Положение геймпада относительно пола не важно.","Tilting sideways. The position relative to the floor does not matter.")
    :c.Move==1?T("Наклон от себя и на себя. Положение геймпада относительно пола не важно.","Tilting away and toward you. The position relative to the floor does not matter.")
    :T("Поворот влево и вправо. Положение геймпада относительно пола не важно.","Turning left and right. The position relative to the floor does not matter.")
   :c.Frame=="handle"?T("Поворот вокруг оси, которая при сбросе центра смотрела вверх. Она наклоняется вместе с геймпадом.","Turning around the axis that pointed up at re-centering. It tilts with the controller.")
   :turn?T("Поворот вокруг вертикали. Чем сильнее крен геймпада, тем слабее отклик.","Turning around the vertical. The more the controller is rolled, the weaker the response.")
   :T("Наклон относительно пола.","Tilt relative to the floor.");
  var also=Enumerable.Range(0,3).Where(k=>k!=i&&P[k].Mode!="off"&&P[k].Move==c.Move).Select(AxisName).ToArray();
  var from=Put(Col(pick(T("Движение","Movement"),src),pick(T("Относительно","Relative to"),frm),Txt(note,13,Look.Soft),also.Length==0?null:Put(Txt(T("Это же движение считывает ось: ","Also read by: ")+string.Join(", ",also)+".",13,Look.Warn),0,4)),0,12);
  return Card(Col(head,Put(ex,0,6),from,mg,sens,foot,adv));}
 UIElement BindRow(string name,string hint,Func<string> get,Action<string> set,string id){var t=Txt(name,16,null,true);var b=Btn("",()=>{},null);b.MinWidth=230;b.FontSize=15;var x=Btn("▾",()=>{});Put(x,6);
  live.Add(()=>b.Content=capture==id?T("Нажмите кнопку… (Esc: отмена)","Press a button… (Esc: cancel)"):Bind.Label(get(),ru));b.Click+=(a,e)=>{capture=capture==id?null:id;captured=0;captureArmed=false;};
  x.Click+=(a,e)=>Menu(x,It(T("Нажатие тачпада","Touchpad press"),()=>{set("pad:TouchClick");Changed();}),It(T("Нажатие тачпада двумя пальцами","Two-finger touchpad press"),()=>{set("pad:TouchClick2");Changed();}),It(T("Касание тачпада","Touchpad touch"),()=>{set("pad:Touch");Changed();}),It(T("Очистить","Clear"),()=>{set("");Changed();}));
  return Col(t,Put(Txt(hint,13,Look.Soft),0,4,0,10),Line(b,x));}
 StackPanel ButtonsPage(){var p=P;
  var a=Card(BindRow(T("Сброс в центр","Re-center"),T("Кнопка, сочетание или клавиша клавиатуры.","A button, a combination or a keyboard key."),()=>p.ResetBind,v=>p.ResetBind=v,"reset"));
  var seg=Seg(new[]{"hold","toggle","active"},new[]{T("Пауза при удержании","Pause while held"),T("Переключение","Toggle"),T("Работа при удержании","Active while held")},p.PauseMode,m=>{p.PauseMode=m;Changed();});
  var b=Card(Col(BindRow(T("Пауза гироскопа","Gyro pause"),T("Пока пауза включена, оси стоят в центре и геймпад можно перехватить.","While paused, the axes stay at center and you can change your grip."),()=>p.PauseBind,v=>p.PauseBind=v,"pause"),Put(seg,0,12),Put(Sw(T("Устанавливать новый центр после паузы","Re-center after a pause"),p.CenterAfterPause,v=>p.CenterAfterPause=v),0,12)));
  return Col(a,b,Txt(T("Кнопка продолжает действовать и в игре, поэтому выберите свободную.","The button still acts in the game, so choose a free one."),13,Look.Soft));}
 StackPanel ProgramPage(){
  var pad=Card(Col(Put(Txt(T("Каким джойстиком программа представляется игре","Controller type presented to the game"),16,null,true),0,0,0,10),
   Seg(new[]{"ds4","x360"},new[]{T("DualShock 4: War Thunder и симуляторы","DualShock 4: War Thunder and simulators"),T("Xbox 360: игры только с геймпадом Xbox","Xbox 360: Xbox-only games")},S.Controller,v=>{S.Controller=v;Changed();})));
  var host=new TextBox{Text=S.Host,Width=150};host.LostKeyboardFocus+=(a,b)=>{var h=host.Text.Trim();S.Host=h==""?"127.0.0.1":h;host.Text=S.Host;Changed();};var port=new TextBox{Text=S.Port.ToString(),Width=70};port.LostKeyboardFocus+=(a,b)=>{int v;if(int.TryParse(port.Text,out v)&&v>0&&v<65536){S.Port=v;Changed();}port.Text=S.Port.ToString();};
  System.Windows.Automation.AutomationProperties.SetName(host,T("Адрес","Address"));System.Windows.Automation.AutomationProperties.SetName(port,T("Порт","Port"));
  var src=Card(Col(Txt(T("Источник гироскопа","Gyro source"),16,null,true),Put(Txt(T("DS4Windows или другой сервер cemuhook (DSU).","DS4Windows or another cemuhook (DSU) server."),13,Look.Soft),0,4,0,10),
   Line(Put(Col(Txt(T("Адрес","Address"),13,Look.Soft),host),0,0,14),Put(Col(Txt(T("Порт","Port"),13,Look.Soft),port),0,0,14),Col(Txt(T("Номер геймпада","Controller number"),13,Look.Soft),Seg(new[]{"0","1","2","3"},new[]{"1","2","3","4"},S.Slot.ToString(),v=>{S.Slot=int.Parse(v);eng.Center();Changed();})))));
  var sens=Card(Col(Txt(T("Датчики","Sensors"),16,null,true),
   Put(Sw(T("Компенсировать смещение гироскопа в неподвижном состоянии","Compensate gyro drift while the controller is still"),S.AutoCalibrate,v=>S.AutoCalibrate=v),0,4,0,4),
   Num(T("Время неподвижности до компенсации","Still time before compensation"),null,.5,10,.5,T("с","s"),()=>S.StillSeconds,v=>S.StillSeconds=v),Num(T("Допустимое дрожание в неподвижном состоянии","Allowed jitter while still"),null,.2,3,.1,T("°/с","°/s"),()=>S.StillThreshold,v=>S.StillThreshold=v),
   Num(T("Поправка по силе тяжести","Gravity correction time"),T("Меньше: точнее наклон, но сильнее реакция на рывки.","Lower: more accurate tilt, stronger reaction to jerks."),.1,5,.1,T("с","s"),()=>S.TiltTrustSeconds,v=>S.TiltTrustSeconds=v),Num(T("Допуск на рывки","Jerk tolerance"),T("При более сильном рывке поправка отключается.","Stronger jerks turn the correction off."),.02,.5,.01,"g",()=>S.TiltTolerance,v=>S.TiltTolerance=v),
   Num(T("Центрировать оси при потере связи через","Center the axes after losing the controller for"),null,100,5000,100,T("мс","ms"),()=>S.LostMs,v=>S.LostMs=(int)v)));
  var gen=Card(Col(Txt(T("Программа","Program"),16,null,true),Put(Sw(T("Запускать при входе в Windows","Start with Windows"),Autostart.On,v=>Autostart.On=v),0,10),Put(Sw(T("Автозапуск DS4Windows при старте программы","Start DS4Windows when the app starts"),S.AutoDs4,v=>S.AutoDs4=v),0,10),Put(Sw(T("Запускать свёрнутой в область уведомлений","Start minimized to the tray"),S.StartHidden,v=>S.StartHidden=v),0,10),Put(Sw(T("Сворачивать в область уведомлений при закрытии окна","Minimize to the tray when the window is closed"),S.CloseToTray,v=>S.CloseToTray=v),0,10,0,14),
   Put(Txt("Psychotic Controls "+Version+"\n"+T("Настройки: ","Settings: ")+store.Path,12.5,Look.Soft),0,0)));
  return Col(pad,src,sens,gen);}
 // ---------- обновление и назначение кнопок ----------
 void Tick(){if(!Quiet&&!IsVisible&&capture==null&&tray!=null)return;Capture();foreach(var f in live)f();}
 void Capture(){if(capture==null)return;uint b=eng.Buttons&~Bind.TouchBit;if(!captureArmed){captureArmed=b==0;return;}if(b!=0)captured|=b;else if(captured!=0){if((captured&1u<<18)!=0)captured&=~(1u<<17);SetBind(Bind.FromMask(captured));}}
 void SetBind(string v){if(capture=="reset")P.ResetBind=v;else P.PauseBind=v;capture=null;Changed();}
 void OnKey(object o,KeyEventArgs e){if(capture==null)return;e.Handled=true;var k=e.Key==Key.System?e.SystemKey:e.Key;if(k==Key.Escape){capture=null;return;}SetBind("key:"+KeyInterop.VirtualKeyFromKey(k));}
}
static class Autostart{const string K=@"Software\Microsoft\Windows\CurrentVersion\Run",N="PsychoticControls";
 public static bool On{get{using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(K))return k!=null&&k.GetValue(N)!=null;}
  set{using(var k=Microsoft.Win32.Registry.CurrentUser.CreateSubKey(K))if(value)k.SetValue(N,"\""+System.Reflection.Assembly.GetExecutingAssembly().Location+"\" --hidden");else k.DeleteValue(N,false);}}}
}
