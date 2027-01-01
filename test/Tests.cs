using System;using System.IO;using System.Net;using System.Net.Sockets;using System.Threading;using Psychotic;
static class Tests{
 static int bad,n;static void Ok(string s,bool v,string info=""){n++;if(!v)bad++;Console.WriteLine((v?"ok   ":"FAIL ")+s+(info==""?"":"  ["+info+"]"));}
 static bool Near(double a,double b,double e=.03){return Math.Abs(a-b)<=e;}
 static string V(double[] o){return string.Format(System.Globalization.CultureInfo.InvariantCulture,"{0:0.00} {1:0.00} {2:0.00}",o[0],o[1],o[2]);}
 static void Classic(Sim s){s.P.Yaw.Frame="world";}
 // геймпад: матрица «геймпад -> мир»
 class Sim{public double[,] R=Rot(0,40);public Motion M=new Motion();public Settings S=new Settings();public Profile P=new Profile();public double[] Bias={0,0,0};public Action<double[],double[]> Send;const double D=.004;
  public static double[,] Rot(int ax,double deg){double a=deg*Math.PI/180,c=Math.Cos(a),s=Math.Sin(a);return ax==0?new[,]{{1,0,0},{0,c,-s},{0,s,c}}:ax==1?new[,]{{c,0,s},{0,1,0},{-s,0,c}}:new[,]{{c,-s,0},{s,c,0},{0,0,1.0}};}
  static double[,] Mul(double[,] A,double[,] B){var r=new double[3,3];for(int i=0;i<3;i++)for(int j=0;j<3;j++)for(int k=0;k<3;k++)r[i,j]+=A[i,k]*B[k,j];return r;}
  public Sim(){S.Fix();P.Fix();P.Roll.Frame=P.Pitch.Frame="world";P.Yaw.Frame="handle";P.Roll.Deadzone=P.Pitch.Deadzone=1.5;P.Yaw.Deadzone=4;for(int i=0;i<3;i++)P[i].SpeedDeadzone=3;Hold(.3);} // проверки ниже написаны для этого отсчёта, остальные ставят свой
  public double[] Up(){return new[]{R[1,0],R[1,1],R[1,2]};}
  public void Hold(double t,bool c=false,bool pause=false){for(int i=0;i<t/D;i++)One(new double[3],c,pause);}
  void One(double[] w,bool c=false,bool pause=false){for(int k=0;k<3;k++)w[k]+=Bias[k];if(Send!=null)Send(Up(),w);else M.Step(Up(),w,D,S,P,c,pause);}
  // поворот вокруг мировой оси за время t
  public void World(int ax,double deg,double t=.5){int c=(int)(t/D);for(int i=0;i<c;i++){var w=new double[3];for(int k=0;k<3;k++)w[k]=deg/t*R[ax,k];R=Mul(Rot(ax,deg/c),R);One(w);}}
  // поворот вокруг оси самого геймпада: той, что в начале смотрела вверх (геймпад держат под углом 40°)
  public void Twist(double deg,double t=.5){int c=(int)(t/D);double a=40*Math.PI/180,y=Math.Cos(a),z=-Math.Sin(a);var T=Mul(Mul(Rot(0,-40),Rot(1,deg/c)),Rot(0,40));for(int i=0;i<c;i++){R=Mul(R,T);One(new[]{0,deg/t*y,deg/t*z});}}
  // назад в исходное положение кратчайшим поворотом
  public void Home(double t=.5){var F=Rot(0,40);var M1=new double[3,3];for(int i=0;i<3;i++)for(int j=0;j<3;j++)for(int k=0;k<3;k++)M1[i,j]+=R[k,i]*F[k,j];
   double a=Math.Acos(Math.Max(-1,Math.Min(1,(M1[0,0]+M1[1,1]+M1[2,2]-1)/2)));if(a<1e-6)return;double s=2*Math.Sin(a);var x=new[]{(M1[2,1]-M1[1,2])/s,(M1[0,2]-M1[2,0])/s,(M1[1,0]-M1[0,1])/s};int c=(int)(t/D);double h=a/c,cs=Math.Cos(h),sn=Math.Sin(h),v=1-cs;
   var T=new[,]{{cs+x[0]*x[0]*v,x[0]*x[1]*v-x[2]*sn,x[0]*x[2]*v+x[1]*sn},{x[1]*x[0]*v+x[2]*sn,cs+x[1]*x[1]*v,x[1]*x[2]*v-x[0]*sn},{x[2]*x[0]*v-x[1]*sn,x[2]*x[1]*v+x[0]*sn,cs+x[2]*x[2]*v}};
   for(int i=0;i<c;i++){R=Mul(R,T);One(new[]{x[0]*a*180/Math.PI/t,x[1]*a*180/Math.PI/t,x[2]*a*180/Math.PI/t});}}
  public void Body(int ax,double deg,double t=.5){int c=(int)(t/D);for(int i=0;i<c;i++){var w=new double[3];w[ax]=deg/t;R=Mul(R,Rot(ax,deg/c));One(w);}}}
 static int Count(string s,string x){int c=0,i=-1;while((i=s.IndexOf(x,i+1,StringComparison.Ordinal))>=0)c++;return c;}
 /// Редактор управления War Thunder: файлы, наборы игры, описания
 static void Layout(string root){
  string A=Path.Combine(root,@"src\actions"),ready=File.ReadAllText(Path.Combine(root,@"setup\data\Psychotic.blk"));Preset.Load(File.ReadAllText(Path.Combine(A,"defaults.txt")));
  Func<string,string> flat=x=>System.Text.RegularExpressions.Regex.Replace(x,"\\s+"," ").Replace("{ }","{}").Trim();
  var c=Controls.Read(ready);Ok(".blk: прочитан и записан без потерь",flat(c.Text())==flat(ready)&&c.Text()==Controls.Read(c.Text()).Text());
  bool threw=false;foreach(var x in new[]{"controls{\n hotkeys{\n","controls{}}","settings{a:b=yes}","controls{ x }"})try{Controls.Read(x);threw=true;}catch(FormatException){}Ok(".blk: испорченный файл отклонён",!threw);
  const string head="controls{\n basePresetPaths{\n default:t=\"config/hotkeys/hotkey.keyboard_ver1.blk\"\n }\n hotkeys{\n }\n}\n";
  c=Controls.Read(head);string was=c.Text();Ok("набор игры: клавиша по умолчанию",c.Keys("ID_ZOOM_TOGGLE").Count>0&&!c.KeysOwn("ID_ZOOM_TOGGLE")&&c.Axis("throttle","mouseAxisId")=="2",string.Join(" ",c.Keys("ID_ZOOM_TOGGLE").ConvertAll(k=>k.Id)));
  c.Keys("ID_ZOOM_TOGGLE",new[]{new Combo("k44"),new Combo("k29+m3+t2"),new Combo("k44")});Ok("назначение: две записи, повтор убран",Count(c.Text(),"ID_ZOOM_TOGGLE{")==2&&Controls.Read(c.Text()).Keys("ID_ZOOM_TOGGLE")[1].Id=="k29+m3+t2"&&c.KeysOwn("ID_ZOOM_TOGGLE"));
  c.Keys("ID_ZOOM_TOGGLE",new Combo[0]);Ok("назначение снято",c.Text().Contains("ID_ZOOM_TOGGLE{}")&&Controls.Read(c.Text()).Keys("ID_ZOOM_TOGGLE").Count==0);
  c.Keys("ID_ZOOM_TOGGLE",c.Default("ID_ZOOM_TOGGLE"));Ok("возврат к набору игры убирает запись",c.Text()==was);
  c.Axis("throttle","mouseAxisId","-1");c.Axis("throttle","innerDeadzone","0.2");Ok("ось: в файле только отличия",c.AxisOwn("throttle")&&flat(c.Text()).Contains("throttle{ mouseAxisId:i=-1 innerDeadzone:r=0.2 }"));
  c.Axis("throttle","mouseAxisId","2");c.Axis("throttle","innerDeadzone",c.AxisBase("throttle","innerDeadzone"));Ok("ось: возврат",!c.AxisOwn("throttle")&&!c.Text().Contains("throttle{"));
  c=Controls.Read(head);c.AddGyro();Ok("гироскоп: оси и роль мыши",c.HasGyro&&c.Axis("camx","mouseAxisId")=="0"&&c.Axis("ailerons","mouseAxisId")=="-1"&&c.Param("mouseJoystick")=="no",KeyName.Axis((int)c.AxisNum("rudder","axisId"),c.Pads,true));
  string once=c.Text();c.AddGyro();Ok("гироскоп: повтор ничего не меняет",c.Text()==once);var gp=c.Gamepad(true);Ok("геймпад добавлен после гироскопа",gp.Kind=="x360"&&gp.Ax==c.Pads[0].Ax+8&&gp.Bt==c.Pads[0].Bt+18&&KeyName.Code(gp,"Cross")==gp.Bt+12,"кнопка "+KeyName.Code(gp,"Cross"));
  {var q=Controls.Read(ready);var px=q.Pads.Find(p=>p.Kind=="x360");var pg=q.Pads.Find(p=>p.Kind=="gyro");string keep=q.Axis("gm_steering","axisId")+q.Axis("throttle","axisId")+q.Axis("helicopter_collective","axisId"),hel=q.Axis("helicopter_camx","axisId")+q.Axis("helicopter_pedals","axisId");Func<string,int> id=x=>(int)q.AxisNum(x,"axisId");
   q.AddGyro(new GyroUse{Plane="look",Heli=""});Ok("гироскоп на обзор: взгляд на гироскопе, полёт на стиках",id("camx")==pg.Ax+4&&id("camy")==pg.Ax+1&&q.Axis("camx","relative")=="no"&&q.AxisNum("camx","innerDeadzone")==0&&q.AxisNum("camy","nonlinearity")==0&&q.Axis("camy","mouseAxisId")=="1"&&id("ailerons")==px.Ax+2&&id("elevator")==px.Ax+3&&q.Axis("elevator","inverse")=="yes"&&id("rudder")==px.Ax&&q.GyroRole(0)=="look");
   Ok("гироскоп на обзор: вертолёт «не менять», тяга и танк на месте",hel==q.Axis("helicopter_camx","axisId")+q.Axis("helicopter_pedals","axisId")&&q.GyroRole(1)=="fly"&&keep==q.Axis("gm_steering","axisId")+q.Axis("throttle","axisId")+q.Axis("helicopter_collective","axisId"));
   var both=new GyroUse{Plane="look",Heli="look"};q.AddGyro(both);string t1=q.Text();q.AddGyro(both);Ok("гироскоп на обзор: повтор ничего не меняет, вертолёт тоже",q.Text()==t1&&id("helicopter_camx")==pg.Ax+4&&id("helicopter_cyclic_roll")==px.Ax+2&&id("helicopter_pedals")==px.Ax&&id("helicopter_atgm_aim_y")==pg.Ax+1);
   q.AddGyro(new GyroUse{Plane="look",Heli="look",Tilt=true,Drift=true});Ok("гироскоп на обзор: наклоном и с движением взгляда",id("camx")==pg.Ax&&q.Axis("camx","relative")=="yes");
   q.AddGyro();Ok("гироскоп назад на полёт: обзор вернулся на стик",id("ailerons")==pg.Ax&&id("rudder")==pg.Ax+4&&id("camx")==px.Ax+2&&id("camy")==px.Ax+3&&q.Axis("camy","relative")=="yes"&&q.Axis("camy","inverse")=="no"&&id("helicopter_atgm_aim_x")==px.Ax+2&&q.GyroRole(0)=="fly");
   q.AddGyro(new GyroUse{Plane="look",Heli="fly",Sticks=false});Ok("гироскоп на обзор без стиков: полёт на клавишах",id("ailerons")==-1&&id("rudder")==-1&&id("helicopter_cyclic_roll")==pg.Ax);
   q=Controls.Read(head);q.AddGyro(both);px=q.Pads.Find(p=>p.Kind=="x360");Ok("гироскоп на обзор: пустой файл",px!=null&&id("ailerons")==px.Ax+2&&id("rudder")==px.Ax&&q.HasGyro&&Controls.Read(q.Text()).Text()==q.Text());}
  {var q=Controls.Read(ready);Func<string,string> key=x=>string.Join(" ",q.Keys(x).ConvertAll(y=>y.Id));string roll=key("ailerons_rangeMin");Func<string,bool> w=a0=>key(a0+"_rangeMin")=="k17"&&key(a0+"_rangeMax")=="k31",inv=a0=>key(a0+"_rangeMin")=="k31"&&key(a0+"_rangeMax")=="k17";bool start=w("elevator")&&w("helicopter_cyclic_pitch");
   var look=new GyroUse{Plane="look",Heli="look"};q.AddGyro(look);q.AddGyro(look);bool mid=q.Axis("elevator","inverse")=="yes"&&inv("elevator")&&inv("helicopter_cyclic_pitch")&&key("ailerons_rangeMin")==roll;q.AddGyro();
   Ok("инверсия тангажа не переворачивает W и S",start&&mid&&q.Axis("elevator","inverse")=="no"&&w("elevator")&&w("helicopter_cyclic_pitch"),key("elevator_rangeMin")+" "+key("elevator_rangeMax"));}
  var g=Controls.Read(ready);Ok("готовая раскладка: гироскоп распознан",g.HasGyro);int a=(int)g.AxisNum("gm_steering","axisId");int sw=g.SwapSticks(new[]{"gm_steering"});Ok("стики поменялись местами",sw==1&&g.AxisNum("gm_steering","axisId")==a-2,a+" -> "+g.Axis("gm_steering","axisId"));
  var st0=Controls.Read(ready);Func<string,int> ax0=x=>(int)st0.AxisNum(x,"axisId")-st0.Pads.Find(p=>p.Kind=="x360").Ax;Ok("готовая раскладка: движение на правом стике, камера и тяга на левом",ax0("gm_steering")==2&&ax0("gm_throttle")==3&&ax0("camx")==2&&ax0("camy")==3&&ax0("gm_camx")==0&&ax0("helicopter_camy")==3&&ax0("helicopter_mouse_aim_x")==2&&ax0("helicopter_collective")==1&&ax0("throttle")==1&&st0.HasGyro);
  Func<string,string> padKey=id=>{foreach(var k in st0.Keys(id)){var q=new System.Collections.Generic.List<string>(k.Btn).FindAll(b=>b[0]=='j').ConvertAll(b=>(int.Parse(b.Substring(1))-st0.Pads.Find(p=>p.Kind=="x360").Bt).ToString());if(q.Count>0){q.Sort();return string.Join("+",q);}}return"";};Ok("готовая раскладка: зум на правом стике, крестик с крестовиной",padKey("ID_ZOOM_TOGGLE")=="7"&&padKey("ID_GEAR")=="0+12"&&padKey("ID_TANK_NIGHT_VISION")=="12+2"&&padKey("ID_REPAIR_TANK")=="12",padKey("ID_ZOOM_TOGGLE")+" "+padKey("ID_GEAR"));
  Ok("готовая раскладка: осмотр самолёта и вертолёта относительный, левый стик возвращает взгляд",Array.TrueForAll(new[]{"camx","camy","helicopter_camx","helicopter_camy"},x=>st0.Axis(x,"relative")=="yes"&&st0.AxisNum(x,"innerDeadzone")>0&&padKey(x+"_rangeSet")=="6"&&padKey(x)==""));
  Ok("готовая раскладка: вертолёт, стабилизация снимается кружком, сброс подвески не назначен",padKey("ID_UNLOCK_TARGETING_AT_POINT_HELICOPTER")=="13"&&st0.Keys("ID_JETTISON_SECONDARY_HELICOPTER").FindAll(k=>k.Btn.Count>0).Count==0&&padKey("ID_JETTISON_SECONDARY")!="");
  Ok("готовая раскладка: крестовина вертолёта, стабилизация и лазер",padKey("ID_LOCK_TARGETING_AT_POINT_HELICOPTER")=="3"&&padKey("ID_TOGGLE_LASER_DESIGNATOR_HELICOPTER")=="2"&&padKey("ID_AIR_BRAKE_HELICOPTER")==""&&padKey("ID_SWITCH_SHOOTING_CYCLE_COUNTER_MEASURE_HELICOPTER")==""&&padKey("ID_FLARES_SERIES_HELICOPTER")=="1+5");
  Ok("готовая раскладка: скорость прицела, взгляда и ракеты вертолёта",st0.AxisNum("helicopter_mouse_aim_x","kMul")==1&&st0.AxisNum("helicopter_camx","relSens")==0.75&&ready.Contains("atgmAimSensHelicopter:r=0.25")&&ready.Contains("atgmAimZoomSensHelicopter:r=0.15"));
  var files=Directory.GetFiles(A,"?-*.txt");Array.Sort(files);var acts=Act.Read(Array.ConvertAll(files,f=>File.ReadAllText(f)));int all=0,empty=0;var seen=new System.Collections.Generic.HashSet<string>();string twice="";
  foreach(var q in acts)foreach(var x in q.Items){all++;if(string.IsNullOrEmpty(x.Ru)||string.IsNullOrEmpty(x.En)||x.TextRu.Length<10||x.TextEn.Length<10||x.Kind=='a'&&(x.MaxRu==""||x.MinEn==""))empty++;if(!seen.Add(x.Kind+x.Id))twice+=x.Id+" ";}
  Ok("описания есть у всех действий на двух языках",all>800&&empty==0&&twice=="",all+" "+twice);
  c=Controls.Read(head);int stuck=0;foreach(var q in acts)foreach(var x in q.Items)if(x.Kind=='s'){string v=x.Form=='b'?(x.Get(c)=="yes"?"no":"yes"):x.Form=='c'?"1":Controls.Num(x.Lo+x.Step*Math.Round((x.Hi-x.Lo)/x.Step/3));x.Set(c,v);if(Math.Abs(Controls.Num(x.Get(c))-Controls.Num(v))>1e-6||x.Form=='b'&&x.Get(c)!=v){stuck++;twice+=x.Id+"="+x.Get(c)+"/"+v+" ";}}
  Ok("все настройки записываются и читаются",stuck==0,twice);Ok("настройка повторяется в меню игры",c.Text().Contains("USEROPT_ZOOM_SENSE:i=67")&&c.Text().Contains("zoomSens:r=0.33"));
  string noCat="";foreach(var q in acts)foreach(var x in q.Items)if(!x.HasCat&&!noCat.Contains(x.GroupEn))noCat+=x.GroupEn+"; ";Ok("у каждой группы действий есть цвет",noCat=="",noCat);
  c=Controls.Read(head);Func<string,Act.Clash> hit=k=>Act.Clashes(c,acts,"tank").Find(h=>h.C.Id==k);int before=Act.Clashes(c,acts,"tank").Count,air=Act.Clashes(c,acts,"air").Count;string A1="ID_SMOKE_SCREEN",A2="ID_REPAIR_TANK";
  var odd=new Combo();odd.Btn.Add("k68");odd.Btn.Add("k87");var rev=new Combo();rev.Btn.Add("k87");rev.Btn.Add("k68");c.Keys(A1,new[]{odd});c.Keys(A2,new[]{rev});var got=hit(odd.Id);
  Ok("совпадения: одно сочетание у двух действий, порядок кнопок не важен",got!=null&&got.Who.Count==2&&!got.Usual,before+" "+(got==null?"нет":got.Who.Count+""));Ok("совпадения: другая техника не затронута",Act.Clashes(c,acts,"air").Count==air);
  c.Keys(A2,new Combo[0]);Ok("совпадения: снято назначение, совпадения нет",hit(odd.Id)==null);
  c=Controls.Read("content{\n controls{\n  version:i=5\n }\n settings{\n }\n gui_options{\n  OPTIONS_MODE_GAMEPLAY{\n   USEROPT_HELPERS_MODE:i=0\n   USEROPT_MOUSE_USAGE:i=2\n   USEROPT_MOUSE_USAGE_NO_AIM:i=16\n   USEROPT_LOAD_FUEL_AMOUNT:i=36\n  }\n }\n machineId:t=\"x\"\n}\n");
  Ok("профиль игры: роль мыши перенесена, лишнее нет",c.Param("USEROPT_MOUSE_USAGE")=="1"&&c.Param("USEROPT_MOUSE_USAGE_NO_AIM")=="3"&&!c.Text().Contains("FUEL")&&!c.Text().Contains("machineId"),flat(c.Text()));
  c.Param("USEROPT_MOUSE_USAGE","i","3");c.Role("USEROPT_MOUSE_USAGE");Ok("роль мыши меняет помощь и оси",c.Param("USEROPT_HELPERS_MODE")=="1"&&c.Param("USEROPT_MOUSE_USAGE_NO_AIM")=="2"&&c.Axis("elevator","mouseAxisId")=="1"&&c.Axis("camy","mouseAxisId")=="-1");
  var rd=Controls.Read(ready);Ok("готовая раскладка: прицеливание мышью, без него мышь осматривается",rd.Param("USEROPT_INSTRUCTOR_ENABLED")=="yes"&&rd.Param("USEROPT_HELPERS_MODE")=="0"&&rd.Param("USEROPT_MOUSE_USAGE")=="1"&&rd.Param("USEROPT_MOUSE_USAGE_NO_AIM")=="3"&&rd.Axis("camx","mouseAxisId")=="0"&&rd.Axis("helicopter_camx","mouseAxisId")=="0"&&rd.Axis("elevator","mouseAxisId")=="-1");
  c.Param("USEROPT_HELPERS_MODE","i","3");c.Role("USEROPT_HELPERS_MODE");Ok("полный реализм выключает помощь",c.Param("USEROPT_INSTRUCTOR_ENABLED")=="no"&&c.Param("USEROPT_AUTOTRIM")=="no"&&c.Param("USEROPT_MOUSE_USAGE")=="3");
 }
 static void Main(string[] args){
  var s=new Sim();Ok("покой = 0",V(s.M.Out)=="0.00 0.00 0.00",V(s.M.Out));
  s.World(2,-20);Ok("наклон: крен вправо 20",Near(s.M.Out[0],18.5/33.5)&&Near(s.M.Out[1],0)&&Near(s.M.Out[2],0),V(s.M.Out));
  s.Hold(5);Ok("наклон: крен держится 5 с",Near(s.M.Out[0],18.5/33.5),V(s.M.Out));
  s=new Sim();s.Body(0,15);Ok("наклон: нос вверх 15",Near(s.M.Out[1],13.5/23.5)&&Near(s.M.Out[0],0),V(s.M.Out));
  s=new Sim();s.World(1,-20);double y=s.M.Out[2];s.Hold(3);Ok("наклон: рыскание держится",Near(y,16/26.0)&&s.M.Out[2]>y-.05,y.ToString("0.00")+" -> "+V(s.M.Out));
  s.Hold(.1,true);s.Hold(.2);Ok("сброс центра",V(s.M.Out)=="0.00 0.00 0.00",V(s.M.Out));
  s=new Sim();s.P.Roll.Sensitivity=2;s.World(2,-10);Ok("чувствительность 200%",Near(s.M.Out[0],8.5/16),V(s.M.Out));
  s=new Sim();s.P.Roll.Invert=true;s.P.Roll.Limit=.5;s.World(2,-60);Ok("наоборот и предел 50%",Near(s.M.Out[0],-.5),V(s.M.Out));
  s=new Sim();s.P.Roll.Curve=2;s.World(2,-20);Ok("кривая 2",Near(s.M.Out[0],Math.Pow(18.5/33.5,2)),V(s.M.Out));
  s=new Sim();s.P.Pitch.Mode="off";s.Body(0,15);Ok("ось выключена",s.M.Out[1]==0,V(s.M.Out));
  s=new Sim();s.Hold(.2,false,true);s.World(2,-20);var ps=new Sim();ps.World(2,-20);ps.Hold(.1,false,true);Ok("пауза обнуляет",ps.M.Out[0]==0,V(ps.M.Out));
  // режим скорости
  for(int ax=0;ax<3;ax++){s=new Sim();for(int i=0;i<3;i++){s.P[i].Mode="speed";s.P[i].FullSpeed=120;}
   if(ax==0)s.World(2,-30);else if(ax==1)s.Body(0,30);else s.World(1,-30);double mv=s.M.Out[ax];string during=V(s.M.Out);bool cross=true;for(int i=0;i<3;i++)if(i!=ax)cross&=Near(s.M.Out[i],0);
   s.Hold(1.2);Ok("скорость: ось "+"крен,тангаж,рыскание".Split(',')[ax]+" работает только в движении",Near(mv,57/117.0)&&cross&&s.M.Out[ax]==0,during+" -> стоп -> "+V(s.M.Out));}
  s=new Sim();s.P.Roll.Mode="speed";s.World(2,-30);s.World(2,30);Ok("скорость: обратное движение даёт минус",s.M.Out[0]<-.45,V(s.M.Out));
  s=new Sim();s.P.Roll.Mode="speed";s.World(2,-20);s.Body(0,15);Ok("смешанные режимы: крен по скорости, тангаж по наклону",s.M.Out[1]>.4&&Math.Abs(s.M.Out[0])<.12,V(s.M.Out));
  s=new Sim();s.P.Roll.SmoothMs=200;s.World(2,-20,.02);double q=s.M.Out[0];s.Hold(2);Ok("плавность",q<.15&&Near(s.M.Out[0],18.5/33.5),q.ToString("0.00")+" -> "+V(s.M.Out));
  s=new Sim();s.S.AutoCalibrate=false;s.Bias=new[]{4.0,-5,6};s.Hold(1);bool drift=Math.Abs(s.M.Angle[2])>3;s.M.Recalibrate();s.Hold(1);bool run=s.M.Cal==1&&V(s.M.Out)=="0.00 0.00 0.00";s.Hold(1.1);bool done=s.M.Cal==2;s.Hold(10);Ok("рекалибровка убирает большой уход",drift&&run&&done&&V(s.M.Out)=="0.00 0.00 0.00"&&Math.Abs(s.M.Angle[2])<.5,V(s.M.Angle));
  s.World(2,-20);Ok("после рекалибровки крен верный",Near(s.M.Out[0],18.5/33.5),V(s.M.Out));
  s=new Sim();s.M.Recalibrate();s.Hold(1);s.World(2,-20);bool again=s.M.Cal==1;s.Hold(1.5);again&=s.M.Cal==1;s.Hold(.7);Ok("движение начинает отсчёт заново",again&&s.M.Cal==2);
  s=new Sim();s.M.Recalibrate();for(int i=0;i<12;i++)s.World(2,i%2==0?20:-20,1);Ok("геймпад в движении: калибровка не засчитана",s.M.Cal==3);
  s=new Sim();s.M.Recalibrate();s.Hold(.5);s.M.Lost();Ok("связь пропала: калибровка прервана",s.M.Cal==3);
  s=new Sim();s.Bias=new[]{.4,.5,-.3};s.Hold(8);s.Hold(.1,true);s.Hold(30);Ok("уход датчика убирается сам",V(s.M.Out)=="0.00 0.00 0.00"&&Math.Abs(s.M.Angle[2])<1,s.M.Angle[2].ToString("0.00")+"°");
  // рыскание вокруг оси геймпада
  foreach(var lean in new[]{20,35,60}){s=new Sim();s.World(2,-lean);double r0=s.M.Out[0];s.Twist(-25);string got=V(s.M.Out);bool on=Near(s.M.Out[2],21/26.0)&&Near(s.M.Out[0],r0)&&Near(s.M.Out[1],0);s.Twist(25);s.World(2,lean);
   var o=new Sim();Classic(o);o.World(2,-lean);o.Twist(-25);Ok("крен "+lean+"°, поворот по своей оси: только рыскание",on&&V(s.M.Out)=="0.00 0.00 0.00",got+", вокруг вертикали "+V(o.M.Out));}
  s=new Sim();s.Body(0,15);double p0=s.M.Out[1];s.Twist(-25);Ok("нос вверх, поворот по своей оси: тангаж на месте",Near(s.M.Out[2],21/26.0)&&Near(s.M.Out[1],p0)&&Near(s.M.Out[0],0),V(s.M.Out));
  s=new Sim();s.World(2,-30);s.Body(0,15);var o2=new Sim();Classic(o2);o2.World(2,-30);o2.Body(0,15);Ok("крен и тангаж вместе почти не задевают рыскание",Math.Abs(s.M.Out[2])<.05&&Near(s.M.Out[0],28.5/33.5)&&Near(s.M.Out[1],11.45/23.5),V(s.M.Out)+", вокруг вертикали "+V(o2.M.Out));
  s=new Sim();for(int i=0;i<12;i++){s.World(2,-30);s.Body(0,20);s.Twist(-10);s.Home();}Ok("много манёвров подряд: рыскание не копится",Math.Abs(s.M.Angle[2])<4,V(s.M.Angle));
  s=new Sim();s.World(1,-25);s.Hold(.5);s.Body(2,-20);Ok("сначала поворот, потом крен: без тангажа",s.M.Out[0]>.4&&Math.Abs(s.M.Out[1])<.1,V(s.M.Out));
  s=new Sim();Classic(s);s.World(2,-30);s.World(1,-20);Ok("рыскание вокруг вертикали",Near(s.M.Out[2],16/26.0),V(s.M.Out));
  // выбор движения и отсчёта у каждой оси
  Action<Sim>[] mw={x=>x.World(2,-20),x=>x.Body(0,20),x=>x.World(1,-20)},mp={x=>x.Body(2,-20),x=>x.Body(0,20),x=>x.Body(1,-20)};bool any=true,anySp=true;string why="";
  foreach(var fr in new[]{"pad","world"})for(int ax=0;ax<3;ax++)for(int k=0;k<3;k++){var mv3=fr=="pad"?mp:mw;s=new Sim();var z=s.P[ax];z.Source=AxisCfg.Moves[k];z.Frame=fr;z.Range=30;z.Deadzone=0;for(int i=0;i<3;i++)if(i!=ax)s.P[i].Mode="off";
   for(int e=0;e<3;e++){mv3[e](s);bool g=Near(s.M.Out[ax],e==k?20/30.0:0);if(!g)why+=fr+ax+k+e+":"+V(s.M.Out)+" ";any&=g;s.Home();s.Hold(.1,true);}
   z.Mode="speed";z.FullSpeed=120;z.SpeedDeadzone=0;for(int e=0;e<3;e++){mv3[e](s);bool g=Near(s.M.Out[ax],e==k?40/120.0:0);if(!g)why+="sp"+fr+ax+k+e+":"+V(s.M.Out)+" ";anySp&=g;s.Home();s.Hold(.1,true);s.Hold(1);}}
  Ok("любая ось считывает любое движение: угол",any,why);Ok("любая ось считывает любое движение: скорость",anySp,why);
  Func<string,string,Action<Sim>,double> ang=(src,fr,f)=>{var x=new Sim();x.P.Roll.Source=src;x.P.Roll.Frame=fr;x.P.Roll.Range=90;f(x);return x.M.Angle[0];};
  double a1=ang("yaw","pad",x=>{x.Body(2,-45);x.Body(1,-30);}),a2=ang("roll","pad",x=>{x.Body(2,-45);x.Body(1,-30);}),a3=ang("pitch","pad",x=>{x.Body(2,-45);x.Body(1,-30);});
  Ok("геймпад: в крене 45° поворот вокруг своей оси меняет только рыскание",Near(a1,30,.5)&&Near(a2,45,.5)&&Near(a3,0,.5),a2.ToString("0.0")+" "+a3.ToString("0.0")+" "+a1.ToString("0.0"));
  a1=ang("pitch","pad",x=>{x.Body(2,-60);x.Body(0,30);});a2=ang("pitch","world",x=>{x.World(2,-60);x.Body(0,30);});Ok("тангаж в крене 60°: геймпад полный, мир слабее",Near(a1,30,.5)&&a2<16,a1.ToString("0.0")+" / "+a2.ToString("0.0"));
  // сила тяжести не выбирает оси: центр сброшен лёжа, стоя, на боку и вверх ногами
  bool free=true;string wf="";var poses=new Action<Sim>[]{x=>x.Body(0,-40),x=>x.Body(0,50),x=>x.Body(2,90),x=>x.Body(2,170),x=>{x.Body(0,60);x.Body(1,70);}};
  for(int ps1=0;ps1<poses.Length;ps1++)for(int e=0;e<3;e++){s=new Sim();for(int i=0;i<3;i++)s.P[i].Frame="pad";poses[ps1](s);s.Hold(3);s.Hold(.1,true);mp[e](s);bool g=true;for(int i=0;i<3;i++)g&=Near(s.M.Angle[i],i==e?20:0,.7);if(!g)wf+=ps1+"/"+e+":"+V(s.M.Angle)+" ";free&=g;}
  Ok("геймпад: оси одинаковы в любом положении центра",free,wf);
  s=new Sim();for(int i=0;i<3;i++)s.P[i].Frame="pad";double worst=0;for(int i=0;i<12;i++){s.Body(2,-45);s.Body(1,-30);s.Body(0,25);s.Home();s.Hold(.6);for(int k=0;k<3;k++)worst=Math.Max(worst,Math.Abs(s.M.Angle[k]));}Ok("геймпад: после манёвров все оси возвращаются к нулю",worst<2,worst.ToString("0.0")+"°");
  s=new Sim();s.S.AutoCalibrate=false;for(int i=0;i<3;i++)s.P[i].Frame="pad";s.Body(2,-45);s.Body(1,-30);s.Hold(40);Ok("геймпад: удерживаемые углы стоят 40 с",Near(s.M.Angle[0],45,2)&&Near(s.M.Angle[1],0,2)&&Near(s.M.Angle[2],30,2),V(s.M.Angle));
  s=new Sim();s.S.AutoCalibrate=false;for(int i=0;i<3;i++)s.P[i].Frame="pad";s.Body(2,-30);s.Bias=new[]{.05,0,.05};s.Hold(40);string held=V(s.M.Angle);bool dr=Near(s.M.Angle[0],30,3)&&Math.Abs(s.M.Angle[1])<3&&Math.Abs(s.M.Angle[2])<3;s.Body(2,30);s.Hold(90);for(int i=0;i<3;i++)dr&=Math.Abs(s.M.Angle[i])<4;Ok("геймпад: малый уход датчика не накапливается",dr,held+" -> "+V(s.M.Angle));
  s=new Sim();s.P.Roll.Source="yaw";s.P.Roll.Frame="world";s.P.Roll.ReturnSeconds=0;s.P.Roll.Range=90;s.World(2,-35);s.Twist(-25);Ok("две оси считывают поворот по-разному",Near(s.M.Angle[2],25,.6)&&Near(s.M.Angle[0],25*Math.Cos(35*Math.PI/180),.6),V(s.M.Angle));
  s=new Sim();s.P.Roll.Frame=s.P.Pitch.Frame="pad";s.Body(0,88);s.Hold(.2);s.Body(0,20);bool fin=true;for(int i=0;i<3;i++)fin&=!double.IsNaN(s.M.Out[i])&&Math.Abs(s.M.Angle[i])<=180;Ok("геймпад отвесно: крен не срывается",fin&&Math.Abs(s.M.Angle[0])<5,V(s.M.Angle));
  var old=Json.Parse<Profile>("{\"Name\":\"x\",\"Roll\":{\"Mode\":\"position\"},\"Pitch\":{\"Mode\":\"speed\"},\"Yaw\":{\"Mode\":\"position\"}}");old.Fix();var back=Json.Parse<Profile>(Json.Text(old));back.Fix();
  bool pads=true;foreach(var pr in Presets.Make(true))for(int i=0;i<3;i++)pads&=pr[i].Frame=="pad"&&pr[i].Source==AxisCfg.Moves[i];var fresh=new Settings();fresh.Fix();foreach(var pr in fresh.Profiles)for(int i=0;i<3;i++)pads&=pr[i].Frame=="pad";Ok("новые профили: все оси относительно геймпада",pads);
  Ok("старый профиль: движения и отсчёт по умолчанию",old.Roll.Source+old.Roll.Frame+old.Pitch.Source+old.Pitch.Frame+old.Yaw.Source+old.Yaw.Frame=="rollworldpitchpadyawhandle"&&back.Pitch.Frame=="pad"&&back.Yaw.Source=="yaw");
  // каналы
  {bool zero=true;foreach(var pr in Presets.Make(true))for(int i=0;i<3;i++)zero&=pr[i].Deadzone==0&&pr[i].SpeedDeadzone==0;string got="";bool moves=true;for(int i=0;i<3;i++){var z=new Sim{P=new Profile()};z.Hold(.1,true);z.Hold(5);double rest=Math.Max(Math.Abs(z.M.Out[0]),Math.Max(Math.Abs(z.M.Out[1]),Math.Abs(z.M.Out[2])));if(i<2)z.Body(i==0?2:0,i==0?-1:1);else z.Twist(-1);double v=Math.Abs(z.M.Out[i]);got+=rest.ToString("0.000")+"/"+v.ToString("0.000")+" ";moves&=rest<.005&&v>.02;}
   Ok("новый профиль: мёртвых зон нет, 1° уже виден, в покое ось стоит",zero&&moves,got);}
  var P=new Profile();var m=VirtualPad.Mix(new[]{.5,-.25,.1},P);Ok("раскладка War Thunder",m[0]==.5&&m[3]==.5&&m[1]==-.25&&m[2]==-.25&&m[4]==.1&&m[5]==.1);
  Ok("в окнах Windows джойстик отпускается, в игре нет",VirtualPad.WindowsUi("ApplicationFrameWindow")&&VirtualPad.WindowsUi("Windows.UI.Core.CoreWindow")&&!VirtualPad.WindowsUi("DagorWClass")&&!VirtualPad.WindowsUi("Chrome_WidgetWin_1"));
  P.Yaw.Output="LX";m=VirtualPad.Mix(new[]{.5,0,.2},P);Ok("две оси в один канал складываются, курок отпущен",Near(m[0],.7,1e-9)&&double.IsNaN(m[4]));
  // кнопки
  var pk=new byte[100];pk[56]=1;uint touch=Engine.Mask(pk);pk[39]=1;uint press=Engine.Mask(pk);pk[62]=1;uint two=Engine.Mask(pk);var b=new Bind().Set("pad:TouchClick");
  Ok("касание не сбрасывает, нажатие сбрасывает, двумя пальцами нет",!b.Down(touch)&&b.Down(press)&&!b.Down(two));
  pk=new byte[100];pk[37]=4;uint l1=Engine.Mask(pk);pk[37]=4|64;uint both=Engine.Mask(pk);b=new Bind().Set("pad:L1+Cross");Ok("сочетание L1+крестик",!b.Down(l1)&&b.Down(both)&&Bind.FromMask(both)=="pad:L1+Cross",Bind.Label("pad:L1+Cross",true));
  int bit=0;bool map=true;foreach(var nm in "Share L3 R3 Options DpadUp DpadRight DpadDown DpadLeft L2 R2 L1 R1 Triangle Circle Cross Square".Split(' ')){pk=new byte[100];pk[36+bit/8]=(byte)(1<<bit%8);map&=Bind.FromMask(Engine.Mask(pk))=="pad:"+nm;bit++;}Ok("все 16 кнопок на своих местах (протокол DSU)",map);
  // настройки
  var dir=Path.Combine(Path.GetTempPath(),"pc-test-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(dir);var file=Path.Combine(dir,"settings.json");
  var st=new Store(file);st.S.Current.Roll.Sensitivity=1.7;st.S.Current.ResetBind="key:120";st.Save();var s2=new Store(file);Ok("сохранение и чтение",s2.S.Current.Roll.Sensitivity==1.7&&s2.S.Current.ResetBind=="key:120"&&s2.S.Profiles.Count==2);
  File.WriteAllText(file,"{\"Profiles\":[{\"Name\":\"A\",\"Roll\":{\"Range\":9999,\"Mode\":\"zzz\"}},{\"Name\":\"A\"}]}");s2=new Store(file);Ok("неполный файл: значения по умолчанию и границы",s2.S.Profiles[0].Roll.Range==90&&s2.S.Profiles[0].Roll.Mode=="position"&&s2.S.Profiles[0].Pitch.Range==25&&s2.S.Port==26760&&s2.S.Profiles[0].Name!=s2.S.Profiles[1].Name);
  File.WriteAllText(file,"{мусор");s2=new Store(file);Ok("испорченный файл не роняет программу",s2.S.Profiles.Count==2&&File.Exists(file+".broken"));
  // сеть: поддельный DSU-сервер
  using(var srv=new UdpClient(new IPEndPoint(IPAddress.Loopback,0))){st=new Store(Path.Combine(dir,"net.json"));st.S.Port=((IPEndPoint)srv.Client.LocalEndPoint).Port;var e=new Engine(st,true);double[] last=null;e.Tap=(o,bt)=>last=(double[])o.Clone();e.Start();
   IPEndPoint cl=new IPEndPoint(IPAddress.Any,0);srv.Client.ReceiveTimeout=4000;var r1=srv.Receive(ref cl);var r2=srv.Receive(ref cl);Ok("запросы к серверу",r1.Length==20&&r2.Length==28);
   var sm=new Sim();ulong t=1;sm.Send=(up,w)=>{var p=new byte[100];p[0]=68;p[1]=83;p[2]=85;p[3]=83;BitConverter.GetBytes(0x100002u).CopyTo(p,16);p[21]=2;p[30]=5;BitConverter.GetBytes(t+=4000).CopyTo(p,68);
     var f=new[]{-up[0],-up[1],-up[2],w[0],-w[1],-w[2]};for(int i=0;i<6;i++)BitConverter.GetBytes((float)f[i]).CopyTo(p,76+4*i);srv.Send(p,100,cl);Thread.Sleep(1);};
   sm.Hold(.4);sm.Body(2,-20);Thread.Sleep(60);Ok("пакеты -> оси",last!=null&&Near(last[0],18.5/33.5,.05)&&Near(last[1],0,.05)&&Near(last[2],0,.05),last==null?"нет":V(last));
   Thread.Sleep(900);Ok("датчики пропали -> 0",last[0]==0&&last[1]==0);
   e.Wiggle(1);Thread.Sleep(Engine.WiggleDelay+700);Ok("показ одной оси игре",Math.Abs(last[1])>.5&&last[0]==0&&last[2]==0,V(last));e.End();}
  // дублирование джойстиков
  {GameDevice D(int v,int pid,string id,int idx=-1){return new GameDevice{Vid=v,Pid=pid,Instance=id,Index=idx,Virtual=idx>=0};}
   string J(string path,string kind,int mine,bool data,params GameDevice[] d){var q=new Snapshot();q.Devices.AddRange(d);Psychotic.Monitor.Judge(q,path,kind,mine,data);return q.Double+(q.Others.Count>0?"+"+q.Others.Count:"");}
   var me=D(0x54C,0x5C4,"ME",2);var xb=D(0x45E,0x28E,"XB",1);var ds=D(0x54C,0xCE6,"DS");var hotas=D(0x44F,0xB10A,"HOTAS");
   Ok("обычный набор: дублей нет",J("DS","ds4",2,true,me,xb)=="");Ok("виден физический геймпад",J("DS","ds4",2,true,me,xb,ds)=="physical");
   Ok("отдельный джойстик не считается дублем",J("DS","ds4",2,true,me,xb,hotas)=="+1");Ok("DS4Windows не ответил: геймпад Sony при живом гироскопе",J("","ds4",2,true,me,xb,ds)=="physical"&&J(null,"ds4",2,false,me,xb,ds)=="+1");
   Ok("второй виртуальный DualShock 4",J("DS","ds4",2,true,me,D(0x54C,0x5C4,"B",3))=="twin");Ok("лишние виртуальные Xbox",J("DS","ds4",2,true,me,xb,D(0x45E,0x28E,"X2",3))=="many");Ok("режим Xbox 360 вместе с DS4Windows",J("DS","x360",2,true,xb,D(0x45E,0x28E,"ME",2))=="");
   Ok("путь -> экземпляр",DeviceList.Instance(@"\\?\hid#vid_054c&pid_05c4#2&5&0&0000#{4d1e55b2}")==@"HID\VID_054C&PID_05C4\2&5&0&0000");
   Ok("Steam Input из файла",Psychotic.Monitor.SteamState("\"SteamController_PSSupport\"\t\t\"0\"")=="off"&&Psychotic.Monitor.SteamState("\"SteamController_PSSupport\" \"2\"")=="on"&&Psychotic.Monitor.SteamState("")=="unknown"&&Psychotic.Monitor.SteamState("\"SteamController_PSSupport\" \"0\"\n\"SteamController_XBoxSupport\" \"1\"")=="on"&&Psychotic.Monitor.SteamState("\"SteamController_PSSupport\" \"0\"\n\"SteamController_XBoxSupport\" \"0\"")=="off");}
  Layout(args[0]);
  Directory.Delete(dir,true);Console.WriteLine(bad==0?"ВСЕ "+n+" ПРОШЛИ":bad+" из "+n+" НЕ ПРОШЛИ");Environment.Exit(bad);}
}
