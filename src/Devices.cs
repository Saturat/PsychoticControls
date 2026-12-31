using System;using System.Collections.Generic;using System.Diagnostics;using System.IO;using System.IO.MemoryMappedFiles;using System.Linq;using System.Runtime.InteropServices;using System.Text;using System.Text.RegularExpressions;using System.Threading;
namespace Psychotic{
/// Игровое устройство, которое Windows показывает программам
public class GameDevice{public string Path,Instance,Parent;public int Vid,Pid,Index=-1;public bool Virtual;
 public bool IsDs4{get{return Vid==0x54C&&(Pid==0x5C4||Pid==0x9CC);}}}
/// Список игровых устройств. Скрытое через HidHide устройство обычная программа открыть не может, поэтому его видимость для игры проверяется открытием
public static class DeviceList{
 [DllImport("hid.dll")]static extern void HidD_GetHidGuid(out Guid g);[DllImport("hid.dll")]static extern bool HidD_GetAttributes(IntPtr h,ref Attr a);
 [DllImport("hid.dll")]static extern bool HidD_GetPreparsedData(IntPtr h,out IntPtr p);[DllImport("hid.dll")]static extern bool HidD_FreePreparsedData(IntPtr p);[DllImport("hid.dll")]static extern int HidP_GetCaps(IntPtr p,ushort[] caps);
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr CreateFileW(string n,uint a,uint s,IntPtr sec,uint d,uint f,IntPtr t);[DllImport("kernel32.dll")]static extern bool CloseHandle(IntPtr h);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_List_SizeW(out int n,ref Guid g,string id,int f);[DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_Interface_ListW(ref Guid g,string id,char[] b,int n,int f);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Locate_DevNodeW(out int d,string id,int f);[DllImport("cfgmgr32.dll")]static extern int CM_Get_Parent(out int p,int d,int f);
 [DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_Device_IDW(int d,char[] b,int n,int f);[DllImport("cfgmgr32.dll",CharSet=CharSet.Unicode)]static extern int CM_Get_DevNode_Registry_PropertyW(int d,int p,IntPtr t,char[] b,ref int n,int f);
 [StructLayout(LayoutKind.Sequential)]struct Attr{public int Size;public ushort Vid,Pid,Ver;}
 static string Str(char[] b){int i=Array.IndexOf(b,'\0');return new string(b,0,i<0?b.Length:i);}
 static string Id(int d){var b=new char[400];return CM_Get_Device_IDW(d,b,b.Length,0)==0?Str(b):"";}
 static string Service(int d){var b=new char[128];int n=256;return CM_Get_DevNode_Registry_PropertyW(d,5,IntPtr.Zero,b,ref n,0)==0?Str(b):"";}
 /// \\?\HID#VID_...#2&526d6d&0&0000#{guid} -> HID\VID_...\2&526d6d&0&0000
 public static string Instance(string path){if(string.IsNullOrEmpty(path))return"";var s=path.StartsWith(@"\\?\")?path.Substring(4):path;int i=s.LastIndexOf("#{");if(i>0)s=s.Substring(0,i);return s.Replace('#','\\').ToUpperInvariant();}
 public static List<GameDevice> Visible(){var r=new List<GameDevice>();Guid g;HidD_GetHidGuid(out g);int n;if(CM_Get_Device_Interface_List_SizeW(out n,ref g,null,0)!=0||n<2)return r;var b=new char[n];if(CM_Get_Device_Interface_ListW(ref g,null,b,n,0)!=0)return r;
  foreach(var p in new string(b).Split(new[]{'\0'},StringSplitOptions.RemoveEmptyEntries)){var h=CreateFileW(p,0,3,IntPtr.Zero,3,0,IntPtr.Zero);if(h==new IntPtr(-1))continue;
   try{IntPtr pp;if(!HidD_GetPreparsedData(h,out pp))continue;var caps=new ushort[32];HidP_GetCaps(pp,caps);HidD_FreePreparsedData(pp);if(caps[1]!=1||(caps[0]!=4&&caps[0]!=5))continue;
    var a=new Attr{Size=12};HidD_GetAttributes(h,ref a);var x=new GameDevice{Path=p,Instance=Instance(p),Vid=a.Vid,Pid=a.Pid,Parent=""};int d,up;
    if(CM_Locate_DevNodeW(out d,x.Instance,0)==0)for(int k=0;k<6&&CM_Get_Parent(out up,d,0)==0;k++){if(k==0)x.Parent=Id(up);if(Service(up).Equals("ViGEmBus",StringComparison.OrdinalIgnoreCase)){x.Virtual=true;var m=Regex.Match(Id(d),@"(\d+)$");if(m.Success)x.Index=int.Parse(m.Value);break;}d=up;}
    r.Add(x);}finally{CloseHandle(h);}}
  return r;}
}
/// Прямой запрос к работающему DS4Windows (тот же обмен, что у «DS4Windows.exe -command Query.…»)
public static class Ds4Link{
 [DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern IntPtr FindWindowW(string c,string t);[StructLayout(LayoutKind.Sequential)]struct Copy{public IntPtr D;public int N;public IntPtr P;}
 [DllImport("user32.dll")]static extern IntPtr SendMessageTimeoutW(IntPtr h,int m,IntPtr w,ref Copy c,int f,int ms,out IntPtr r);
 static IntPtr Window(){try{using(var m=MemoryMappedFile.OpenExisting("DS4Windows_IPCClassName.dat"))using(var v=m.CreateViewAccessor(0,128)){var b=new byte[128];v.ReadArray(0,b,0,128);int i=Array.IndexOf(b,(byte)0);return FindWindowW(Encoding.ASCII.GetString(b,0,i<0?128:i),"DS4Windows");}}catch(IOException){return IntPtr.Zero;}catch(UnauthorizedAccessException){return IntPtr.Zero;}}
 public static bool Send(string cmd){var h=Window();if(h==IntPtr.Zero)return false;var p=Marshal.StringToHGlobalAnsi(cmd);try{var c=new Copy{N=Encoding.Default.GetByteCount(cmd),P=p};IntPtr r;return SendMessageTimeoutW(h,0x4A,IntPtr.Zero,ref c,2,1500,out r)!=IntPtr.Zero;}finally{Marshal.FreeHGlobal(p);}}
 /// null: DS4Windows не ответил
 public static string Query(int pad,string name){using(var mx=new Mutex(false,"DS4Windows_IPCResultData_SingleTaskMtx")){bool own;try{own=mx.WaitOne(500);}catch(AbandonedMutexException){own=true;}if(!own)return null;
  try{using(var m=MemoryMappedFile.CreateNew("DS4Windows_IPCResultData.dat",256))using(var ev=new EventWaitHandle(false,EventResetMode.AutoReset,"DS4Windows_IPCResultData_ReadyEvent")){if(!Send("Query."+(pad+1)+"."+name)||!ev.WaitOne(700))return null;
    using(var v=m.CreateViewAccessor(0,256)){var b=new byte[256];v.ReadArray(0,b,0,256);int i=Array.IndexOf(b,(byte)0);return Encoding.ASCII.GetString(b,0,i<0?256:i).Trim();}}}
  catch(IOException){return null;}catch(UnauthorizedAccessException){return null;}finally{mx.ReleaseMutex();}}}
}
/// Состояние системы на один момент. Собирается в отдельном потоке, окно только читает
public class Snapshot{
 public List<GameDevice> Devices=new List<GameDevice>();public GameDevice Physical;public List<GameDevice> Others=new List<GameDevice>();
 public int ForeignDs4,ForeignX360;public bool Ds4Running,HidHide,GameRunning,GameEarly;public string Profile,OutType,Emulators="";
 /// none | off | on | unknown: Steam Input по файлу настроек Steam
 public string Steam="none";public bool SteamRunning;
 /// "" = дублей нет; physical = игра видит настоящий геймпад вместе с виртуальным; twin = второй виртуальный DualShock 4; many = лишние виртуальные геймпады
 public string Double="";
}
public class Monitor{
 readonly Store store;readonly Engine eng;volatile bool stop;readonly AutoResetEvent now=new AutoResetEvent(false);public volatile Snapshot Last;public Action<Snapshot> Changed;public DateTime HiddenAt=DateTime.MinValue;
 static readonly string[] Emu={"reWASDUI","DSX","BetterJoyForCemu","BetterJoy","JoyShockMapper","InputMapper","GyroAxes","x360ce","Xpadder"};
 public Monitor(Store s,Engine e){store=s;eng=e;}
 public void Start(){new Thread(()=>{while(!stop){Take();now.WaitOne(3000);}}){IsBackground=true,Priority=ThreadPriority.BelowNormal}.Start();}
 public void End(){stop=true;now.Set();}public void Refresh(){now.Set();}
 public void Take(){var s=Read();Last=s;Changed?.Invoke(s);}
 public static bool Run(string n){var a=Process.GetProcessesByName(n);foreach(var p in a)p.Dispose();return a.Length>0;}
 Snapshot Read(){var S=store.S;var s=new Snapshot{Devices=DeviceList.Visible(),Ds4Running=Run("DS4Windows"),HidHide=HasHidHide()};string path=null;
  if(s.Ds4Running){s.Profile=Ds4Link.Query(S.Slot,"ProfileName");if(s.Profile!=null){s.OutType=Ds4Link.Query(S.Slot,"OutContType");path=DeviceList.Instance(Ds4Link.Query(S.Slot,"DevicePath"));}}
  Judge(s,path,S.Controller,eng.Pad.Index,Environment.TickCount-eng.LastPacket<3000);
  s.Emulators=string.Join(", ",Emu.Where(Run));ReadSteam(s);
  foreach(var p in Process.GetProcessesByName("aces")){s.GameRunning=true;try{var t=p.StartTime;s.GameEarly=t<eng.Pad.Since||t<HiddenAt;}catch(Exception e)when(e is System.ComponentModel.Win32Exception||e is InvalidOperationException){}p.Dispose();}
  return s;}
 /// Дубль: только тот геймпад, с которым работает DS4Windows. Отдельные джойстики, рули и педали не считаются
 public static void Judge(Snapshot s,string ds4Path,string kind,int mine,bool data){var ph=s.Devices.Where(d=>!d.Virtual).ToList();
  s.Physical=!string.IsNullOrEmpty(ds4Path)?ph.FirstOrDefault(d=>d.Instance==ds4Path):data?ph.FirstOrDefault(d=>d.Vid==0x54C||d.Vid==0x57E):null;s.Others=ph.Where(d=>d!=s.Physical).ToList();
  var v=s.Devices.Where(d=>d.Virtual&&!(d.Index==mine&&d.IsDs4==(kind=="ds4"))).ToList();s.ForeignDs4=v.Count(d=>d.IsDs4);s.ForeignX360=v.Count-s.ForeignDs4;
  s.Double=s.Physical!=null?"physical":kind=="ds4"&&s.ForeignDs4>0?"twin":v.Count>1?"many":"";}
 public static bool HasHidHide(){using(var k=Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Services\HidHide"))return k!=null&&!(k.GetValue("DeleteFlag") is int f&&f==1);}
 static void ReadSteam(Snapshot s){string p;using(var k=Microsoft.Win32.Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam"))p=k==null?null:k.GetValue("SteamPath") as string;if(string.IsNullOrEmpty(p)||!File.Exists(Path.Combine(p,"steam.exe")))return;
  s.SteamRunning=Run("steam");s.Steam="unknown";try{var f=new List<string>();var u=Path.Combine(p,"userdata");if(Directory.Exists(u))f.AddRange(Directory.GetDirectories(u).Select(d=>Path.Combine(d,@"config\localconfig.vdf")).Where(File.Exists).OrderByDescending(File.GetLastWriteTimeUtc).Take(1));f.Add(Path.Combine(p,@"config\config.vdf"));
   // настройка последнего пользователя Steam важнее общей
   foreach(var x in f){if(!File.Exists(x))continue;var t=File.GetLastWriteTimeUtc(x);string v;if(x==steamFile&&t==steamTime)v=steamWas;else v=SteamState(File.ReadAllText(x));if(v!="unknown"){steamFile=x;steamTime=t;steamWas=v;s.Steam=v;break;}}}catch(IOException){}catch(UnauthorizedAccessException){}}
 static string steamFile,steamWas;static DateTime steamTime;
 public static string SteamState(string vdf){var m=Regex.Matches(vdf,"\"SteamController_(PS|XBox|Switch\\w*|Generic\\w*)Support\"\\s+\"(\\d+)\"",RegexOptions.IgnoreCase).Cast<Match>().ToList();
  // включён хотя бы один вид геймпадов: on; отключённым считается только явно отключённый PlayStation
  return m.Any(x=>x.Groups[2].Value!="0")?"on":m.Any(x=>x.Groups[1].Value.ToUpperInvariant()=="PS")?"off":"unknown";}
}}
