using System;using System.Net;using System.Net.Sockets;using System.Runtime.InteropServices;using System.Threading;
namespace Psychotic{
/// Математика: датчики -> три значения -1..1. Система геймпада: x вправо, y вверх из лицевой стороны, z к игроку.
public class Motion{
 public readonly double[] Angle=new double[3],Rate=new double[3],Out=new double[3];
 double[] up,neutral;double twist,still;const double TwistReturn=60;readonly double[] yaw=new double[3],own=new double[3];double[] rel={1,0,0,0};readonly double[] bias=new double[3],avg=new double[3];
 public bool Calibrating{get{return still>0;}}
 /// Рекалибровка по кнопке: 0 не идёт, 1 идёт, 2 готово, 3 геймпад двигался или пропала связь
 public const double CalTime=2,CalLimit=10;public volatile int Cal;volatile bool calAsk;public double CalLeft{get{return Math.Max(0,CalTime-calFor);}}
 double calFor,calAll;int calN;readonly double[] calSum=new double[3];
 public void Recalibrate(){Cal=1;calAsk=true;}
 /// Покой меряется заново: среднее показание за две секунды без движения. Дрогнул геймпад, отсчёт начинается сначала
 void Measure(double[] gyro,double dt,Settings S){
  if(calAsk){calAsk=false;calAll=0;calN=0;}calAll+=dt;double jitter=Math.Max(1.5,S.StillThreshold*2.5);bool moved=false;
  for(int i=0;i<3;i++)moved|=Math.Abs(gyro[i])>CalMax||calN>0&&Math.Abs(gyro[i]-calSum[i]/calN)>jitter;
  if(moved||calN==0){calN=0;calFor=0;for(int i=0;i<3;i++)calSum[i]=0;}
  if(!moved){calN++;calFor+=dt;for(int i=0;i<3;i++)calSum[i]+=gyro[i];}
  if(calFor>=CalTime){for(int i=0;i<3;i++)bias[i]=avg[i]=calSum[i]/calN;up=neutral=null;still=0;Cal=2;}else if(calAll>CalLimit)Cal=3;}
 const double CalMax=10;// °/с: больше бывает только при движении
 public void Lost(){if(Cal==1)Cal=3;up=null;for(int i=0;i<3;i++)Out[i]=Rate[i]=0;}
 /// Чувствительность, мёртвая зона, кривая и предел в одном месте; этим же рисуется график
 public static double Shape(AxisCfg c,double x){bool s=c.Mode=="speed";double dz=s?c.SpeedDeadzone:c.Deadzone,full=Full(c),m=Math.Abs(x);if(c.Mode=="off"||m<=dz)return 0;
  return Math.Sign(x)*(c.Invert?-1:1)*c.Limit*Math.Pow(Math.Min(1,(m-dz)/(full-dz)),c.Curve);}
 public static double Full(AxisCfg c){bool s=c.Mode=="speed";return Math.Max((s?c.SpeedDeadzone:c.Deadzone)+.5,(s?c.FullSpeed:c.Range)/c.Sensitivity);}
 static double Low(double from,double to,double ms,double dt){return ms<=0?to:from+(to-from)*(1-Math.Exp(-dt*1000/ms));}
 /// Поворот вектора вокруг единичной оси
 static double[] Turn(double[] v,double[] k,double a){double c=Math.Cos(a),s=Math.Sin(a),d=(k[0]*v[0]+k[1]*v[1]+k[2]*v[2])*(1-c);return new[]{v[0]*c+(k[1]*v[2]-k[2]*v[1])*s+k[0]*d,v[1]*c+(k[2]*v[0]-k[0]*v[2])*s+k[1]*d,v[2]*c+(k[0]*v[1]-k[1]*v[0])*s+k[2]*d};}
 static double Dot(double[] a,double[] b){return a[0]*b[0]+a[1]*b[1]+a[2]*b[2];}
 static double[] Cross(double[] a,double[] b){return new[]{a[1]*b[2]-a[2]*b[1],a[2]*b[0]-a[0]*b[2],a[0]*b[1]-a[1]*b[0]};}
 /// Поворот вокруг трёх осей самого геймпада: x вправо, y из лицевой стороны, z к игроку. Положение в момент сброса любое, сила тяжести осей не выбирает.
 /// rel: поворот от центра (кватернион), own: сколько градусов набрано вокруг каждой оси. Сумма вокруг осей после круга движений не равна нулю,
 /// поэтому у центра own сводится к настоящему повороту rel, а вдали от него держится
 void Local(double[] gyro,double dt,Profile P){const double D=180/Math.PI;double a=rel[0];var e=new[]{rel[1],rel[2],rel[3]};
  // уход датчика: наклон сверяется с силой тяжести, поворот вокруг вертикали сверить не с чем. Он медленно возвращается к центру, но только рядом с ним: вдали это отнимало бы удерживаемый крен
  var t=Cross(e,neutral);var tt=Cross(e,t);var b=new[]{neutral[0]-2*a*t[0]+2*tt[0],neutral[1]-2*a*t[1]+2*tt[1],neutral[2]-2*a*t[2]+2*tt[2]};
  double back=60;for(int i=0;i<3;i++)if(P[i].Move==2&&P[i].Frame=="pad"&&P[i].Mode=="position")back=P[i].ReturnSeconds;
  double head=2*Math.Atan2(Dot(e,neutral),a)*D,pull=back>0?head/back*(1-Math.Max(0,Math.Min(1,(2*Math.Acos(Math.Min(1,a))*D-10)/5))):0;var fix=Cross(up,b);var w=new double[3];
  for(int i=0;i<3;i++){w[i]=gyro[i]+fix[i]*5*D-pull*up[i];own[i]+=w[i]*dt;}
  double n=Math.Sqrt(Dot(w,w)),h=n*dt/D/2,k=n<1e-9?0:Math.Sin(h)/n,c=Math.Cos(h);var v=new[]{w[0]*k,w[1]*k,w[2]*k};var x=Cross(e,v);
  rel=new[]{a*c-Dot(e,v),a*v[0]+e[0]*c+x[0],a*v[1]+e[1]*c+x[1],a*v[2]+e[2]*c+x[2]};
  double l=Math.Sqrt(rel[0]*rel[0]+rel[1]*rel[1]+rel[2]*rel[2]+rel[3]*rel[3])*(rel[0]<0?-1:1);for(int i=0;i<4;i++)rel[i]/=l;
  double m=Math.Sqrt(rel[1]*rel[1]+rel[2]*rel[2]+rel[3]*rel[3]),full=2*Math.Atan2(m,rel[0])*D,s=m<1e-9?2*D:full/m,near=1-Math.Max(0,Math.Min(1,(full-4)/6));
  double f=Math.Min(1,dt*(near/.15+(full<90?1/300.0:0)));for(int i=0;i<3;i++)own[i]+=(rel[i+1]*s-own[i])*f;}
 static double Asin(double v){return Math.Asin(Math.Max(-1,Math.Min(1,v)))*180/Math.PI;}
 public void Step(double[] a,double[] gyro,double dt,Settings S,Profile P,bool center,bool paused){
  double g=Math.Sqrt(a[0]*a[0]+a[1]*a[1]+a[2]*a[2]);if(g<.05)return;
  if(Cal==1){Measure(gyro,dt,S);for(int i=0;i<3;i++)Out[i]=Rate[i]=0;if(Cal!=2)return;}
  // уход нуля гироскопа уточняется, пока геймпад лежит неподвижно
  var w=new double[3];double f=Math.Min(1,dt/.5),dev=0;bool small=true;
  for(int i=0;i<3;i++){dev=Math.Max(dev,Math.Abs(gyro[i]-avg[i]));avg[i]+=(gyro[i]-avg[i])*f;small&=Math.Abs(avg[i])<3;}
  still=S.AutoCalibrate&&small&&dev<S.StillThreshold?still+dt:0;
  for(int i=0;i<3;i++){if(still>S.StillSeconds)bias[i]+=(avg[i]-bias[i])*Math.Min(1,dt);w[i]=gyro[i]-bias[i];}
  // направление «вверх» в осях геймпада: гироскоп быстро, сила тяжести медленно поправляет
  if(up==null)up=new[]{a[0]/g,a[1]/g,a[2]/g};var u=up;double r=Math.PI/180,len=0;
  double[] d={(u[1]*w[2]-u[2]*w[1])*r,(u[2]*w[0]-u[0]*w[2])*r,(u[0]*w[1]-u[1]*w[0])*r};
  double b=Math.Abs(g-1)<S.TiltTolerance?Math.Min(1,dt/S.TiltTrustSeconds):0;
  for(int i=0;i<3;i++){u[i]+=d[i]*dt;u[i]+=(a[i]/g-u[i])*b;len+=u[i]*u[i];}len=Math.Sqrt(len);for(int i=0;i<3;i++)u[i]/=len;
  if(center||neutral==null){neutral=(double[])u.Clone();twist=0;Array.Clear(yaw,0,3);Array.Clear(own,0,3);rel=new double[]{1,0,0,0};}
  // ось геймпада q: та, что в центре смотрела вверх, как стержень ручки. Поворот вокруг неё spin; наклон без этого поворота v и его скорость s.
  // v хранит направления, заданные в центре. У самого центра поворот сбрасывается: направления следуют за геймпадом
  var q=neutral;double spin=Dot(q,w),cos=Dot(q,u),lean=Math.Acos(Math.Max(-1,Math.Min(1,cos)))/r,free=1-Math.Max(0,Math.Min(1,(lean-4)/6));
  twist+=spin*dt;twist-=twist*Math.Min(1,dt*(free/.15+1/TwistReturn));
  var v=Turn(u,q,twist*r);var s=Turn(new[]{w[0]-spin*q[0],w[1]-spin*q[1],w[2]-spin*q[2]},q,twist*r);
  // горизонтальное направление к игроку в момент сброса
  double nh=Math.Max(.05,Math.Sqrt(q[1]*q[1]+q[2]*q[2]));var back=new[]{0,-q[2]/nh,q[1]/nh};
  Local(w,dt,P);
  // крен, тангаж, рыскание: относительно мира наклон берётся от силы тяжести, относительно геймпада всё идёт по осям гироскопа
  double vh=Math.Max(.1,Math.Sqrt(v[1]*v[1]+v[2]*v[2])),p=Dot(v,back),turn=-Dot(u,w);
  double[] worldAngle={Asin(q[0])-Asin(v[0]),-Asin(p)},padAngle={-own[2],own[0],-own[1]},padRate={-w[2],w[0],-w[1]};
  double[] worldRate={(v[2]*s[1]-v[1]*s[2])/vh,-Dot(new[]{v[1]*s[2]-v[2]*s[1],v[2]*s[0]-v[0]*s[2],v[0]*s[1]-v[1]*s[0]},back)/Math.Max(.1,Math.Sqrt(Math.Max(0,1-p*p))),turn};
  // закрутка ручки = сумма поворотов вокруг своей оси и вокруг вертикали / (1 + cos наклона): полный отклик на оба движения, а в центре угол возвращается к нулю без накопления
  double handle=(turn-spin)/Math.Max(.3,1+cos);
  for(int i=0;i<3;i++){var c=P[i];int k=c.Move;bool pad=c.Frame=="pad";Rate[i]=pad?padRate[k]:k==2&&c.Frame=="handle"?handle:worldRate[k];
   // угол поворота копится по гироскопу у каждой оси отдельно: возврат и предел у них свои
   if(k==2&&!pad){double ret=c.ReturnSeconds,m=c.Mode=="position"?Full(c):180;yaw[i]+=Rate[i]*dt;if(ret>0)yaw[i]-=yaw[i]*Math.Min(1,dt/ret);yaw[i]=Math.Max(-m,Math.Min(m,yaw[i]));Angle[i]=yaw[i];}
   else{yaw[i]=0;Angle[i]=(pad?padAngle:worldAngle)[k];}}
  for(int i=0;i<3;i++){var c=P[i];if(center||paused||c.Mode=="off"){Out[i]=0;continue;}bool sp=c.Mode=="speed";double t=Shape(c,sp?Rate[i]:Angle[i]);
   // в режиме скорости разгон задаёт «плавность», а спад «возврат»
   bool fall=sp&&(Math.Abs(t)<Math.Abs(Out[i])&&t*Out[i]>=0);
   Out[i]=Low(Out[i],t,fall?Math.Max(c.ReleaseMs,c.SmoothMs):c.SmoothMs,dt);if(t==0&&Math.Abs(Out[i])<.002)Out[i]=0;}
 }}
/// Виртуальный геймпад через драйвер ViGEmBus
public class VirtualPad{
 const string D="vigemclient.dll";const uint OK=0x20000000;
 [StructLayout(LayoutKind.Sequential)]struct DS4{public byte LX,LY,RX,RY;public ushort B;public byte S,TL,TR;}
 [StructLayout(LayoutKind.Sequential)]struct X360{public ushort B;public byte TL,TR;public short LX,LY,RX,RY;}
 [DllImport(D)]static extern IntPtr vigem_alloc();[DllImport(D)]static extern uint vigem_connect(IntPtr c);[DllImport(D)]static extern void vigem_disconnect(IntPtr c);[DllImport(D)]static extern void vigem_free(IntPtr c);
 [DllImport(D)]static extern IntPtr vigem_target_ds4_alloc();[DllImport(D)]static extern IntPtr vigem_target_x360_alloc();[DllImport(D)]static extern uint vigem_target_add(IntPtr c,IntPtr t);
 [DllImport(D)]static extern uint vigem_target_remove(IntPtr c,IntPtr t);[DllImport(D)]static extern void vigem_target_free(IntPtr t);
 [DllImport(D)]static extern uint vigem_target_get_index(IntPtr t);[DllImport(D)]static extern uint vigem_target_ds4_update(IntPtr c,IntPtr t,DS4 r);[DllImport(D)]static extern uint vigem_target_x360_update(IntPtr c,IntPtr t,X360 r);
 IntPtr c,t;bool x;public string Kind="";public uint Error=OK;public volatile int Index=-1;public DateTime Since=DateTime.MinValue;public bool Dry;public bool Ready{get{return t!=IntPtr.Zero;}}
 /// "" = готов, bus = нет драйвера, dll = нет библиотеки, иначе код ошибки
 public string State{get{return Ready||Dry?"":Error==OK?"wait":Error==1?"dll":Error==0xE0000001?"bus":"0x"+Error.ToString("X");}}
 public bool Open(string kind){Close();Kind=kind;x=kind=="x360";
  try{c=vigem_alloc();Error=vigem_connect(c);if(Error!=OK){Close();return false;}var n=x?vigem_target_x360_alloc():vigem_target_ds4_alloc();Error=vigem_target_add(c,n);
   if(Error!=OK){vigem_target_free(n);Close();return false;}Index=(int)vigem_target_get_index(n);Since=DateTime.Now;t=n;return true;}
  catch(DllNotFoundException){Error=1;return false;}catch(BadImageFormatException){Error=1;return false;}}
 public void Close(){Index=-1;if(t!=IntPtr.Zero){vigem_target_remove(c,t);vigem_target_free(t);t=IntPtr.Zero;}if(c!=IntPtr.Zero){if(Error!=1)vigem_disconnect(c);vigem_free(c);c=IntPtr.Zero;}}
 static byte U(double v){return(byte)Math.Max(0,Math.Min(255,Math.Round(128+v*(v<0?128:127))));}
 static short I(double v){return(short)Math.Max(-32768,Math.Min(32767,Math.Round(v*32767)));}
 static readonly string[] Ch={"LX","LY","RX","RY","L2","R2"};
 /// Складывает оси в каналы LX LY RX RY L2 R2; незанятый курок остаётся отпущенным
 public static double[] Mix(double[] o,Profile p){var m=new double[]{0,0,0,0,double.NaN,double.NaN};
  for(int i=0;i<3;i++)if(p[i].Mode!="off")foreach(var n in p[i].Output.Split('+')){int k=Array.IndexOf(Ch,n);if(k>=0)m[k]=(double.IsNaN(m[k])?0:m[k])+o[i];}return m;}
 /// Окна самой Windows (Параметры, Пуск, Магазин) управляются геймпадом: ось на курке в покое нажата наполовину, и список листался бы без конца.
 /// Пока такое окно впереди, джойстик полностью отпущен
 public volatile bool Released;[DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();[DllImport("user32.dll",CharSet=CharSet.Unicode)]static extern int GetClassNameW(IntPtr h,System.Text.StringBuilder s,int n);
 public static bool WindowsUi(string cls){return cls=="ApplicationFrameWindow"||cls=="Windows.UI.Core.CoreWindow";}
 public static bool WindowsUiInFront(){var s=new System.Text.StringBuilder(64);return GetClassNameW(GetForegroundWindow(),s,64)>0&&WindowsUi(s.ToString());}
 public void Send(double[] o,Profile p){if(!Ready)return;var m=Released?new double[]{0,0,0,0,double.NaN,double.NaN}:Mix(o,p);byte l=double.IsNaN(m[4])?(byte)0:U(m[4]),r=double.IsNaN(m[5])?(byte)0:U(m[5]);
  // у Xbox ось Y направлена вверх, у DualShock вниз
  if(x)vigem_target_x360_update(c,t,new X360{LX=I(m[0]),LY=I(-m[1]),RX=I(m[2]),RY=I(-m[3]),TL=l,TR=r});
  else vigem_target_ds4_update(c,t,new DS4{LX=U(m[0]),LY=U(m[1]),RX=U(m[2]),RY=U(m[3]),B=8,TL=l,TR=r});}
}
/// Поток: пакеты DSU (cemuhook) от DS4Windows -> Motion -> VirtualPad
public class Engine{
 readonly Store store;readonly bool dry;public readonly Motion M=new Motion();public readonly VirtualPad Pad=new VirtualPad();
 volatile bool stop;public volatile bool Paused;public volatile uint Buttons;public int Hz,Battery=-1,Link,LastPacket=Environment.TickCount-99999,LastServer=Environment.TickCount-99999,Resets;public volatile bool ResetHeld;
 volatile bool center=true;volatile int wiggle=-1;int wiggleFrom;public const int WiggleDelay=3000,WiggleTime=5000;
 readonly Bind reset=new Bind(),pause=new Bind();ulong ts;bool toggled,pauseDown,wasPaused;Thread th;readonly double[] zero=new double[3];
 public Action<double[],uint> Tap;public volatile double[] Last; // то, что сейчас уходит в игру: это и рисует окно
 public Engine(Store s,bool dryRun){store=s;dry=Pad.Dry=dryRun;Last=M.Out;}
 public void Start(){th=new Thread(Run){IsBackground=true,Priority=ThreadPriority.AboveNormal};th.Start();}
 public void End(){stop=true;th?.Join(1500);Pad.Close();}
 public void Center(){center=true;Resets++;}
 /// Показать игре одну ось: пауза на переключение в игру, затем плавное движение только этой осью
 public void Wiggle(int axis){wiggleFrom=Environment.TickCount;wiggle=axis;}
 public int WiggleAxis{get{return wiggle;}}public int WiggleMs{get{return Environment.TickCount-wiggleFrom;}}
 static readonly uint[] crc=Table();static uint[] Table(){var t=new uint[256];for(uint i=0;i<256;i++){uint r=i;for(int k=0;k<8;k++)r=(r&1)!=0?r>>1^0xEDB88320:r>>1;t[i]=r;}return t;}
 static byte[] Msg(uint type,byte[] body){var b=new byte[20+body.Length];b[0]=(byte)'D';b[1]=(byte)'S';b[2]=(byte)'U';b[3]=(byte)'C';BitConverter.GetBytes((ushort)1001).CopyTo(b,4);BitConverter.GetBytes((ushort)(4+body.Length)).CopyTo(b,6);
  BitConverter.GetBytes(0x50535943u).CopyTo(b,12);BitConverter.GetBytes(type).CopyTo(b,16);body.CopyTo(b,20);uint r=~0u;foreach(var x in b)r=r>>8^crc[(r^x)&255];BitConverter.GetBytes(~r).CopyTo(b,8);return b;}
 void Run(){UdpClient s=null;string host="";int next=Environment.TickCount,padTry=next-9999,cnt=0,hz=next,front=next-100;
  while(!stop){var S=store.S;var P=S.Current;int now=Environment.TickCount;
   if(!dry&&now-front>=100){front=now;bool r=VirtualPad.WindowsUiInFront();if(r!=Pad.Released){Pad.Released=r;Pad.Send(Last,P);}}
   try{
    if(!dry&&((Pad.Kind!=S.Controller)||(!Pad.Ready&&now-padTry>3000))){padTry=now;if(Pad.Open(S.Controller)){Thread.Sleep(250);Pad.Send(zero,P);}}
    if(now-hz>=1000){Hz=cnt*1000/(now-hz);cnt=0;hz=now;}
    if(s==null||host!=S.Host){s?.Close();s=null;host=S.Host;IPAddress ip;bool lo=IPAddress.TryParse(host,out ip)&&IPAddress.IsLoopback(ip);
     s=new UdpClient(new IPEndPoint(lo?IPAddress.Loopback:IPAddress.Any,0));s.Client.IOControl(-1744830452,new byte[4],null);next=now;}
    if(now-next>=0){next=now+1000;Ask(s,S);}
    if(wiggle>=0){Shake(P);}
    s.Client.ReceiveTimeout=wiggle>=0?10:50;
    var ep=new IPEndPoint(IPAddress.Any,0);var p=s.Receive(ref ep);
    if(p.Length>=20&&p[0]=='D'&&p[1]=='S'&&p[2]=='U'&&p[3]=='S'){LastServer=Environment.TickCount;
     if(p.Length>=100&&BitConverter.ToUInt32(p,16)==0x100002&&p[20]==S.Slot&&p[21]==2){cnt++;Step(p,S,P);LastPacket=Environment.TickCount;}}
   }catch(SocketException){}catch(ObjectDisposedException){s=null;}
   if(Environment.TickCount-LastPacket>S.LostMs&&Hz>=0&&ts!=0){ts=0;Buttons=0;M.Lost();if(wiggle<0)Emit(zero,P);}
  }s?.Close();}
 void Ask(UdpClient s,Settings S){IPAddress ip;IPEndPoint to;if(!IPAddress.TryParse(S.Host,out ip)){try{ip=Array.Find(Dns.GetHostAddresses(S.Host),x=>x.AddressFamily==AddressFamily.InterNetwork);}catch(SocketException){}if(ip==null)return;}
  to=new IPEndPoint(ip,S.Port);var v=Msg(0x100000,new byte[0]);s.Send(v,v.Length,to);var d=Msg(0x100002,new byte[]{1,(byte)S.Slot,0,0,0,0,0,0});s.Send(d,d.Length,to);}
 void Emit(double[] o,Profile P){Last=o;if(dry)Tap?.Invoke(o,Buttons);else Pad.Send(o,P);}
 void Shake(Profile P){int t=WiggleMs;if(t>WiggleDelay+WiggleTime){wiggle=-1;Emit(zero,P);return;}var o=new double[3];if(t>WiggleDelay)o[wiggle]=Math.Sin((t-WiggleDelay)/1000.0*Math.PI*.8);Emit(o,P);}
 static double F(byte[] p,int o){return BitConverter.ToSingle(p,o);}
 public static uint Mask(byte[] p){bool one=p[56]!=0,two=p[62]!=0,click=p[39]!=0;return(uint)(p[36]|p[37]<<8|(p[38]!=0?1<<16:0)|(click&&!two?1<<17:0)|(click&&two?1<<18:0)|(one||two?1<<19:0));}
 void Step(byte[] p,Settings S,Profile P){
  ulong n=BitConverter.ToUInt64(p,68);double dt=ts==0||n<=ts?0:Math.Min(.1,(n-ts)/1e6);ts=n;Battery=p[30];Link=p[23];uint b=Buttons=Mask(p);
  bool rs=reset.Set(P.ResetBind).Down(b);if(rs&&!ResetHeld)Resets++;ResetHeld=rs;
  pause.Set(P.PauseBind);bool pd=!pause.Empty&&pause.Down(b);if(pd&&!pauseDown)toggled=!toggled;pauseDown=pd;
  bool ps=!pause.Empty&&(P.PauseMode=="toggle"?toggled:P.PauseMode=="active"?!pd:pd);if(pause.Empty)toggled=false;
  bool c=rs||center||(P.CenterAfterPause&&wasPaused);center=false;wasPaused=ps;Paused=ps;
  M.Step(new[]{-F(p,76),-F(p,80),-F(p,84)},new[]{F(p,88),-F(p,92),-F(p,96)},dt,S,P,c,ps);
  if(wiggle<0)Emit(M.Out,P);}
}}
