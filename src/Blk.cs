using System;using System.Collections.Generic;using System.Globalization;using System.IO;using System.Linq;using System.Text;
namespace Psychotic{
/// Запись файла .blk: параметр «имя:тип=значение» или блок «имя{…}». Порядок и незнакомые записи сохраняются
public class Blk{
 public string Name,Type,Raw;public List<Blk> Kids;
 public static Blk Block(string n){return new Blk{Name=n,Kids=new List<Blk>()};}
 public static Blk Value(string n,string type,string raw){return new Blk{Name=n,Type=type,Raw=raw};}
 public Blk this[string n]{get{return Kids==null?null:Kids.FirstOrDefault(k=>k.Name==n);}}
 public string Text{get{return Raw!=null&&Raw.Length>1&&(Raw[0]=='"'||Raw[0]=='\'')?Raw.Substring(1,Raw.Length-2):Raw;}}
 public int Int(string n,int no=0){int v;var k=this[n];return k!=null&&k.Raw!=null&&int.TryParse(k.Raw,out v)?v:no;}
 public string Str(string n){var k=this[n];return k==null?null:k.Text;}
 public Blk Open(string n){var k=Kids.FirstOrDefault(x=>x.Name==n&&x.Kids!=null);if(k==null)Kids.Add(k=Block(n));return k;}
 public void Put(string n,string type,string raw){var k=Kids.FirstOrDefault(x=>x.Name==n&&x.Kids==null);if(k==null)Kids.Add(Value(n,type,raw));else k.Raw=raw;}
 public void Drop(string n){Kids.RemoveAll(k=>k.Name==n);}
 // ---------- чтение ----------
 public static Blk Parse(string s){int i=0,line=1;var root=Block("");var open=new Stack<Blk>();open.Push(root);
  Func<string,Exception> bad=m=>new FormatException(m+", "+line);
  Action skip=()=>{while(i<s.Length){char c=s[i];if(c=='\n')line++;if(char.IsWhiteSpace(c)||c==';'||c=='\uFEFF')i++;else if(c=='/'&&i+1<s.Length&&s[i+1]=='/'){while(i<s.Length&&s[i]!='\n')i++;}
    else if(c=='/'&&i+1<s.Length&&s[i+1]=='*'){int e=s.IndexOf("*/",i+2,StringComparison.Ordinal);if(e<0)throw bad("/*");line+=s.Substring(i,e-i).Count(x=>x=='\n');i=e+2;}else break;}};
  Func<string> quoted=()=>{char q=s[i];int b=i++;while(i<s.Length&&s[i]!=q){if(s[i]=='~'&&i+1<s.Length)i++;if(s[i]=='\n')throw bad("\"");i++;}if(i>=s.Length)throw bad("\"");i++;return s.Substring(b,i-b);};
  while(true){skip();if(i>=s.Length)break;if(s[i]=='}'){if(open.Count==1)throw bad("}");open.Pop();i++;continue;}
   string n;if(s[i]=='"'||s[i]=='\''){n=quoted();n=n.Substring(1,n.Length-2);}else{int b=i;while(i<s.Length&&(char.IsLetterOrDigit(s[i])||"_-.~@#$/".IndexOf(s[i])>=0))i++;if(i==b)throw bad(s[i].ToString());n=s.Substring(b,i-b);}
   skip();if(i>=s.Length)throw bad(n);
   if(s[i]=='{'){i++;var k=Block(n);open.Peek().Kids.Add(k);open.Push(k);continue;}
   if(s[i]!=':')throw bad(n);i++;int t=i;while(i<s.Length&&char.IsLetterOrDigit(s[i]))i++;string type=s.Substring(t,i-t);while(i<s.Length&&(s[i]==' '||s[i]=='\t'))i++;if(type==""||i>=s.Length||s[i]!='=')throw bad(n);i++;while(i<s.Length&&(s[i]==' '||s[i]=='\t'))i++;
   string v;if(i<s.Length&&(s[i]=='"'||s[i]=='\''))v=quoted();else{int b=i;while(i<s.Length&&s[i]!='\n'&&s[i]!='\r'&&s[i]!=';'&&s[i]!='}')i++;v=s.Substring(b,i-b).Trim();}
   open.Peek().Kids.Add(Value(n,type,v));}
  if(open.Count>1)throw bad(open.Peek().Name);return root;}
 // ---------- запись: так же, как пишет сама игра ----------
 static string Key(string n){return n!=""&&n.All(c=>char.IsLetterOrDigit(c)||c=='_'||c=='-'||c=='.')?n:"\""+n+"\"";}
 public string Write(){var b=new StringBuilder();foreach(var k in Kids)k.Write(b,0);return b.ToString();}
 void Write(StringBuilder b,int d){b.Append(' ',2*d).Append(Key(Name));if(Kids==null){b.Append(':').Append(Type).Append('=').Append(Raw).Append('\n');return;}
  if(Kids.Count==0){b.Append("{}\n");return;}b.Append("{\n");foreach(var k in Kids)k.Write(b,d+1);b.Append(' ',2*d).Append("}\n\n");}
}
/// Одно назначение: клавиша или сочетание. Коды: k клавиатура, m мышь, j кнопка джойстика; Act: способ нажатия из игры
public class Combo{
 public List<string> Btn=new List<string>();public int Act;
 public Combo(){}public Combo(string s){foreach(var x in s.Split('+'))if(x[0]=='t')Act=int.Parse(x.Substring(1));else Btn.Add(x);}
 public string Id{get{return string.Join("+",Btn.OrderBy(x=>x,StringComparer.Ordinal))+(Act==0?"":"+t"+Act);}}
 public static bool Same(IList<Combo> a,IList<Combo> b){return a.Count==b.Count&&a.Select(x=>x.Id).OrderBy(x=>x).SequenceEqual(b.Select(x=>x.Id).OrderBy(x=>x));}
}
/// Набор управления, встроенный в игру: файл игрока хранит только отличия от него
public class Preset{
 public readonly Dictionary<string,List<Combo>> Keys=new Dictionary<string,List<Combo>>();public readonly Dictionary<string,Dictionary<string,string>> Axes=new Dictionary<string,Dictionary<string,string>>();public readonly Dictionary<string,string> Params=new Dictionary<string,string>();
 static Dictionary<string,string[]> raw;static readonly Dictionary<string,Preset> done=new Dictionary<string,Preset>();
 public static void Load(string text){raw=new Dictionary<string,string[]>(StringComparer.OrdinalIgnoreCase);done.Clear();string n=null;var l=new List<string>();foreach(var x in text.Split('\n').Select(y=>y.TrimEnd('\r')).Concat(new[]{"@"})){if(x.StartsWith("@")){if(n!=null)raw[n.Split(' ')[0]]=new[]{n}.Concat(l).ToArray();n=x.Substring(1);l.Clear();}else if(x!="")l.Add(x);}}
 /// «config/hotkeys/hotkey.keyboard_ver1.blk» -> «keyboard_ver1»
 public static string Short(string path){if(string.IsNullOrEmpty(path))return"empty_ver1";var n=path.Substring(path.LastIndexOf('/')+1);if(n.StartsWith("hotkey.",StringComparison.OrdinalIgnoreCase))n=n.Substring(7);if(n.EndsWith(".blk",StringComparison.OrdinalIgnoreCase))n=n.Substring(0,n.Length-4);return n;}
 public static bool Known(string n){return raw.ContainsKey(n);}
 public static Preset Get(string n){n=n.ToLowerInvariant();Preset p;if(done.TryGetValue(n,out p))return p;p=new Preset();string[] l;if(!raw.TryGetValue(n,out l))return p;done[n]=p;
  var up=l[0].Split(' ');if(up.Length>1&&up[1]!=""&&!string.Equals(up[1],n,StringComparison.OrdinalIgnoreCase)){var b=Get(up[1]);foreach(var k in b.Keys)p.Keys[k.Key]=k.Value;foreach(var a in b.Axes)p.Axes[a.Key]=new Dictionary<string,string>(a.Value);foreach(var x in b.Params)p.Params[x.Key]=x.Value;}
  foreach(var x in l.Skip(1)){var w=x.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries);
   if(x[0]=='$')p.Params[w[0].Substring(1)]=Yes(string.Join(" ",w.Skip(1)));
   else if(x[0]=='.'){Dictionary<string,string> a;if(!p.Axes.TryGetValue(w[0].Substring(1),out a))p.Axes[w[0].Substring(1)]=a=new Dictionary<string,string>();foreach(var y in w.Skip(1)){int e=y.IndexOf('=');a[y.Substring(0,e)]=Yes(y.Substring(e+1));}}
   else p.Keys[w[0]]=w.Skip(1).Where(y=>y!="-").Select(y=>new Combo(y)).ToList();}
  return p;}
 static string Yes(string s){return s=="True"?"yes":s=="False"?"no":s;}
}
/// Устройство, под которое в файле отведены номера кнопок и осей
public class Pad{public string Id,Name;public int Ax,Bt,AxN,BtN;public bool Implied;
 /// x360, ds (DualShock и DualSense напрямую), gyro (виртуальный джойстик программы), other
 public string Kind{get{return Id=="x360"?"x360":Id=="054C:05C4"?"gyro":Id.StartsWith("054C:",StringComparison.OrdinalIgnoreCase)?"ds":"other";}}}
