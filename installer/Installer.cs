using System;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.IO.Compression;using System.Linq;using System.Reflection;using System.Runtime.InteropServices;using System.Text;using System.Threading;using System.Threading.Tasks;using System.Windows;using System.Windows.Controls;using System.Windows.Markup;using System.Windows.Media;using Microsoft.Win32;
[assembly:System.Runtime.Versioning.TargetFramework(".NETFramework,Version=v4.7.2")][assembly:AssemblyTitle("Psychotic Controls Setup")][assembly:AssemblyProduct("Psychotic Controls")][assembly:AssemblyVersion("1.2.0.0")][assembly:AssemblyFileVersion("1.2.0.0")]
namespace Psychotic{
/// Установка для текущего пользователя, без прав администратора. Файлы программы лежат внутри установщика (payload.zip).
/// Удаление убирает только файлы из этого списка: посторонние файлы в папке остаются
class Package{
 public const string Exe="PsychoticControls.exe",Un="Uninstall.exe",Version="1.2.0";
 public string Dir,Suffix="";public Action<string> Say=s=>{};public string Lang="ru";
 string T(string r,string e){return Lang=="ru"?r:e;}
 string Title{get{return"Psychotic Controls"+Suffix;}}string Key{get{return@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PsychoticControls"+Suffix;}}
 string StartLink{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),Title+".lnk");}}string DeskLink{get{return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),Title+".lnk");}}
 public static string DefaultDir{get{using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\PsychoticControls")){var d=k==null?null:k.GetValue("InstallLocation") as string;return string.IsNullOrEmpty(d)?Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),@"Programs\PsychoticControls"):d;}}}
 static ZipArchive Payload(){return new ZipArchive(Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip"),ZipArchiveMode.Read);}
 /// Путь внутри папки программы: в архиве всё лежит в PsychoticControls\
 static string Rel(ZipArchiveEntry e){var n=e.FullName.Replace('/','\\');int i=n.IndexOf('\\');n=i<0?n:n.Substring(i+1);return n.EndsWith("\\")?"":n;}
 bool Mine(Process p){try{return string.Equals(p.MainModule.FileName,Path.Combine(Dir,Exe),StringComparison.OrdinalIgnoreCase);}catch(System.ComponentModel.Win32Exception){return false;}catch(InvalidOperationException){return false;}}
 Process[] Running(){return Process.GetProcessesByName("PsychoticControls").Where(Mine).ToArray();}
 /// Закрывается только копия из этой папки: сначала по-хорошему, с сохранением настроек
 public void CloseApp(){if(Running().Length==0)return;Say(T("Закрытие программы…","Closing the app…"));EventWaitHandle q;if(EventWaitHandle.TryOpenExisting(Store.QuitName(Path.Combine(Dir,Exe)),out q)){q.Set();q.Dispose();}
  for(int i=0;i<25&&Running().Length>0;i++)Thread.Sleep(200);foreach(var p in Running())try{p.Kill();p.WaitForExit(3000);}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}}
 /// Ярлык через IShellLinkW: WScript.Shell не принимает русские буквы в пути, если язык системы другой
 static void Link(string file,string target){var l=(IShellLinkW)new ShellLink();try{l.SetPath(target);l.SetWorkingDirectory(Path.GetDirectoryName(target));((System.Runtime.InteropServices.ComTypes.IPersistFile)l).Save(file,true);}finally{Marshal.ReleaseComObject(l);}}
 [ComImport,Guid("00021401-0000-0000-C000-000000000046")]class ShellLink{}
 [ComImport,Guid("000214F9-0000-0000-C000-000000000046"),InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]interface IShellLinkW{
  void GetPath(IntPtr f,int n,IntPtr d,uint g);void GetIDList(out IntPtr p);void SetIDList(IntPtr p);void GetDescription(IntPtr s,int n);void SetDescription([MarshalAs(UnmanagedType.LPWStr)]string s);void GetWorkingDirectory(IntPtr s,int n);void SetWorkingDirectory([MarshalAs(UnmanagedType.LPWStr)]string s);
  void GetArguments(IntPtr s,int n);void SetArguments([MarshalAs(UnmanagedType.LPWStr)]string s);void GetHotkey(out short k);void SetHotkey(short k);void GetShowCmd(out int c);void SetShowCmd(int c);void GetIconLocation(IntPtr s,int n,out int i);void SetIconLocation([MarshalAs(UnmanagedType.LPWStr)]string s,int i);
  void SetRelativePath([MarshalAs(UnmanagedType.LPWStr)]string s,uint r);void Resolve(IntPtr h,uint f);void SetPath([MarshalAs(UnmanagedType.LPWStr)]string s);}
 public void Install(bool desktop){CloseApp();Say(T("Копирование файлов…","Copying files…"));Directory.CreateDirectory(Dir);long size=0;
  using(var z=Payload())foreach(var e in z.Entries){var r=Rel(e);if(r=="")continue;var f=Path.Combine(Dir,r);Directory.CreateDirectory(Path.GetDirectoryName(f));e.ExtractToFile(f,true);size+=e.Length;}
  var me=Assembly.GetExecutingAssembly().Location;var un=Path.Combine(Dir,Un);if(!string.Equals(me,un,StringComparison.OrdinalIgnoreCase))File.Copy(me,un,true);size+=new FileInfo(un).Length;
  Say(T("Создание ярлыков…","Creating shortcuts…"));var exe=Path.Combine(Dir,Exe);Link(StartLink,exe);if(desktop)Link(DeskLink,exe);
  using(var k=Registry.CurrentUser.CreateSubKey(Key)){k.SetValue("DisplayName",Title);k.SetValue("DisplayVersion",Version);k.SetValue("Publisher","Saturat");k.SetValue("DisplayIcon",exe);k.SetValue("InstallLocation",Dir);k.SetValue("UninstallString","\""+un+"\" --uninstall");k.SetValue("QuietUninstallString","\""+un+"\" --uninstall --silent");k.SetValue("EstimatedSize",(int)(size/1024));k.SetValue("NoModify",1);k.SetValue("NoRepair",1);}}
 /// Геймпад, скрытый программой, без неё остался бы невидимым для игр
 public bool Unhide(){var f=Path.Combine(Dir,"settings.json");if(!File.Exists(f)||!Monitor.HasHidHide())return true;Settings s;try{s=Json.Parse<Settings>(File.ReadAllText(f));}catch(System.Runtime.Serialization.SerializationException){return true;}
  if(s.Hidden==null||s.Hidden.Count==0)return true;Say(T("Восстановление видимости геймпада…","Making the controller visible again…"));
  using(var p=Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,@"WindowsPowerShell\v1.0\powershell.exe"),"-NoProfile -NonInteractive -ExecutionPolicy Bypass -File \""+Path.Combine(Dir,@"setup\hidhide.ps1")+"\" -Action undo -Devices \""+string.Join("|",s.Hidden)+"\""){UseShellExecute=false,CreateNoWindow=true})){p.WaitForExit();return p.ExitCode==0;}}
 public void Remove(bool settings){Say(T("Удаление файлов…","Removing files…"));var list=new List<string>();using(var z=Payload())list.AddRange(z.Entries.Select(Rel).Where(r=>r!=""));list.Add(Un);if(settings)list.AddRange(new[]{"settings.json","settings.json.tmp","settings.json.broken"});
  foreach(var r in list){var f=Path.Combine(Dir,r);for(int i=0;File.Exists(f);i++)try{File.Delete(f);}catch(Exception e)when((e is IOException||e is UnauthorizedAccessException)&&i<15){Thread.Sleep(200);}}
  foreach(var d in list.Select(r=>Path.GetDirectoryName(Path.Combine(Dir,r))).Distinct().OrderByDescending(d=>d.Length))if(Directory.Exists(d)&&!Directory.EnumerateFileSystemEntries(d).Any())Directory.Delete(d);
  var up=Path.Combine(Dir,"setup");if(Directory.Exists(up)&&!Directory.EnumerateFileSystemEntries(up).Any())Directory.Delete(up);if(Directory.Exists(Dir)&&!Directory.EnumerateFileSystemEntries(Dir).Any())Directory.Delete(Dir);
  foreach(var l in new[]{StartLink,DeskLink})if(File.Exists(l))File.Delete(l);
  using(var k=Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run",true)){var v=k==null?null:k.GetValue("PsychoticControls") as string;if(v!=null&&v.IndexOf(Path.Combine(Dir,Exe),StringComparison.OrdinalIgnoreCase)>=0)k.DeleteValue("PsychoticControls",false);}
  Registry.CurrentUser.DeleteSubKeyTree(Key,false);}
}
static class InstallerMain{
 // --silent, --dir папка, --desktop, --uninstall, --remove-settings; --suffix текст отделяет проверочную установку от настоящей
 [STAThread]static int Main(string[] a){Func<string,bool> has=n=>a.Contains(n);Func<string,string> val=n=>{int i=Array.IndexOf(a,n);return i>=0&&i+1<a.Length?a[i+1]:null;};
  var me=Assembly.GetExecutingAssembly().Location;
  // двойной щелчок по Uninstall.exe идёт без параметров: назначение видно по имени файла
  bool un=has("--uninstall")||string.Equals(Path.GetFileName(me),Package.Un,StringComparison.OrdinalIgnoreCase),quiet=has("--silent");var p=new Package{Suffix=val("--suffix")??"",Dir=Path.GetFullPath(val("--dir")??(un?Path.GetDirectoryName(me):Package.DefaultDir)).TrimEnd('\\')};
  var c=System.Globalization.CultureInfo.CurrentUICulture;p.Lang="ru uk be kk".Split(' ').Contains(c.TwoLetterISOLanguageName)||"ru uk be kk".Split(' ').Contains(System.Globalization.CultureInfo.CurrentCulture.TwoLetterISOLanguageName)?"ru":"en";
  // программа удаления не может стереть себя: работает её копия из временной папки
  if(un&&string.Equals(Path.GetDirectoryName(me),p.Dir,StringComparison.OrdinalIgnoreCase)){var d=Directory.CreateDirectory(Path.Combine(Path.GetTempPath(),"PsychoticControls-uninstall")).FullName;var t=Path.Combine(d,Guid.NewGuid().ToString("N")+".exe");File.Copy(me,t,true);
   using(var q=Process.Start(new ProcessStartInfo(t,"--uninstall --dir \""+p.Dir+"\""+(quiet?" --silent":"")+(has("--remove-settings")?" --remove-settings":"")+(p.Suffix==""?"":" --suffix \""+p.Suffix+"\"")){UseShellExecute=false}))return 0;}
  if(quiet)try{if(un){p.CloseApp();bool ok=p.Unhide();p.Remove(has("--remove-settings"));return ok?0:2;}p.Install(has("--desktop"));return 0;}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is COMException){Console.Error.WriteLine(e.Message);return 1;}
  new Application().Run(new InstallerWindow(p,un));return 0;}
}
class InstallerWindow:Window{
 readonly Package p;readonly bool un;bool busy,desktop=true,settings;string error;TextBlock step;
 string T(string r,string e){return p.Lang=="ru"?r:e;}
 public InstallerWindow(Package pk,bool uninstall){p=pk;un=uninstall;Title="Psychotic Controls";Width=580;SizeToContent=SizeToContent.Height;ResizeMode=ResizeMode.CanMinimize;WindowStartupLocation=WindowStartupLocation.CenterScreen;Background=Look.Bg;Foreground=Look.Ink;FontFamily=new FontFamily("Segoe UI");FontSize=13.5;UseLayoutRounding=true;TextOptions.SetTextFormattingMode(this,TextFormattingMode.Display);
  using(var r=typeof(InstallerWindow).Assembly.GetManifestResourceStream("Styles.xaml"))Resources=(ResourceDictionary)XamlReader.Load(r);
  using(var i=typeof(InstallerWindow).Assembly.GetManifestResourceStream("icon.ico")){var m=new MemoryStream();i.CopyTo(m);m.Position=0;Icon=System.Windows.Media.Imaging.BitmapFrame.Create(m,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);}
  Closing+=(a,b)=>b.Cancel=busy;Start();}
 static TextBlock Txt(string s,double size=13.5,Brush c=null,bool head=false){var t=new TextBlock{Text=s,FontSize=size,Foreground=c??Look.Ink,TextWrapping=TextWrapping.Wrap};if(head)t.FontFamily=Look.Head;return t;}
 static T At<T>(T e,double l,double t,double r=0,double b=0)where T:FrameworkElement{e.Margin=new Thickness(l,t,r,b);return e;}
 Button Btn(string s,Action f,string style=null){var b=new Button{Content=s};if(style!=null)b.Style=(Style)Resources[style];b.Click+=(x,y)=>f();return b;}
 void Page(string title,params UIElement[] a){var col=new StackPanel{Margin=new Thickness(28,24,28,26)};var top=new DockPanel();
  if(!busy){var seg=new StackPanel{Orientation=Orientation.Horizontal};foreach(var k in new[]{"ru","en"}){var key=k;var r=new RadioButton{Content=k.ToUpperInvariant(),IsChecked=p.Lang==k};r.Checked+=(x,y)=>{p.Lang=key;if(again!=null)again();};seg.Children.Add(r);}var bd=new Border{Background=(Brush)Resources["Panel"],CornerRadius=new CornerRadius(6),Padding=new Thickness(3),Child=seg};DockPanel.SetDock(bd,Dock.Right);top.Children.Add(bd);}
  var h=new StackPanel{Orientation=Orientation.Horizontal};h.Children.Add(new Rings{Width=34,Height=34,Weight=24,V=new[]{.62,-.45,.3}});h.Children.Add(At(Txt(title,20,null,true),14,4));top.Children.Add(h);col.Children.Add(top);foreach(var x in a)if(x!=null)col.Children.Add(x);Content=col;}
 Action again;
 void Start(){again=Start;if(un){var cs=new CheckBox{Content=T("Удалить настройки и профили","Remove settings and profiles"),IsChecked=settings};cs.Checked+=(x,y)=>settings=true;cs.Unchecked+=(x,y)=>settings=false;
   Page(T("Удаление Psychotic Controls","Remove Psychotic Controls"),Cat(),At(Txt(T("Программа будет удалена из папки ","The app will be removed from ")+p.Dir+T(". DS4Windows, ViGEmBus и HidHide сохраняются: их удаляют отдельно в параметрах Windows.",". DS4Windows, ViGEmBus and HidHide are kept: remove them separately in Windows settings."),13.5,Look.Soft),0,18),At(cs,0,16),Err(),Buttons(T("Удалить","Remove"),Go));return;}
  var box=new TextBox{Text=p.Dir,VerticalContentAlignment=VerticalAlignment.Center};box.TextChanged+=(x,y)=>p.Dir=box.Text.Trim().Trim('"').TrimEnd('\\');System.Windows.Automation.AutomationProperties.SetName(box,T("Папка установки","Install folder"));
  var br=Btn(T("Выбрать…","Browse…"),()=>{using(var d=new System.Windows.Forms.FolderBrowserDialog{SelectedPath=p.Dir})if(d.ShowDialog()==System.Windows.Forms.DialogResult.OK){var s=d.SelectedPath;
    // в чужую непустую папку программа не ставится россыпью
    if(!File.Exists(Path.Combine(s,Package.Exe))&&Directory.EnumerateFileSystemEntries(s).Any())s=Path.Combine(s,"PsychoticControls");box.Text=s;}});
  var row=new DockPanel();At(br,8,0);DockPanel.SetDock(br,Dock.Right);row.Children.Add(br);row.Children.Add(box);var cb=new CheckBox{Content=T("Создать ярлык на рабочем столе","Create a desktop shortcut"),IsChecked=desktop};cb.Checked+=(x,y)=>desktop=true;cb.Unchecked+=(x,y)=>desktop=false;
  Page(T("Установка Psychotic Controls ","Install Psychotic Controls ")+Package.Version,At(Txt(T("Гироскоп геймпада в качестве джойстика с тремя осями. Права администратора не требуются. При обновлении настройки сохраняются.","Controller gyro as a three-axis joystick. Administrator rights are not required. Settings are kept when updating."),13.5,Look.Soft),0,18),
   At(Txt(T("Папка установки","Install folder"),13,Look.Soft),0,18,0,6),row,At(cb,0,16),Err(),Buttons(T("Установить","Install"),Go));}
 /// Картинка окна удаления со скруглёнными углами
 static UIElement Cat(){using(var r=typeof(InstallerWindow).Assembly.GetManifestResourceStream("uninstall.jpg")){var m=new MemoryStream();r.CopyTo(m);m.Position=0;var b=System.Windows.Media.Imaging.BitmapFrame.Create(m,System.Windows.Media.Imaging.BitmapCreateOptions.None,System.Windows.Media.Imaging.BitmapCacheOption.OnLoad);
  return At(new Border{Width=300,Height=300.0*b.PixelHeight/b.PixelWidth,CornerRadius=new CornerRadius(10),HorizontalAlignment=HorizontalAlignment.Left,Background=new ImageBrush(b){Stretch=Stretch.UniformToFill}},0,20);}}
 UIElement Err(){return error==null?null:At(Txt(error,13.5,Look.Bad),0,14);}
 UIElement Buttons(string ok,Action f){var w=new StackPanel{Orientation=Orientation.Horizontal};w.Children.Add(Btn(ok,f,"Primary"));w.Children.Add(At(Btn(T("Отмена","Cancel"),Close),8,0));return At(w,0,22);}
 async void Go(){error=null;busy=true;step=Txt("",15);step.VerticalAlignment=VerticalAlignment.Center;var l=new StackPanel{Orientation=Orientation.Horizontal};l.Children.Add(new Loader(44));l.Children.Add(At(step,18,0));Page(un?T("Удаление…","Removing…"):T("Установка…","Installing…"),At(l,0,30,0,10));
  p.Say=s=>Dispatcher.BeginInvoke(new Action(()=>step.Text=s));bool unhidden=true;
  try{if(!Path.IsPathRooted(p.Dir))throw new IOException(T("Укажите полный путь к папке.","Enter a full folder path."));p.Dir=Path.GetFullPath(p.Dir);await Task.Run(()=>{if(un){p.CloseApp();unhidden=p.Unhide();}else p.Install(desktop);});
   if(un&&!unhidden&&MessageBox.Show(this,T("Не удалось вернуть видимость геймпада: он останется скрытым от игр, пока его не убрать из списка в HidHide Configuration Client. Продолжить удаление?","The controller could not be made visible: it stays hidden from games until removed from the list in HidHide Configuration Client. Continue removal?"),"Psychotic Controls",MessageBoxButton.YesNo,MessageBoxImage.Warning)!=MessageBoxResult.Yes){busy=false;Start();return;}
   if(un)await Task.Run(()=>p.Remove(settings));}
  catch(Exception e)when(e is IOException||e is UnauthorizedAccessException||e is ArgumentException||e is NotSupportedException||e is COMException){busy=false;error=(e is UnauthorizedAccessException?T("Нет прав на запись. Выберите другую папку. ","No write access. Choose another folder. "):"")+e.Message;Start();return;}
  busy=false;Done();}
 void Done(){again=Done;if(un){Page(T("Программа удалена","The app was removed"),Cat(),At(Btn(T("Закрыть","Close"),Close,"Primary"),0,24));((FrameworkElement)((StackPanel)Content).Children[2]).HorizontalAlignment=HorizontalAlignment.Left;return;}
  var w=new StackPanel{Orientation=Orientation.Horizontal};w.Children.Add(Btn(T("Запустить","Launch"),()=>{Process.Start(new ProcessStartInfo(Path.Combine(p.Dir,Package.Exe)){WorkingDirectory=p.Dir,UseShellExecute=true});Close();},"Primary"));w.Children.Add(At(Btn(T("Закрыть","Close"),Close),8,0));
  Page(T("Установка завершена","Installation complete"),At(Txt(T("При первом запуске откроется Setup Wizard: выполните его шаги по порядку.","Setup Wizard opens on the first launch: complete its steps in order."),13.5,Look.Soft),0,18),At(w,0,22));}
}}
