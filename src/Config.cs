using System;using System.Collections.Generic;using System.IO;using System.Linq;using System.Runtime.Serialization;using System.Runtime.Serialization.Json;using System.Text;
namespace Psychotic{
/// Настройки одной оси. Mode: position (наклон = положение ручки), speed (отклонение только пока геймпад движется), off.
[DataContract]public class AxisCfg{
 [DataMember]public string Source,Frame;                             // какое движение считывается: roll, pitch, yaw; относительно чего: pad = оси самого геймпада, handle = ручка джойстика (только поворот), world = мир
 [DataMember]public string Mode;[DataMember]public double Sensitivity;[DataMember]public bool Invert;[DataMember]public string Output;
 [DataMember]public double Range,Deadzone,ReturnSeconds;             // position: градусы, градусы, секунды (0 = не возвращать)
 [DataMember]public double FullSpeed,SpeedDeadzone,ReleaseMs;         // speed: °/с, °/с, мс
 [DataMember]public double Curve,SmoothMs,Limit;                      // общие: степень, мс, доля 0..1
 public AxisCfg(){D();}
 [OnDeserializing]void D(StreamingContext c){D();}
 void D(){Mode="position";Sensitivity=1;Range=35;Deadzone=1.5;FullSpeed=120;SpeedDeadzone=3;ReleaseMs=180;Curve=1;SmoothMs=0;Limit=1;Output="LX";}
 static double C(double v,double a,double b){return double.IsNaN(v)?a:Math.Max(a,Math.Min(b,v));}
 public static readonly string[] Moves={"roll","pitch","yaw"};public int Move{get{return Source=="pitch"?1:Source=="yaw"?2:0;}}
 public void Fix(int own){if(Mode!="speed"&&Mode!="off")Mode="position";
  // новый профиль считает оси от геймпада; в старых файлах выбора нет, они работают как раньше: наклон относительно мира, рыскание как у ручки, скорость тангажа по оси геймпада
  if(!Moves.Contains(Source))Source=Moves[own];if(Frame!="pad"&&Frame!="world"&&(Frame!="handle"||Source!="yaw"))Frame=Source=="yaw"?"handle":Frame==null&&Source=="pitch"&&Mode=="speed"?"pad":"world";
  if(!Outputs.All.Contains(Output))Output="LX";
  Sensitivity=C(Sensitivity,.1,5);Range=C(Range,5,90);Deadzone=C(Deadzone,0,20);ReturnSeconds=C(ReturnSeconds,0,120);FullSpeed=C(FullSpeed,20,720);
  SpeedDeadzone=C(SpeedDeadzone,0,30);ReleaseMs=C(ReleaseMs,0,1000);Curve=C(Curve,.4,3);SmoothMs=C(SmoothMs,0,300);Limit=C(Limit,.1,1);}
}
public static class Outputs{public static readonly string[] All={"LX+RY","LY+RX","L2+R2","LX","LY","RX","RY","L2","R2"};}
[DataContract]public class Profile{
 [DataMember]public string Name;[DataMember]public AxisCfg Roll,Pitch,Yaw;
 [DataMember]public string ResetBind,PauseBind,PauseMode;
 [DataMember]public bool CenterAfterPause;
 public Profile(){D();}
 [OnDeserializing]void D(StreamingContext c){D();}
 void D(){Name="Profile";ResetBind="pad:TouchClick";PauseBind="";PauseMode="hold";CenterAfterPause=true;
  Roll=new AxisCfg{Frame="pad",Range=35,Deadzone=1.5,Output="LX+RY"};Pitch=new AxisCfg{Frame="pad",Range=25,Deadzone=1.5,FullSpeed=90,Output="LY+RX"};Yaw=new AxisCfg{Frame="pad",Range=30,Deadzone=4,ReturnSeconds=60,Output="L2+R2"};for(int i=0;i<3;i++)this[i].Fix(i);}
 public AxisCfg this[int i]{get{return i==0?Roll:i==1?Pitch:Yaw;}}
 public void Fix(){if(string.IsNullOrWhiteSpace(Name))Name="Profile";var d=new Profile();Roll=Roll??d.Roll;Pitch=Pitch??d.Pitch;Yaw=Yaw??d.Yaw;for(int i=0;i<3;i++)this[i].Fix(i);
  ResetBind=ResetBind??"";PauseBind=PauseBind??"";if(PauseMode!="toggle"&&PauseMode!="active")PauseMode="hold";}
 public Profile Copy(string name){var p=Json.Parse<Profile>(Json.Text(this));p.Name=name;p.Fix();return p;}
}
[DataContract]public class Settings{
 [DataMember]public int Version;[DataMember]public string Language,Host,Controller,Active,GamePath,Ds4Path;[DataMember]public int Port,Slot;[DataMember]public bool SteamOk,AutoHide,AutoDs4;[DataMember]public List<string> Hidden; // геймпады, скрытые программой: по этому списку видимость возвращается
 [DataMember]public double TiltTrustSeconds,TiltTolerance,StillSeconds,StillThreshold;[DataMember]public int LostMs;
 [DataMember]public bool AutoCalibrate,StartHidden,CloseToTray;[DataMember]public List<Profile> Profiles;
 public Settings(){D();}
 [OnDeserializing]void D(StreamingContext c){D();}
 void D(){Version=1;Hidden=new List<string>();AutoDs4=StartHidden=CloseToTray=true;Language="";Host="127.0.0.1";Port=26760;Slot=0;Controller="ds4";Active="";GamePath="";Ds4Path="";TiltTrustSeconds=.7;TiltTolerance=.15;AutoCalibrate=true;StillSeconds=1.5;StillThreshold=.6;LostMs=500;}
 Profile cur; // поток датчиков берёт только эту ссылку и не ходит по списку, который меняет окно
 public Profile Current{get{return cur??(cur=Profiles.FirstOrDefault(p=>p.Name==Active)??Profiles[0]);}}
 public void Use(Profile p){Active=p.Name;cur=p;}
 static double C(double v,double a,double b){return double.IsNaN(v)?a:Math.Max(a,Math.Min(b,v));}
 public void Fix(){if(Language!="ru"&&Language!="en")Language=new[]{System.Globalization.CultureInfo.CurrentUICulture,System.Globalization.CultureInfo.CurrentCulture}.Any(c=>"ru uk be kk".Split(' ').Contains(c.TwoLetterISOLanguageName))?"ru":"en";
  if(string.IsNullOrWhiteSpace(Host))Host="127.0.0.1";if(Port<1||Port>65535)Port=26760;if(Slot<0||Slot>3)Slot=0;GamePath=GamePath??"";Hidden=(Hidden??new List<string>()).Where(x=>!string.IsNullOrEmpty(x)).Distinct().ToList();Ds4Path=Ds4Path??"";if(Controller!="x360")Controller="ds4";
  TiltTrustSeconds=C(TiltTrustSeconds,.1,5);TiltTolerance=C(TiltTolerance,.02,.5);StillSeconds=C(StillSeconds,.5,10);StillThreshold=C(StillThreshold,.2,3);LostMs=(int)C(LostMs,100,5000);
  Profiles=(Profiles??new List<Profile>()).Where(p=>p!=null).ToList();
  if(Profiles.Count==0)Profiles.AddRange(Presets.Make(Language=="ru"));
  foreach(var p in Profiles)p.Fix();foreach(var p in Profiles.ToArray()){if(Profiles.Count(x=>x.Name==p.Name)>1)p.Name=Free(p.Name);}Active=Current.Name;}
 public string Free(string n){if(Profiles.All(p=>p.Name!=n))return n;for(int i=2;;i++){var s=n+" "+i;if(Profiles.All(p=>p.Name!=s))return s;}}
}
public static class Presets{
 public static IEnumerable<Profile> Make(bool ru){
  yield return new Profile{Name=ru?"Самолёт: наклон":"Aircraft: tilt"};
  var s=new Profile{Name=ru?"Самолёт: скорость":"Aircraft: speed"};for(int i=0;i<3;i++){s[i].Mode="speed";s[i].SmoothMs=25;}yield return s;
 }}
public static class Json{
 public static string Text<T>(T o){using(var m=new MemoryStream()){using(var w=JsonReaderWriterFactory.CreateJsonWriter(m,new UTF8Encoding(false),false,true,"  "))new DataContractJsonSerializer(typeof(T)).WriteObject(w,o);return Encoding.UTF8.GetString(m.ToArray());}}
 public static T Parse<T>(string s){using(var m=new MemoryStream(Encoding.UTF8.GetBytes(s)))return(T)new DataContractJsonSerializer(typeof(T)).ReadObject(m);}}
/// settings.json лежит рядом с программой (портативно); если туда нельзя писать, то в %APPDATA%\PsychoticControls
public class Store{
 public readonly bool Fresh; // настроек ещё не было: первый запуск
 public readonly string Path;public Settings S;public string Note="";
 public Store(string path){Path=path??Pick();Fresh=!File.Exists(Path);
  try{if(File.Exists(Path))S=Json.Parse<Settings>(File.ReadAllText(Path));}
  catch(Exception e)when(e is SerializationException||e is FormatException||e is System.Xml.XmlException){try{File.Copy(Path,Path+".broken",true);Note=Path+".broken";}catch(IOException){}}
  S=S??new Settings();S.Fix();}
 /// Имя сигнала «закрыться»: своё у каждой папки, чтобы установщик не закрыл чужую копию
 public static string QuitName(string exe){uint h=2166136261;foreach(char c in exe.ToLowerInvariant())h=(h^c)*16777619;return"PsychoticControls_Quit_"+h.ToString("x8");}
 static string Pick(){var d=AppDomain.CurrentDomain.BaseDirectory;var f=System.IO.Path.Combine(d,"settings.json");
  try{var t=System.IO.Path.Combine(d,".write-test");File.WriteAllText(t,"");File.Delete(t);return f;}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){}
  d=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),"PsychoticControls");Directory.CreateDirectory(d);return System.IO.Path.Combine(d,"settings.json");}
 public bool Save(){try{var t=Path+".tmp";File.WriteAllText(t,Json.Text(S),new UTF8Encoding(false));if(File.Exists(Path))File.Replace(t,Path,null);else File.Move(t,Path);return true;}catch(Exception e)when(e is IOException||e is UnauthorizedAccessException){return false;}}
}
/// Кнопка: "pad:L1+Cross" (все сразу), "key:120" (клавиша Windows) или пусто
public class Bind{
 public static readonly string[] Names={"Share","L3","R3","Options","DpadUp","DpadRight","DpadDown","DpadLeft","L2","R2","L1","R1","Triangle","Circle","Cross","Square","PS","TouchClick","TouchClick2","Touch"};
 static readonly string[] Nice={"Create","L3","R3","Options","↑","→","↓","←","L2","R2","L1","R1","△","○","✕","□","PS"};
 public const uint TouchBit=1u<<19;
 public uint Mask;public int Key;string src;
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern short GetAsyncKeyState(int k);
 public Bind Set(string s){if(ReferenceEquals(s,src))return this;src=s;Mask=0;Key=0;if(string.IsNullOrEmpty(s))return this;
  if(s.StartsWith("key:"))int.TryParse(s.Substring(4),out Key);else if(s.StartsWith("pad:"))foreach(var n in s.Substring(4).Split('+')){int i=Array.IndexOf(Names,n);if(i>=0)Mask|=1u<<i;}return this;}
 public bool Empty{get{return Mask==0&&Key==0;}}
 public bool Down(uint pad){return Mask!=0?(pad&Mask)==Mask:Key!=0&&(GetAsyncKeyState(Key)&0x8000)!=0;}
 public static string FromMask(uint m){return"pad:"+string.Join("+",Names.Where((n,i)=>(m>>i&1)!=0));}
 public static string Label(string s,bool ru){if(string.IsNullOrEmpty(s))return ru?"не назначено":"not set";
  var b=new Bind().Set(s);if(b.Key!=0)return System.Windows.Input.KeyInterop.KeyFromVirtualKey(b.Key).ToString();
  var l=new List<string>();for(int i=0;i<Names.Length;i++)if((b.Mask>>i&1)!=0)l.Add(i<Nice.Length?Nice[i]:i==17?(ru?"нажатие тачпада":"touchpad press"):i==18?(ru?"нажатие двумя пальцами":"two-finger press"):(ru?"касание тачпада":"touchpad touch"));
  return l.Count==0?(ru?"не назначено":"not set"):string.Join(" + ",l);}}
}