/// Как использовать гироскоп. Tilt: смотреть вбок наклоном, а не поворотом. Drift: взгляд едет, пока геймпад наклонён. Sticks: полёт на стиках, когда гироскоп занят обзором
public class GyroUse{public string Plane="fly",Heli="fly";public bool Tilt,Drift,Sticks=true;public bool Look{get{return Plane=="look"||Heli=="look";}}}
/// Управление War Thunder: набор игры плюс отличия из файла
public class Controls{
 public Blk C,Set;public Preset Base;public string BaseName;
 public const string GyroPad="054C:05C4";
 public static Controls Read(string text){var t=Blk.Parse(text);var c=t["controls"];if(c==null&&t["content"]!=null&&t["content"].Kids!=null){t=t["content"];c=t["controls"];}
  if(c==null||c.Kids==null)throw new FormatException("controls");var s=t["settings"];var r=new Controls(c,s!=null&&s.Kids!=null?s:Blk.Block("settings"));r.FromProfile(t["gui_options"]);return r;}
 Controls(Blk c,Blk s){C=c;Set=s;var b=C["basePresetPaths"];BaseName=Preset.Short(b==null?null:b.Str("default"));Base=Preset.Get(BaseName);}
 /// В новый файл попадают только эти два раздела: личных данных из machine.blk там нет
 public string Text(){var r=Blk.Block("");r.Kids.Add(C);if(Set.Kids.Count>0)r.Kids.Add(Set);return r.Write();}
 // ---------- кнопки ----------
 static Combo ToCombo(Blk b){var c=new Combo();foreach(var k in b.Kids)if(k.Name=="keyboardKey")c.Btn.Add("k"+k.Raw);else if(k.Name=="mouseButton")c.Btn.Add("m"+k.Raw);else if(k.Name=="joyButton")c.Btn.Add("j"+k.Raw);else if(k.Name=="activationType")int.TryParse(k.Raw,out c.Act);return c;}
 List<Blk> Own(string id){var h=C["hotkeys"];return h==null||h.Kids==null?new List<Blk>():h.Kids.Where(k=>k.Name==id&&k.Kids!=null).ToList();}
 public List<Combo> Default(string id){List<Combo> l;return Base.Keys.TryGetValue(id,out l)?l:new List<Combo>();}
 public List<Combo> Keys(string id){var o=Own(id);return o.Count>0?o.Select(ToCombo).Where(c=>c.Btn.Count>0).ToList():Default(id);}
 public void Keys(string id,IEnumerable<Combo> list){var l=list.Where(c=>c.Btn.Count>0).GroupBy(c=>c.Id).Select(g=>g.First()).ToList();var h=C.Open("hotkeys");int at=h.Kids.FindIndex(k=>k.Name==id);h.Drop(id);if(at<0)at=h.Kids.Count;if(Combo.Same(l,Default(id)))return;
  if(l.Count==0){h.Kids.Insert(at,Blk.Block(id));return;}
  foreach(var c in l){var b=Blk.Block(id);foreach(var x in c.Btn)b.Kids.Add(Blk.Value(x[0]=='k'?"keyboardKey":x[0]=='m'?"mouseButton":"joyButton","i",x.Substring(1)));if(c.Act!=0)b.Kids.Add(Blk.Value("activationType","i",c.Act.ToString()));h.Kids.Insert(at++,b);}}
 public bool KeysOwn(string id){return Own(id).Count>0&&!Combo.Same(Keys(id),Default(id));}
 public IEnumerable<string> OwnIds{get{var h=C["hotkeys"];return h==null||h.Kids==null?new string[0]:h.Kids.Select(k=>k.Name).Distinct();}}
 // ---------- оси ----------
 static readonly string[] FromZero={"throttle","helicopter_collective","human_uav_throttle","gm_sight_distance"};
 public static readonly string[] Attrs={"axisId","mouseAxisId","innerDeadzone","rangeMin","rangeMax","inverse","nonlinearity","kAdd","kMul","relSens","relStep","relative","keepDisabledValue"};
 static string Usual(string axis,string a){switch(a){case"axisId":case"mouseAxisId":return"-1";case"innerDeadzone":return"0.05";case"rangeMin":return FromZero.Contains(axis)?"0":"-1";case"rangeMax":case"kMul":case"relSens":return"1";case"nonlinearity":case"kAdd":case"relStep":return"0";default:return"no";}}
 public string AxisBase(string axis,string a){Dictionary<string,string> d;string v;return Base.Axes.TryGetValue(axis,out d)&&d.TryGetValue(a,out v)?v:Usual(axis,a);}
 Blk AxisBlk(string axis){var x=C["axes"];return x==null?null:x[axis];}
 public string Axis(string axis,string a){var o=AxisBlk(axis);var v=o==null?null:o.Str(a);return v??AxisBase(axis,a);}
 public double AxisNum(string axis,string a){return Num(Axis(axis,a));}
 public void Axis(string axis,string a,string v){var o=AxisBlk(axis);if(Eq(v,AxisBase(axis,a))){if(o==null||o.Kids==null)return;o.Drop(a);if(o.Kids.Count==0)C["axes"].Drop(axis);return;}
  C.Open("axes").Open(axis).Put(a,a.EndsWith("Id")?"i":v=="yes"||v=="no"?"b":"r",v);}
 public void AxisReset(string axis){var x=C["axes"];if(x!=null)x.Drop(axis);}
 public bool AxisOwn(string axis){return Attrs.Any(a=>!Eq(Axis(axis,a),AxisBase(axis,a)));}
 public IEnumerable<string> AxisNames{get{var x=C["axes"];return x==null?Base.Axes.Keys:(IEnumerable<string>)Base.Axes.Keys.Union(x.Kids.Select(k=>k.Name)).ToList();}}
 public static double Num(string s){double v;return double.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out v)?v:0;}
 public static string Num(double v){return Math.Round(v,4).ToString("0.####",CultureInfo.InvariantCulture);}
 static bool Eq(string a,string b){if(a==b)return true;double x,y;return double.TryParse(a,NumberStyles.Float,CultureInfo.InvariantCulture,out x)&&double.TryParse(b,NumberStyles.Float,CultureInfo.InvariantCulture,out y)&&Math.Abs(x-y)<1e-6;}
 // ---------- параметры и настройки ----------
 const string Usage="USEROPT_MOUSE_USAGE",NoAim="USEROPT_MOUSE_USAGE_NO_AIM",Helpers="USEROPT_HELPERS_MODE",Instr="USEROPT_INSTRUCTOR_ENABLED",Trim="USEROPT_AUTOTRIM";
 static readonly string[] InProfile={Helpers,Usage,NoAim,Instr,Trim,"USEROPT_SHIP_COMBINE_PRI_SEC_TRIGGERS","USEROPT_SINGLE_SHOT_BY_TURRET","USEROPT_WHEEL_CONTROL_SHIP","USEROPT_AUTOMATIC_TRANSMISSION_TANK","USEROPT_APU_AUTO_DEFAULT_TANK","USEROPT_HOLD_BUTTON_FOR_TACTICAL_MAP","USEROPT_JOYFX"};
 /// В machine.blk игра держит эти настройки отдельно от управления. Без переноса импорт вернул бы значения набора.
 /// Роль мыши там записана степенью двойки (1 2 4 8 16), а в файле управления нужен номер пункта меню
 void FromProfile(Blk g){var o=g==null||g.Kids==null?null:g["OPTIONS_MODE_GAMEPLAY"];if(o==null||o.Kids==null)return;var own=C["params"];
  foreach(var n in InProfile){var b=o[n];if(b==null||b.Kids!=null||own!=null&&own[n]!=null)continue;string v=b.Raw;if(n==Usage||n==NoAim){int i=Array.IndexOf(new[]{"1","2","4","8","16"},v);if(i<0||n==NoAim&&i==1)continue;v=(n==NoAim&&i>1?i-1:i).ToString();}Param(n,b.Type,v);}}
 /// Помощь пилоту и роль мыши связаны: игра при смене одного меняет остальные, здесь те же правила
 public void Role(string changed){Func<string,int,int> num=(k,d)=>{var v=Param(k);return v==null?d:v=="yes"||v=="true"?1:(int)Num(v);};int h=num(Helpers,0),u=num(Usage,1),n=num(NoAim,3);if(n>0)n++;
  if(u!=1){if(changed==NoAim)u=n;else n=u;}
  if(changed==Usage)h=u==1?0:Math.Max(h,1);else if(changed==Instr)h=num(Instr,1)==1?Math.Min(h,1):Math.Max(h,2);else if(changed==Trim)h=num(Trim,1)==1?Math.Min(h,2):3;
  if(h==0)u=1;else if(u==1)u=n;
  Param(Helpers,"i",h.ToString());Param(Usage,"i",u.ToString());Param(NoAim,"i",(n>0?n-1:0).ToString());Param(Instr,"b",h<2?"yes":"no");Param(Trim,"b",h<3?"yes":"no");MouseRole();}
 public static bool IsRole(string p){return p==Usage||p==NoAim||p==Helpers||p==Instr||p==Trim;}
 public string Param(string n){var p=C["params"];var v=p==null?null:p.Str(n);string b;return v??(Base.Params.TryGetValue(n,out b)?b:null);}
 public void Param(string n,string type,string v){C.Open("params").Put(n,type,v);}
 public void ParamReset(string n){var p=C["params"];if(p!=null)p.Drop(n);}
 // ---------- устройства ----------
 public List<Pad> Pads{get{var m=C["deviceMapping"];var l=m==null||m.Kids==null?new List<Pad>():m.Kids.Where(k=>k.Kids!=null).Select(k=>new Pad{Id=k.Str("devId")??"",Name=k.Str("name")??"",Ax=k.Int("axesOffset"),Bt=k.Int("buttonsOffset"),AxN=k.Int("axesCount"),BtN=k.Int("buttonsCount")}).ToList();
   // без списка устройств игра считает номера от нуля: так устроены файлы для геймпада Xbox
   if(l.Count==0)l.Add(new Pad{Id="x360",Name="Xbox 360",AxN=7,BtN=28,Implied=true});return l;}}
 void NextFree(out int ax,out int bt){ax=bt=0;foreach(var p in Pads)if(!p.Implied){ax=Math.Max(ax,p.Ax+p.AxN);bt=Math.Max(bt,p.Bt+p.BtN);}
  foreach(var a in AxisNames)ax=Math.Max(ax,1+(int)AxisNum(a,"axisId"));foreach(var k in OwnIds.Union(Base.Keys.Keys))foreach(var c in Keys(k))foreach(var b in c.Btn)if(b[0]=='j')bt=Math.Max(bt,1+int.Parse(b.Substring(1)));}
 Pad AddPad(string id,string name,int axes,int btn){int ax,bt;NextFree(out ax,out bt);var j=Blk.Block("joystick");j.Put("connected","b","no");j.Put("devId","t","\""+id+"\"");j.Put("axesOffset","i",ax.ToString());j.Put("name","t","\""+name+"\"");j.Put("buttonsOffset","i",bt.ToString());j.Put("buttonsCount","i",btn.ToString());j.Put("axesCount","i",axes.ToString());C.Open("deviceMapping").Kids.Add(j);return Pads.Last();}
 /// Геймпад, на который назначаются кнопки. Если в файле его нет, добавляется Xbox 360: так игра видит DS4Windows
 public Pad Gamepad(bool add){var l=Pads;var p=l.FirstOrDefault(x=>x.Kind=="x360")??l.FirstOrDefault(x=>x.Kind=="ds");return p==null&&add?AddPad("x360","Controller 1",7,28):p;}
 // ---------- готовые действия ----------
 // Windows отдаёт игре оси DualShock 4 в порядке Rz Z Y X Ry Rx: программа выводит крен, тангаж и рыскание на 0, 1 и 4
 static readonly string[][] Fly={new[]{"ailerons","elevator","rudder"},new[]{"helicopter_cyclic_roll","helicopter_cyclic_pitch","helicopter_pedals"}},View={new[]{"camx","camy"},new[]{"helicopter_camx","helicopter_camy"}},Aim={new string[0],new[]{"helicopter_atgm_aim_x","helicopter_atgm_aim_y"}},Power={new[]{"throttle"},new[]{"helicopter_collective","helicopter_climb"}};static readonly int[] GyroAt={0,1,4};
 Pad Gyro{get{return Pads.FirstOrDefault(p=>p.Id==GyroPad);}}
 bool OnGyro(string a){var g=Gyro;int i=(int)AxisNum(a,"axisId");return g!=null&&i>=g.Ax&&i<g.Ax+8;}
 // Порядок осей: Xbox левый ↔ ↕, правый ↔ ↕; DualSense правый ↕ ↔, левый ↕ ↔. У Xbox вверх это плюс, у DualSense минус
 static int StickAxis(Pad p,bool right,bool vert){return p.Ax+(p.Kind=="x360"?(right?2:0)+(vert?1:0):(right?0:2)+(vert?0:1));}
 /// На каком стике ось: 1 правый, 0 левый, -1 ни на каком
 int StickOf(string a){int i=(int)AxisNum(a,"axisId");foreach(var p in Pads)if(i>=0&&(p.Kind=="x360"||p.Kind=="ds")&&i>=p.Ax&&i<p.Ax+4)return(i-p.Ax>1)==(p.Kind=="x360")?1:0;return-1;}
 void Assign(string a,int id,bool inverse,bool relative,double dead,double curve,double mul){string m=Axis(a,"mouseAxisId");AxisReset(a);
  foreach(var x in Attrs)Axis(a,x,x=="axisId"?id.ToString():x=="mouseAxisId"?m:x=="inverse"?(inverse?"yes":"no"):x=="relative"?(relative?"yes":"no"):x=="innerDeadzone"?Num(dead):x=="nonlinearity"?Num(curve):x=="kMul"?Num(mul):x=="relSens"?"0.75":Usual(a,x));}
 /// Что делает гироскоп у самолёта (0) и вертолёта (1): fly полёт, look обзор, пусто ничего
 public string GyroRole(int v){return View[v].Any(OnGyro)?"look":Fly[v].Any(OnGyro)?"fly":"";}
 public void AddGyro(){AddGyro(new GyroUse());}
 /// Клавиши, кнопки и остальная техника не меняются
 public void AddGyro(GyroUse u){var g=Gyro??AddPad(GyroPad,"Wireless Controller",8,18);string[] role={u.Plane,u.Heli},was={GyroRole(0),GyroRole(1)};Func<int,string[]> group=v=>Fly[v].Concat(View[v]).Concat(Aim[v]).ToArray();
  var turned=Enumerable.Range(0,2).SelectMany(group).ToDictionary(x=>x,x=>Axis(x,"inverse"));
  // где были стики, нужно знать до перестановки
  int[] look=new int[2],fly=new int[2];bool[] aim=new bool[2];for(int v=0;v<2;v++){look[v]=StickOf(View[v][0]);fly[v]=StickOf(Fly[v][0]);aim[v]=Aim[v].Any(a=>OnGyro(a)||StickOf(a)>=0);}
  var keep=Enumerable.Range(0,2).Where(v=>role[v]=="").SelectMany(group).Concat(Enumerable.Range(0,2).Where(v=>role[v]=="look"||was[v]=="look").SelectMany(v=>Aim[v])).ToList();foreach(var a in AxisNames.ToList())if(OnGyro(a)&&!keep.Contains(a))Axis(a,"axisId","-1");
  for(int v=0;v<2;v++){bool heavy=Power[v].Any(a=>StickOf(a)==1);
   if(role[v]=="fly"){for(int i=0;i<3;i++){var a=Fly[v][i];AxisReset(a);foreach(var x in Attrs)if(x!="axisId")Axis(a,x,x=="innerDeadzone"?"0":Usual(a,x));Axis(a,"axisId",(g.Ax+GyroAt[i]).ToString());}
    // обзор возвращается на стик, который освободил полёт
    if(was[v]=="look"){var p=Gamepad(true);bool r=fly[v]>=0?fly[v]==1:!heavy,ds=p.Kind=="ds";for(int i=0;i<2;i++){Assign(View[v][i],StickAxis(p,r,i==1),i==1&&ds,true,.02,1,1);if(aim[v])Axis(Aim[v][i],"axisId",StickAxis(p,r,i==1).ToString());}}}
   else if(role[v]=="look"){int[] at={u.Tilt?0:4,1};bool r=look[v]>=0?look[v]==1:fly[v]>=0?fly[v]==1:!heavy;
    for(int i=0;i<2;i++){Assign(View[v][i],g.Ax+at[i],false,u.Drift,u.Drift?.05:0,0,u.Drift?1:i==0?.65:.95);if(aim[v]){Axis(Aim[v][i],"axisId",(g.Ax+at[i]).ToString());}}
    if(u.Sticks){var p=Gamepad(true);bool ds=p.Kind=="ds";Assign(Fly[v][0],StickAxis(p,r,false),false,false,.05,1,1);Assign(Fly[v][1],StickAxis(p,r,true),!ds,false,.05,1,1);
     // рыскание на соседнем стике рядом с тягой: мёртвая зона больше, чтобы тяга его не задевала
     int y=StickAxis(p,!r,false);if(!Power[v].Any(a=>(int)AxisNum(a,"axisId")==y))Assign(Fly[v][2],y,false,false,.15,1,1);}}}
  // инверсия оси в игре переворачивает и клавиши: чтобы W и S работали как раньше, они меняются местами
  foreach(var t in turned)if(Axis(t.Key,"inverse")!=t.Value){string lo=t.Key+"_rangeMin",hi=t.Key+"_rangeMax";var k=Keys(lo).ToList();Keys(lo,Keys(hi).ToList());Keys(hi,k);}
  // без прицеливания мышью мышь только осматривается, иначе она спорит с гироскопом
  Param(NoAim,"i","3");Role(NoAim);}
 public bool HasGyro{get{return GyroRole(0)!=""||GyroRole(1)!="";}}
 /// Игра при выборе роли мыши сама переставляет мышь на рули или на осмотр: в файле нужно то же самое
 public void MouseRole(){int u=(int)Num(Param("USEROPT_MOUSE_USAGE")??"1"),n=(int)Num(Param("USEROPT_MOUSE_USAGE_NO_AIM")??"3");bool joy=u==2||n==1,rel=u==3||n==2,look=u==4||n==3;
  foreach(var a in new[]{"ailerons","elevator","rudder","camx","camy","helicopter_cyclic_roll","helicopter_cyclic_pitch","helicopter_pedals","helicopter_camx","helicopter_camy"}){var m=Axis(a,"mouseAxisId");if(m=="0"||m=="1")Axis(a,"mouseAxisId","-1");}
  Action<string,string> set=(x,y)=>{Axis(x,"mouseAxisId","0");Axis(y,"mouseAxisId","1");};if(joy||rel){set("ailerons","elevator");set("helicopter_cyclic_roll","helicopter_cyclic_pitch");}if(look){set("camx","camy");set("helicopter_camx","helicopter_camy");}
  Param("mouseJoystick","b",joy?"yes":"no");}
 /// Готовая раскладка целиком; звук, графика и цвета остаются из файла игрока
 public void Replace(Controls ready){C=ready.C;Base=ready.Base;BaseName=ready.BaseName;foreach(var k in ready.Set.Kids){Set.Drop(k.Name);Set.Kids.Add(k);}}
 /// Поменять роли левого и правого стика у перечисленных осей
 public int SwapSticks(IEnumerable<string> axes){int n=0;foreach(var a in axes){int i=(int)AxisNum(a,"axisId");foreach(var p in Pads){int[] w=p.Kind=="x360"?new[]{2,3,0,1}:p.Kind=="ds"?new[]{2,3,0,1}:null;int k=i-p.Ax;if(w==null||k<0||k>3)continue;
    // у DualSense порядок 0 правый ↕, 1 правый ↔, 2 левый ↕, 3 левый ↔: пары те же, 0 с 2 и 1 с 3
    Axis(a,"axisId",(p.Ax+w[k]).ToString());n++;break;}}return n;}
}
/// Описание одного действия, оси или настройки
public class Act{
 /// k: кнопка, a: ось, s: настройка
 public char Kind;public string Id,Ru,En,TextRu,TextEn,MaxRu,MaxEn,MinRu,MinEn,Ctl,Sect,GroupRu,GroupEn;
 // настройка: b переключатель, r ползунок, c выбор
 public char Form;public string Param,Mirror,Usual;public double Lo,Hi,Step,Mul=1,K=1,Add;public string Unit="";public string[] OptRu,OptEn;
 void ReadCtl(){var w=Ctl.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).ToList();Form=w[0][0];int n;if(Form=='r'){Lo=Controls.Num(w[1]);Hi=Controls.Num(w[2]);Step=Controls.Num(w[3]);Mul=Controls.Num(w[4]);Unit=w[5]=="x"?"×":w[5];Usual=w[6];n=7;}else{Usual=w[1];n=2;}
  if(w.Count>n&&(w[n].StartsWith("p=")||w[n].StartsWith("P="))){var x=w[n].Substring(2);if(w[n][0]=='P')Param=x;else{int s=x.IndexOf('*');if(s>0){var q=x.Substring(s+1);int plus=q.IndexOf('+');if(plus>0){Add=Controls.Num(q.Substring(plus+1));q=q.Substring(0,plus);}K=Controls.Num(q);x=x.Substring(0,s);}Mirror=x;}n++;}
  if(Form=='c'){var o=string.Join(" ",w.Skip(n)).Split('~');OptRu=o[0].Split(';');OptEn=o[1].Split(';');if(Param==null&&Mirror!=null){Param=Mirror;Mirror=null;}}}
 public string Get(Controls c){if(Param!=null)return Fix(c.Param(Param)??Usual);return Fix(c.Set.Str(Id)??Usual);}
 string Fix(string v){return Form!='b'?v:v=="yes"||v=="true"||v=="1"||v=="on"?"yes":"no";}
 public void Set(Controls c,string v){string t=Form=='b'?"b":Form=='c'?"i":"r";
  if(Param!=null){var p=c.C["params"];var o=p==null?null:p[Param];string ty=o!=null?o.Type:Form=='r'&&Param.StartsWith("USEROPT_")?"i":t;c.Param(Param,ty,ty=="i"&&Form=='b'?(v=="yes"?"1":"0"):ty=="i"?Math.Round(Controls.Num(v)).ToString("0"):v);return;}
  c.Set.Put(Id,t,v);if(Mirror!=null){var p=c.C["params"];var o=p==null?null:p[Mirror];string ty=o!=null?o.Type:Form=='b'?"b":"i";c.Param(Mirror,ty,Form=='b'?ty=="i"?(v=="yes"?"1":"0"):v:Math.Round(Controls.Num(v)*K+Add).ToString("0"));}}
 public bool Own(Controls c){if(Kind=='k')return c.KeysOwn(Id);if(Kind=='a')return c.AxisOwn(Id)||Parts.Any(p=>c.KeysOwn(p));var v=Get(c);return v!=Usual&&(Form=='b'||Math.Abs(Controls.Num(v)-Controls.Num(Usual))>1e-6);}
 public void Reset(Controls c){if(Kind=='k')c.Keys(Id,c.Default(Id).ToList());else if(Kind=='a'){c.AxisReset(Id);foreach(var p in Parts)c.Keys(p,c.Default(p).ToList());}else Set(c,Usual);}
 /// Кнопки, которые относятся к оси: к максимуму, к минимуму, сброс и включение самой оси
 public string[] Parts{get{return Kind=='a'?new[]{Id+"_rangeMax",Id+"_rangeMin",Id+"_rangeSet",Id}:Kind=='k'?new[]{Id}:new string[0];}}
 public string Name(bool ru){return ru?Ru:En;}public string Text(bool ru){return ru?TextRu:TextEn;}public string Group(bool ru){return ru?GroupRu:GroupEn;}
 // ---------- назначение: цвет клавиши на картинке ----------
 static readonly Dictionary<string,char> cats=Cats();
 static Dictionary<string,char> Cats(){var r=new Dictionary<string,char>();Action<char,string> add=(c,s)=>{foreach(var g in s.Split(';'))r[g]=c;};
  add('f',"Weapons;Fire;Defense;Crew controlled guns;Missile launchers;Gunners;Artillery on the map;Damage control;Survival and support");
  add('t',"Point targeting;Radar and sensors;Anti-air radar;Radar and sonar;Map and targets");
  add('m',"Flight;Mechanization;Mechanization and engine;Trims;Manual engine control;Instructor help;Control mode;Movement;Suspension;Mouse as a stick");
  add('v',"Camera and view;Sight and camera;Sight and cameras;Sight and view;View and aiming;Stick aiming;Zoom and mouse;Mouse wheel;Camera;Head tracking;Camera selection;Camera flight;Camera path");
  add('o',"Actions;Drone;Cockpit and other;Aircraft and menus;Menus and actions;Menus and events;Screen;Chat and voice;Gamepad;Decals in the hangar;Vehicle exhibition;Playback;Display");return r;}
 /// f огонь и защита, t цели и датчики, m движение, v обзор, o остальное
 public char Cat{get{char c;if(GroupEn==null||!cats.TryGetValue(GroupEn,out c))return'o';return(c=='f'||c=='v')&&Sect!="replay"&&Aiming.IsMatch(Id)?'t':c;}}
 // захват, лазер и дальномер стоят среди оружия и прицелов, но относятся к целям
 static readonly System.Text.RegularExpressions.Regex Aiming=new System.Text.RegularExpressions.Regex("(?<!B)LOCK|LASER|RANGEFINDER|SCOUT|SENSOR|RADAR|DESIGNATION|TARGETING");
 public bool HasCat{get{return cats.ContainsKey(GroupEn);}}
 // ---------- совпадения ----------
 /// Действует только в ангаре, на карте удара или в открытом списке: с боевыми кнопками не пересекается
 public bool Aside{get{return Id.StartsWith("decal_")||Id.StartsWith("hangar_")||Id.StartsWith("ID_EXPO")||Id.StartsWith("ID_VOICE_MESSAGE_")||Id.Contains("ARTILLERY")&&Sect=="common";}}
 public class Bind{public Act A;public string Part;}
 /// Одно сочетание у нескольких действий. Usual: так задумано в наборе самой игры
 public class Clash{public Combo C;public bool Usual;public List<Bind> Who=new List<Bind>();}
 /// Совпадения раздела: действия раздела между собой и с общими. Общие между собой показываются только в разделе «Общее»
 public static List<Clash> Clashes(Controls c,List<Section> all,string sect){var r=new Dictionary<string,Clash>();var use=all.Where(s=>s.Id==sect||s.Id=="common"&&sect!="other");
  foreach(var a in use.SelectMany(s=>s.Items))foreach(var p in a.Parts)foreach(var k in c.Keys(p)){string id=k.Id+(a.Aside?"|"+a.Sect+a.GroupEn:"");Clash h;if(!r.TryGetValue(id,out h))r[id]=h=new Clash{C=k,Usual=true};h.Who.Add(new Bind{A=a,Part=p});if(!c.Default(p).Any(x=>x.Id==k.Id))h.Usual=false;}
  return r.Values.Where(h=>h.Who.Count>1&&h.Who.Any(w=>w.A.Sect==sect)).ToList();}
 // ---------- все описания ----------
 public class Section{public string Id,Ru,En;public readonly List<Act> Items=new List<Act>();}
 public static List<Section> Read(IEnumerable<string> files){var r=new List<Section>();var all=new Dictionary<string,Act>();var later=new List<KeyValuePair<Act,string>>();Section s=null;string gr="",ge="";
  foreach(var f in files)foreach(var line in f.Split('\n')){var l=line.TrimEnd('\r');if(l=="")continue;var p=l.Split('|');
   if(l[0]=='@'){r.Add(s=new Section{Id=p[0].Substring(1),Ru=p[1],En=p[2]});continue;}if(l[0]=='#'){gr=p[0].Substring(1);ge=p[1];continue;}
   char k=l[0]=='.'?'a':l[0]=='='?'s':'k';var a=new Act{Kind=k,Sect=s.Id,GroupRu=gr,GroupEn=ge};s.Items.Add(a);
   if(p.Length==1){var body=k=='k'?l:l.Substring(1);int e=body.IndexOf('=');a.Id=body.Substring(0,e);later.Add(new KeyValuePair<Act,string>(a,k+body.Substring(e+1).TrimStart('.','=')));}
   else{a.Id=k=='k'?p[0]:p[0].Substring(1);a.Ru=p[1];a.En=p[2];if(k=='a'){var x=p[3].Split('/');var y=p[4].Split('/');a.MaxRu=x[0];a.MinRu=x[1];a.MaxEn=y[0];a.MinEn=y[1];a.TextRu=p[5];a.TextEn=p[6];}else if(k=='s'){a.Ctl=p[3];a.TextRu=p[4];a.TextEn=p[5];}else{a.TextRu=p[3];a.TextEn=p[4];}all[k+a.Id]=a;if(k=='s')a.ReadCtl();}}
  foreach(var x in later){var a=x.Key;var b=all[x.Value];a.Ru=b.Ru;a.En=b.En;a.TextRu=b.TextRu;a.TextEn=b.TextEn;a.MaxRu=b.MaxRu;a.MinRu=b.MinRu;a.MaxEn=b.MaxEn;a.MinEn=b.MinEn;if(b.Ctl!=null){a.Ctl=b.Ctl;a.ReadCtl();a.Mirror=null;}}
  return r;}
}
/// Названия клавиш и кнопок
public static class KeyName{
 /// Клавиатура на картинке: код DirectInput, подпись, место и размер в долях клавиши
 public class K{public int Code;public string Name;public double X,Y,W=1,H=1;}
 public static readonly K[] Board=Make();
 static K[] Make(){var r=new List<K>();Action<double,double,string> row=(x,y,s)=>{foreach(var t in s.Split(' ')){var p=t.Split(':');if(p[0]==""){x+=Controls.Num(p[1]);continue;}var k=new K{Code=int.Parse(p[0]),Name=p[1],X=x,Y=y};if(p.Length>2)k.W=Controls.Num(p[2]);if(p.Length>3)k.H=Controls.Num(p[3]);x+=k.W;r.Add(k);}};
  row(0,0,"1:Esc :1 59:F1 60:F2 61:F3 62:F4 :.5 63:F5 64:F6 65:F7 66:F8 :.5 67:F9 68:F10 87:F11 88:F12 :.25 183:PrtSc 70:ScrLk 197:Pause");
  row(0,1.25,"41:` 2:1 3:2 4:3 5:4 6:5 7:6 8:7 9:8 10:9 11:0 12:- 13:= 14:Backspace:2 :.25 210:Ins 199:Home 201:PgUp :.25 69:Num 181:/ 55:* 74:-");
  row(0,2.25,"15:Tab:1.5 16:Q 17:W 18:E 19:R 20:T 21:Y 22:U 23:I 24:O 25:P 26:[ 27:] 43:\\:1.5 :.25 211:Del 207:End 209:PgDn :.25 71:7 72:8 73:9 78:+:1:2");
  row(0,3.25,"58:Caps:1.75 30:A 31:S 32:D 33:F 34:G 35:H 36:J 37:K 38:L 39:; 40:' 28:Enter:2.25 :3.5 75:4 76:5 77:6");
  row(0,4.25,"42:Shift:2.25 44:Z 45:X 46:C 47:V 48:B 49:N 50:M 51:, 52:. 53:/ 54:Shift:2.75 :1.25 200:↑ :1.25 79:1 80:2 81:3 156:Ent:1:2");
  row(0,5.25,"29:Ctrl:1.25 219:Win:1.25 56:Alt:1.25 57:Space:6.25 184:Alt:1.25 220:Win:1.25 221:Menu:1.25 157:Ctrl:1.25 :.25 203:← 208:↓ 205:→ :.25 82:0:2 83:.");return r.ToArray();}
 static readonly Dictionary<int,string> full=new Dictionary<int,string>{{42,"L Shift"},{54,"R Shift"},{29,"L Ctrl"},{157,"R Ctrl"},{56,"L Alt"},{184,"R Alt"},{219,"L Win"},{220,"R Win"},{86,"\\ (102)"},{69,"Num Lock"},{70,"Scroll Lock"},{183,"Print Screen"},{58,"Caps Lock"}};
 public static string Key(int c,bool ru){string s;if(full.TryGetValue(c,out s))return s;if(c==200||c==203||c==205||c==208)return(ru?"Стрелка ":"Arrow ")+(c==200?"↑":c==203?"←":c==205?"→":"↓");if(c==57)return ru?"Пробел":"Space";var k=Board.FirstOrDefault(x=>x.Code==c);if(k==null)return(ru?"Клавиша ":"Key ")+c;return k.X>18.4&&k.Y>1?"Num "+k.Name:k.Name;}
 static readonly string[] mr={"Левая кнопка мыши","Правая кнопка мыши","Колесо (нажать)","Боковая мыши: назад","Боковая мыши: вперёд","Колесо вверх","Колесо вниз"},me={"Left mouse button","Right mouse button","Wheel press","Mouse side: back","Mouse side: forward","Wheel up","Wheel down"},
  sr={"ЛКМ","ПКМ","Колесо","Мышь назад","Мышь вперёд","Колесо ↑","Колесо ↓"},se={"LMB","RMB","Wheel","Mouse back","Mouse fwd","Wheel ↑","Wheel ↓"};
 public static string Mouse(int i,bool ru,bool brief=false){return i<7?(brief?ru?sr:se:ru?mr:me)[i]:(ru?"Кнопка мыши ":"Mouse button ")+(i+1);}
 // порядок кнопок в игре: у Xbox 28 номеров, у DualShock и DualSense напрямую 18
 static readonly string[] X={"DU","DD","DL","DR","Options","Share","L3","R3","L1","R1","","","Cross","Circle","Square","Triangle","L2","R2","L→","L←","L↑","L↓","R→","R←","R↑","R↓","L3","R3"},D={"Square","Cross","Circle","Triangle","L1","R1","L2","R2","Share","Options","L3","R3","PS","TouchClick","D1","D2","D3","D4"};
 public static string Sem(Pad p,int i){var t=p.Kind=="x360"?X:p.Kind=="ds"?D:null;return t!=null&&i>=0&&i<t.Length?t[i]:"";}
 /// Номер кнопки геймпада в файле, -1: у этого устройства такой нет
 public static int Code(Pad p,string sem){var t=p.Kind=="x360"?X:p.Kind=="ds"?D:new string[0];int i=Array.IndexOf(t,sem);return i<0?-1:p.Bt+i;}
 public static string Nice(string sem,bool ru){switch(sem){case"DU":return ru?"Крестовина ↑":"D-pad ↑";case"DD":return ru?"Крестовина ↓":"D-pad ↓";case"DL":return ru?"Крестовина ←":"D-pad ←";case"DR":return ru?"Крестовина →":"D-pad →";case"Cross":return"✕";case"Circle":return"○";case"Square":return"□";case"Triangle":return"△";case"Share":return"Create";case"TouchClick":return ru?"Тачпад":"Touchpad";}
  if(sem.Length==2&&(sem[1]=='→'||sem[1]=='←'||sem[1]=='↑'||sem[1]=='↓'))return(sem[0]=='L'?ru?"Левый стик ":"Left stick ":ru?"Правый стик ":"Right stick ")+sem[1];if(sem.Length==2&&sem[0]=='D')return(ru?"Крестовина ":"D-pad ")+sem[1];return sem;}
 public static string Of(string b,List<Pad> pads,bool ru){int i=int.Parse(b.Substring(1));if(b[0]=='k')return Key(i,ru);if(b[0]=='m')return Mouse(i,ru,true);
  var p=pads.FirstOrDefault(x=>i>=x.Bt&&i<x.Bt+Math.Max(1,x.BtN));if(p==null)return(ru?"Джойстик ":"Joystick ")+(i+1);var s=Sem(p,i-p.Bt);return s!=""?Nice(s,ru):(p.Kind=="gyro"?"DualShock 4":p.Name)+" "+(i-p.Bt+1);}
 public static string Of(Combo c,List<Pad> pads,bool ru){return string.Join(" + ",c.Btn.OrderBy(Order).Select(b=>Of(b,pads,ru)));}
 /// Сначала Ctrl, Shift и Alt, затем остальное
 static int Order(string b){return b=="k29"||b=="k157"?0:b=="k42"||b=="k54"?1:b=="k56"||b=="k184"?2:3;}
 static readonly string[] XA={"L↔","L↕","R↔","R↕","L2","R2","L2R2"},DA={"R↕","R↔","L↕","L↔","R2","L2","D↔","D↕"};
 public static string AxisSem(Pad p,int i){var t=p.Kind=="x360"?XA:p.Kind=="ds"||p.Kind=="gyro"?DA:null;return t!=null&&i>=0&&i<t.Length?t[i]:"";}
 public static string Axis(Pad p,int i,bool ru){if(p.Kind=="gyro"){if(i==0)return ru?"Гироскоп: наклон вбок":"Gyro: tilt sideways";if(i==1)return ru?"Гироскоп: наклон вперёд и назад":"Gyro: tilt forward and back";if(i==4)return ru?"Гироскоп: поворот":"Gyro: turn";}
  var s=AxisSem(p,i);switch(s){case"L↔":return ru?"Левый стик ↔":"Left stick ↔";case"L↕":return ru?"Левый стик ↕":"Left stick ↕";case"R↔":return ru?"Правый стик ↔":"Right stick ↔";case"R↕":return ru?"Правый стик ↕":"Right stick ↕";case"L2":return ru?"Курок L2":"L2 trigger";case"R2":return ru?"Курок R2":"R2 trigger";case"L2R2":return ru?"Оба курка":"Both triggers";case"D↔":return ru?"Крестовина ↔":"D-pad ↔";case"D↕":return ru?"Крестовина ↕":"D-pad ↕";}return(ru?"Ось ":"Axis ")+(i+1);}
 public static string Axis(int id,List<Pad> pads,bool ru){if(id<0)return ru?"нет":"none";var p=pads.FirstOrDefault(x=>id>=x.Ax&&id<x.Ax+Math.Max(1,x.AxN));return p==null?(ru?"Ось джойстика ":"Joystick axis ")+(id+1):Axis(p,id-p.Ax,ru);}
}
}
