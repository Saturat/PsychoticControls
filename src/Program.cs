using System;using System.Diagnostics;using System.IO;using System.Threading;using System.Windows;using System.Windows.Media;using System.Windows.Media.Imaging;using System.Reflection;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")][assembly:AssemblyTitle("Psychotic Controls")][assembly:AssemblyProduct("Psychotic Controls")][assembly:AssemblyDescription("Gyro to three analog axes")][assembly:AssemblyVersion("1.2.7.0")][assembly:AssemblyFileVersion("1.2.7.0")]
namespace Psychotic{static class Program{
 [STAThread]static void Main(string[] a){string cfg=null,shot=null;bool hidden=false,dry=false;string tab="axes";for(int i=0;i<a.Length;i++){if(a[i]=="--config"&&i+1<a.Length)cfg=a[++i];else if(a[i]=="--shot"&&i+2<a.Length){shot=a[++i];tab=a[++i];}else if(a[i]=="--hidden")hidden=true;else if(a[i]=="--dry")dry=true;}
  Environment.CurrentDirectory=AppDomain.CurrentDomain.BaseDirectory;var app=new Application{ShutdownMode=ShutdownMode.OnMainWindowClose};
  if(shot!=null){Shot.Take(cfg,shot,tab);return;}
  app.DispatcherUnhandledException+=(o,e)=>{Crash(e.Exception);e.Handled=false;};AppDomain.CurrentDomain.UnhandledException+=(o,e)=>Crash(e.ExceptionObject as Exception);
  // вторая копия той же сборки показывает уже открытое окно; другая сборка заменяет старую
  // --dry: проверка без виртуального джойстика, соседние программы не трогает
  string id=typeof(Program).Assembly.ManifestModule.ModuleVersionId.ToString("N")+(dry?"-dry":"");EventWaitHandle show;if(EventWaitHandle.TryOpenExisting("PsychoticControls_"+id,out show)){show.Set();return;}
  if(!dry){Replace(Process.GetCurrentProcess().ProcessName);Replace("GyroAxes");}show=new EventWaitHandle(false,EventResetMode.AutoReset,"PsychoticControls_"+id);
  var st=new Store(cfg);var en=new Engine(st,dry);var mon=new Monitor(st,en);var w=new MainWindow(st,en,mon);app.MainWindow=w;en.Start();mon.Start();w.Run();
  // первый запуск всегда с окном: иначе новый пользователь не увидит программу
  if(!hidden&&(st.Fresh||!st.S.StartHidden))w.Show();else if(!hidden)w.TrayTip();
  var th=new Thread(()=>{while(true){show.WaitOne();w.Dispatcher.BeginInvoke(new Action(w.Front));}}){IsBackground=true};th.Start();
  // установщик просит работающую программу закрыться этим сигналом
  var quit=new EventWaitHandle(false,EventResetMode.AutoReset,Store.QuitName(Assembly.GetExecutingAssembly().Location));new Thread(()=>{quit.WaitOne();w.Dispatcher.BeginInvoke(new Action(()=>{w.ReallyClose=true;w.Close();}));}){IsBackground=true}.Start();
  app.SessionEnding+=(o,e)=>{w.ReallyClose=true;st.Save();};app.Run();mon.End();en.End();}
 static void Replace(string name){var me=Process.GetCurrentProcess();foreach(var o in Process.GetProcessesByName(name))if(o.Id!=me.Id&&o.SessionId==me.SessionId)try{o.Kill();o.WaitForExit(3000);}catch(Exception e)when(e is System.ComponentModel.Win32Exception||e is InvalidOperationException){}}
 static void Crash(Exception e){try{File.AppendAllText(Path.Combine(Path.GetTempPath(),"PsychoticControls-crash.log"),DateTime.Now+"\r\n"+e+"\r\n\r\n");}catch(IOException){}}
}
/// Снимок окна в PNG без показа на экране: для проверки вёрстки и картинок в инструкцию. tab: axes|axes+|buttons|program|setup|loading
static class Shot{public static void Take(string cfg,string file,string tab){var st=new Store(cfg);var en=new Engine(st,true);var mon=new Monitor(st,en);var w=new MainWindow(st,en,mon){Quiet=true};
  if(tab.EndsWith("+")){tab=tab.TrimEnd('+');var f=typeof(MainWindow).GetField("more",BindingFlags.NonPublic|BindingFlags.Instance);((bool[])f.GetValue(w))[0]=true;((bool[])f.GetValue(w))[2]=true;}
  double[] an={14,-9,11},ra={48,-20,30},ou={.42,-.31,.25};var pose=Environment.GetEnvironmentVariable("SHOT_POSE");if(pose!=null)ou=Array.ConvertAll(pose.Split(' '),x=>double.Parse(x,System.Globalization.CultureInfo.InvariantCulture));for(int i=0;i<3;i++){en.M.Angle[i]=an[i];en.M.Rate[i]=ra[i];en.M.Out[i]=st.S.Current[i].Mode=="off"?0:ou[i];}en.Hz=626;en.Battery=4;en.Link=2;mon.Take();if(Environment.GetEnvironmentVariable("SHOT_OK")!=null)mon.Last=new Snapshot{Ds4Running=true,Profile="WT Air Sim",HidHide=true,ForeignX360=1,GameRunning=true,Steam=Environment.GetEnvironmentVariable("SHOT_OK")=="on"?"on":"off"};en.LastPacket=en.LastServer=Environment.TickCount;
  if(tab=="loading"){tab="setup";w.Frozen=true;}w.Tab=tab;w.Build();var root=(FrameworkElement)w.Content;w.Content=null;root.Resources=w.Resources;System.Windows.Documents.TextElement.SetFontFamily(root,w.FontFamily);System.Windows.Documents.TextElement.SetFontSize(root,w.FontSize);System.Windows.Documents.TextElement.SetForeground(root,Look.Ink);
  double W=1064,H=double.Parse(Environment.GetEnvironmentVariable("SHOT_H")??"741");var sz=new Size(W,H);root.Measure(sz);root.Arrange(new Rect(sz));root.UpdateLayout();root.Dispatcher.Invoke(()=>{},System.Windows.Threading.DispatcherPriority.Loaded);root.UpdateLayout();
  var b=new RenderTargetBitmap((int)(W*1.25),(int)(H*1.25),120,120,PixelFormats.Pbgra32);b.Render(root);var enc=new PngBitmapEncoder();enc.Frames.Add(BitmapFrame.Create(b));using(var o=File.Create(file))enc.Save(o);}}
}
