using System;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.Linq;using System.Runtime.Serialization;using System.Text;using System.Threading.Tasks;using System.Windows;using System.Windows.Controls;using System.Windows.Media;
namespace Psychotic{
[DataContract]class PresetInfo{[DataMember]public string path,name,date;[DataMember]public bool active;}
/// Ответ скрипта: последняя строка «RESULT {json}»
[DataContract]class ScriptResult{[DataMember]public bool ok,installed,running,profile,udp;[DataMember]public string error,exe,config,game;public string[] files;[DataMember]public PresetInfo[] presets;}
/// Вкладка Setup Wizard: показывает шаги и запускает скрипты из папки setup рядом с программой
partial class MainWindow{
 ScriptResult bus,ds4;List<PresetInfo> presets;readonly StringBuilder log=new StringBuilder();TextBlock logView,busyView;string busy;int busyCard;bool setupSeen,checkedAll;public bool Frozen;
 static string Dir{get{return System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"setup");}}
 static string Q(string s){return"\""+s.TrimEnd('\\')+"\"";}
 void Log(string s){log.AppendLine(s);if(logView!=null)logView.Text=log.ToString().TrimEnd();}
 async Task<ScriptResult> Script(string name,string args,bool show){
  var i=new ProcessStartInfo(System.IO.Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "+Q(System.IO.Path.Combine(Dir,name))+" -Lang "+S.Language+" "+args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8};
  ScriptResult r=null;string raw=null;Action<string> line=s=>{if(s==null)return;if(s.StartsWith("RESULT "))raw=s.Substring(7);else if(show)Dispatcher.BeginInvoke(new Action(()=>Log(s)));};
  try{using(var p=Process.Start(i)){p.OutputDataReceived+=(a,b)=>line(b.Data);p.BeginOutputReadLine();var err=p.StandardError.ReadToEndAsync();
    if(Quiet){p.WaitForExit();}else await Task.Run(()=>p.WaitForExit());var e=Quiet?err.Result:await err;if(raw!=null)r=Json.Parse<ScriptResult>(raw);else if(e!="")Log(e.Trim());}}
  catch(System.ComponentModel.Win32Exception e){Log(e.Message);}catch(SerializationException e){Log(e.Message);}
  return r??new ScriptResult{error="?"};}
 /// Одновременно работает один скрипт; на это время кнопки выключены
 async Task Work(int card,string what,Func<Task> f){if(busy!=null)return;busy=what;busyCard=card;if(!Quiet&&(Tab=="setup"&&checkedAll||Tab=="wt"))Build();try{await f();}finally{busy=null;}if(!Quiet&&(Tab=="setup"||Tab=="wt"))Build();}
 /// Сменить подпись под анимацией, не трогая саму анимацию
 void Now(string s){busy=s;if(busyView!=null)busyView.Text=s;}
 /// Анимация с подписью внутри карточки, пока работает её скрипт
 UIElement Wait(){busyView=Txt(busy,13.5);busyView.VerticalAlignment=VerticalAlignment.Center;var l=Put(Line(new Loader(26),Put(busyView,12)),0,14);l.Loaded+=(o,e)=>l.BringIntoView();return l;}
 async Task Look1(){try{Now(T("Проверка драйвера ViGEmBus…","Checking the ViGEmBus driver…"));bus=await Script("vigembus.ps1","",false);Now(T("Поиск DS4Windows и его настроек…","Looking for DS4Windows and its settings…"));ds4=await Script("ds4windows.ps1",Ds4Args(),false);await FindGame();}finally{checkedAll=true;}}
 // ---------- запуск DS4Windows ----------
 int ds4Start;bool ds4Known,ds4Finding;
 string Ds4Exe{get{if(S.Ds4Path!=""&&File.Exists(S.Ds4Path))return S.Ds4Path;return ds4!=null&&!string.IsNullOrEmpty(ds4.exe)&&File.Exists(ds4.exe)?ds4.exe:"";}}
 /// Найти DS4Windows; при старте программы ещё и запустить, если это разрешено в настройках
 async Task FindDs4(bool start){if(ds4Finding)return;ds4Finding=true;try{if(Ds4Exe==""){var r=await Script("ds4windows.ps1",Ds4Args(),false);if(r.ok)ds4=r;}ds4Known=true;if(start&&S.AutoDs4&&Ds4Exe!="")StartDs4();}finally{ds4Finding=false;}}
 void StartDs4(){string x=Ds4Exe;if(x==""||Monitor.Run("DS4Windows"))return;
  // при проверке (--dry) настоящая программа не запускается
  if(eng.Pad.Dry&&Environment.GetEnvironmentVariable("PSYCHOTIC_DS4")!=x)return;
  try{Process.Start(new ProcessStartInfo(x,"-m"){WorkingDirectory=System.IO.Path.GetDirectoryName(x),UseShellExecute=true});ds4Start=Environment.TickCount|1;}catch(System.ComponentModel.Win32Exception e){Log("DS4Windows: "+e.Message);}}
 string Ds4Args(){return"-Port "+S.Port+(S.Ds4Path==""?"":" -Exe "+Q(S.Ds4Path));}
 StackPanel SetupPage(){if(!setupSeen&&!Frozen){setupSeen=true;if(Quiet)Work(0,"",Look1).Wait();// через очередь окна: при первом запуске страница строится до начала его работы, и ожидание не вернулось бы в поток окна
   else Dispatcher.BeginInvoke(new Action(()=>{var t=Work(0,T("Проверка установленных компонентов…","Checking what is already installed…"),Look1);}));}
  if(!checkedAll){busyView=Txt(busy??T("Проверка установленных компонентов…","Checking what is already installed…"),15);busyView.TextAlignment=TextAlignment.Center;var l=new Loader(96){HorizontalAlignment=HorizontalAlignment.Center};return Put(Col(l,Put(busyView,0,22)),0,150);}
  logView=Txt(log.ToString().TrimEnd(),12.5,Look.Soft);logView.FontFamily=new FontFamily("Consolas");
  busyView=null;var lc=Card(Col(Put(Txt(T("Журнал","Log"),16,null,true),0,0,0,8),logView));lc.Visibility=log.Length>0||busy!=null?Visibility.Visible:Visibility.Collapsed;
  return Col(SteamCard(),BusCard(),Ds4Card(),DoubleCard(),GameCard(),lc);}
 UIElement Head(string n,string title,bool? ok,string state){var g=new DockPanel();var st=Txt(state,13,ok==true?Look.Good:ok==false?Look.Warn:Look.Soft);st.VerticalAlignment=VerticalAlignment.Center;st.TextWrapping=TextWrapping.NoWrap;DockPanel.SetDock(st,Dock.Right);g.Children.Add(st);g.Children.Add(Line(Txt(n,19,(Brush)Resources["Hot"],true),Put(Txt(title,19,null,true),12)));return g;}
 Button Do(string s,Action f,string style=null){var b=Btn(s,f,style);b.IsEnabled=busy==null;b.HorizontalAlignment=HorizontalAlignment.Left;return b;}
 UIElement SteamCard(){var m=mon.Last??new Snapshot();bool off=m.Steam=="none"||m.Steam=="off",ok=off||S.SteamOk,pic=m.Steam!="none"&&File.Exists(SteamShot),open=steamPic??!ok;
  return Card(Col(Head("1",T("Виртуальный геймпад Steam","Steam virtual controller"),ok,m.Steam=="none"?T("Steam не установлен","Steam not installed"):ok?T("Отключён","Off"):m.Steam=="on"?T("Включён","On"):T("Требуется проверка","Check required")),
   Put(Txt(T("Steam Input создаёт собственный виртуальный геймпад и перехватывает управление. Это вызывает двойные нажатия и неверную работу осей, поэтому отключите его до остальной настройки.","Steam Input creates its own virtual controller and intercepts input. This causes doubled inputs and incorrect axes, so turn it off before the rest of the setup."),13,Look.Soft),0,6),
   m.Steam=="none"?null:Put(Txt(T("1. Откройте Steam → Settings (Настройки) → Controller (Контроллер) → Advanced Settings (Дополнительные настройки).\n2. Enable Steam Input for Xbox controllers: отключите.\n3. PlayStation Controller Support: выберите Not Enabled (Не включено).\n4. Переключатели для Switch Pro и generic controllers также отключите.\n5. Если War Thunder запускается через Steam: Библиотека → War Thunder → Свойства → Контроллер → отключите Steam Input для игры.","1. Open Steam → Settings → Controller → Advanced Settings.\n2. Enable Steam Input for Xbox controllers: turn off.\n3. PlayStation Controller Support: select Not Enabled.\n4. Turn off the switches for Switch Pro and generic controllers as well.\n5. If War Thunder is started through Steam: Library → War Thunder → Properties → Controller → disable Steam Input for the game.")),0,10),
   m.Steam=="none"?null:Put(Line(Do(T("Открыть настройки Steam","Open Steam settings"),()=>{try{Process.Start("steam://open/settings");}catch(System.ComponentModel.Win32Exception e){Log(e.Message);}},ok?null:"Primary"),off?null:Put(Sw(T("Steam Input отключён","Steam Input is turned off"),S.SteamOk,v=>{S.SteamOk=v;Changed();Dispatcher.BeginInvoke(new Action(Build));}),16,6),pic?Put(Do(open?T("Скрыть снимок экрана","Hide screenshot"):T("Показать снимок экрана","Show screenshot"),()=>{steamPic=!open;Build();},"Link"),16,6):null),0,12),
   pic&&open?SteamPicture():null));}
 static readonly string SteamShot=System.IO.Path.Combine(Dir,@"data\steam-input.png");bool? steamPic;
 /// Снимок окна Steam с отмеченными настройками, чётко и не крупнее оригинала
 UIElement SteamPicture(){var b=new System.Windows.Media.Imaging.BitmapImage();b.BeginInit();b.CacheOption=System.Windows.Media.Imaging.BitmapCacheOption.OnLoad;b.UriSource=new Uri(SteamShot);b.EndInit();
  var i=new Image{Source=b,Stretch=Stretch.Uniform,StretchDirection=StretchDirection.DownOnly,MaxWidth=b.PixelWidth,HorizontalAlignment=HorizontalAlignment.Left};RenderOptions.SetBitmapScalingMode(i,BitmapScalingMode.HighQuality);System.Windows.Automation.AutomationProperties.SetName(i,T("Настройки контроллера в Steam","Steam controller settings"));return Put(i,0,14);}
 // ---------- дублирование джойстиков ----------
 string seen,tried;bool foundRunning;
 /// Новые данные о системе: обновить карточки и, если это разрешено, скрыть вновь подключённый геймпад
 void Seen(Snapshot m){var k=m.Double+m.Steam+m.HidHide+string.Join("|",m.Devices.Select(d=>d.Instance));bool diff=seen!=null&&k!=seen;seen=k;
  if(m.Ds4Running&&Ds4Exe==""&&ds4Known&&!foundRunning){foundRunning=true;var f=FindDs4(false);}
  if(m.Physical==null)tried=null;else if(S.AutoHide&&m.HidHide&&busy==null&&!eng.Pad.Dry&&tried!=m.Physical.Instance){tried=m.Physical.Instance;var t=Work(4,T("Скрытие физического геймпада…","Hiding the physical controller…"),FixDouble);return;}
  if(diff&&Tab=="setup"&&checkedAll&&busy==null)Build();}
 string HideArgs(string action,IEnumerable<string> dev){var cli=eng.Pad.Dry?Environment.GetEnvironmentVariable("PSYCHOTIC_HIDHIDE"):null;return"-Action "+action+" -Devices "+Q(string.Join("|",dev))+(ds4!=null&&!string.IsNullOrEmpty(ds4.exe)?" -Exe "+Q(ds4.exe):"")+(string.IsNullOrEmpty(cli)?"":" -Cli "+Q(cli));}
 async Task FixDouble(){var m=mon.Last;if(m==null)return;
  if(m.Double=="physical"){if(ds4==null)ds4=await Script("ds4windows.ps1",Ds4Args(),false);var dev=new[]{m.Physical.Instance,m.Physical.Parent}.Where(x=>!string.IsNullOrEmpty(x)).ToArray();var r=await Script("hidhide.ps1",HideArgs("run",dev),true);
   if(r.ok){S.Hidden=S.Hidden.Union(dev).ToList();S.AutoHide=true;Changed();mon.HiddenAt=DateTime.Now;}}
  else if(m.Double=="twin"&&m.OutType=="DS4"){Ds4Link.Send("LoadProfile."+(S.Slot+1)+".WT Air Sim");Log(T("В DS4Windows выбран профиль WT Air Sim: он не создаёт второй DualShock 4.","The WT Air Sim profile was selected in DS4Windows: it does not create a second DualShock 4."));await Task.Delay(1500);}
  bool was=m.Double=="physical";await Task.Run(()=>mon.Take());if(was&&mon.Last.Double=="physical")Log(T("Геймпад остаётся видимым для игр. Отключите и подключите его повторно, затем перезагрузите компьютер, если состояние не изменится.","The controller is still visible to games. Reconnect it, then restart the computer if the status does not change."));}
 async Task Unhide(){var r=await Script("hidhide.ps1",HideArgs("undo",S.Hidden),true);if(r.ok){S.Hidden=new List<string>();S.AutoHide=false;Changed();}await Task.Run(()=>mon.Take());}
 string DeviceName(GameDevice d){string n=d.Vid==0x54C&&d.IsDs4?"DualShock 4":d.Vid==0x54C&&(d.Pid==0xCE6||d.Pid==0xDF2)?"DualSense":d.Vid==0x45E?"Xbox":d.Vid.ToString("X4")+":"+d.Pid.ToString("X4");
  return n+(d.Virtual?d.Index==eng.Pad.Index&&d.IsDs4==(S.Controller=="ds4")?T(" (виртуальный, Psychotic Controls)"," (virtual, Psychotic Controls)"):!d.IsDs4&&mon.Last.OutType!="DS4"&&mon.Last.Ds4Running&&d==mon.Last.Devices.First(q=>q.Virtual&&!q.IsDs4)?T(" (виртуальный, DS4Windows)"," (virtual, DS4Windows)"):T(" (виртуальный, другая программа)"," (virtual, another app)"):d==mon.Last.Physical?T(" (физический, должен быть скрыт)"," (physical, should be hidden)"):T(" (отдельное устройство)"," (separate device)"));}
 UIElement DoubleCard(){var m=mon.Last;bool ok=m!=null&&m.Double=="";bool can=m!=null&&(m.Double=="physical"||m.Double=="twin"&&m.OutType=="DS4");
  var list=m==null?null:Txt(T("Доступны игре: ","Available to the game: ")+(m.Devices.Count==0?T("нет устройств","no devices"):string.Join(", ",m.Devices.Select(DeviceName)))+".");
  var fix=can?Do(m.Double=="physical"&&!m.HidHide?T("Установить HidHide и исправить","Install HidHide and fix"):T("Исправить","Fix"),()=>{var t=Work(4,T("Устранение дублирования…","Removing duplicates…"),FixDouble);},"Primary"):null;
  var undo=S.Hidden.Count>0?Do(T("Вернуть видимость геймпада","Make the controller visible again"),()=>{var t=Work(4,T("Восстановление видимости…","Restoring visibility…"),Unhide);},"Link"):null;
  return Card(Col(Head("4",T("Дублирование джойстиков","Duplicate controllers"),m==null?(bool?)null:ok,m==null?"":ok?T("Не обнаружено","None"):T("Обнаружено","Detected")),
   Put(Txt(T("Если игра видит физический геймпад вместе с виртуальным, действия выполняются дважды, а оси мешают друг другу. Программа скрывает физический геймпад от игр с помощью драйвера HidHide. DS4Windows сохраняет к нему доступ.","If the game sees the physical controller along with the virtual one, inputs are doubled and the axes conflict. The app hides the physical controller from games with the HidHide driver. DS4Windows keeps access to it."),13,Look.Soft),0,6),
   ok||m==null?null:Put(Txt(DoubleText(m),13.5,Look.Warn),0,10),list==null?null:Put(list,0,10),
   busy!=null&&busyCard==4?Wait():Col(fix==null&&undo==null?null:Put(Line(fix,undo==null?null:Put(undo,fix==null?0:14)),0,12),m!=null&&m.HidHide?Put(Sw(T("Исправлять автоматически при подключении геймпада","Fix automatically when the controller connects"),S.AutoHide,v=>{S.AutoHide=v;tried=null;mon.Refresh();}),0,12):null)));}
 UIElement BusCard(){bool ok=bus!=null&&bus.installed;
  return Card(Col(Head("2",T("Драйвер ViGEmBus","ViGEmBus driver"),bus==null?(bool?)null:ok,bus==null?"":ok?T("Установлен","Installed"):T("Не установлен","Not installed")),Put(Txt(T("Обеспечивает создание виртуального джойстика, который использует игра.","Provides the virtual controller that the game uses."),13,Look.Soft),0,6),
   busy!=null&&busyCard==2?Wait():ok?null:Put(Do(T("Скачать и установить","Download and install"),()=>{var t=Work(2,T("Установка ViGEmBus…","Installing ViGEmBus…"),async()=>{bus=await Script("vigembus.ps1","-Action run",true);});},"Primary"),0,12)));}
 UIElement Ds4Card(){bool has=ds4!=null&&!string.IsNullOrEmpty(ds4.exe),data=Environment.TickCount-eng.LastPacket<3000,ok=has&&ds4.profile&&(data||ds4.udp);
  Action run=()=>{var t=Work(3,T("Настройка DS4Windows…","Setting up DS4Windows…"),async()=>{ds4=await Script("ds4windows.ps1","-Action run "+Ds4Args(),true);if(!ds4.ok)ds4=await Script("ds4windows.ps1",Ds4Args(),false);});};
  Action pick=()=>{var d=new Microsoft.Win32.OpenFileDialog{Filter="DS4Windows.exe|DS4Windows.exe"};if(d.ShowDialog(this)==true){S.Ds4Path=d.FileName;Changed();var t=Work(3,T("Проверка…","Checking…"),async()=>{ds4=await Script("ds4windows.ps1",Ds4Args(),false);});}};
  var b=ds4==null?null:ok?Do(T("Повторить настройку","Repeat setup"),run):Do(has?T("Настроить","Set up"):T("Скачать и настроить","Download and set up"),run,"Primary");
  return Card(Col(Head("3","DS4Windows",ds4==null?(bool?)null:ok,ds4==null?"":ok?T("Настроен","Ready"):has?T("Требуется настройка","Needs setup"):T("Не найден","Not found")),
   Put(Txt(T("Программа включает передачу данных гироскопа и добавляет профиль «WT Air Sim» для самолётов и вертолётов. Остальные профили не изменяются, для прежних настроек создаётся резервная копия. На время настройки геймпад отключается на несколько секунд.","The app turns on gyro output and adds the “WT Air Sim” profile for planes and helicopters. Other profiles are not changed and the previous settings are backed up. The controller disconnects for a few seconds during the setup."),13,Look.Soft),0,6),
   busy!=null&&busyCard==3?Wait():b==null?null:Put(Line(b,has?null:Put(Do(T("Указать установленный DS4Windows…","Locate an installed DS4Windows…"),pick,"Link"),14)),0,12)));}
 UIElement GameCard(){bool ok=presets!=null;
  return Card(Col(Head("5",T("Управление War Thunder","War Thunder controls"),S.GamePath==""?(bool?)false:ok?true:(bool?)null,S.GamePath==""?T("Укажите папку игры","Choose the game folder"):ok?T("Игра найдена","Game found"):""),
   Put(Txt(T("Чтобы игра слушалась гироскопа, ей нужен файл управления. Создайте его в редакторе: он добавит гироскоп к вашему управлению, а при желании позволит изменить любую кнопку и ось.","The game needs a controls file to follow the gyro. Create it in the editor: it adds the gyro to your controls and lets you change any button or axis."),13,Look.Soft),0,6,0,12),
   busy!=null&&busyCard==5?Wait():Col(GameFolder(),Put(Do(T("Открыть редактор управления","Open the controls editor"),()=>{Tab="wt";Build();},"Primary"),0,12))));}
}}
