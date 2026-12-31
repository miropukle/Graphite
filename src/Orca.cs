// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Drawing;
using System.ComponentModel;
using System.Windows.Forms;
using System.Threading;
using System.Globalization;
using System.Web.Script.Serialization;
using System.Runtime.InteropServices;
partial class Deck<Slot>{
 public static partial class Orca{
 static Orca(){}
 [TypeConverter(typeof(UiChoice))] public enum Act{Кнопка,Уровень,SpeedMaster,RateMaster,Learn,Макрос,Команда,КнопкиНазад,КнопкиВперёд,ФейдерыНазад,ФейдерыВперёд,Отключено,ЭнкодерMA,Диммер,КлавишаMA,КлавишаOnPC,АтрибутMA,ЭнкодерExec}
 [TypeConverter(typeof(UiChoice))] public enum Feel{Фиксировано,Velocity,Aftertouch,Velocity_AT}
 [TypeConverter(typeof(UiChoice))] public enum EndMode{Вернуть,Ноль,Оставить}
 public class Map{
 [RefreshProperties(RefreshProperties.All),UiGroup("1. Назначение","1. Assignment"),UiName("Действие","Action")] public Act Action{get;set;}
 [UiGroup("1. Назначение","1. Assignment"),UiName("Подпись","Label")] public string Label{get;set;}
 [UiGroup("1. Назначение","1. Assignment"),UiName("Номер","Number")] public int Num{get;set;}
 [UiGroup("1. Назначение","1. Assignment"),UiName("Страница","Page"),UiHelp("0 — следовать странице Orca. Для кнопок 101–190 используется страница кнопок.","0 follows Orca. Buttons 101–190 use the button page.")] public int Page{get;set;}
 [UiGroup("1. Назначение","1. Assignment"),UiName("Клавиша B","Button B")] public int Key{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("Пэд","Pad"),UiHelp("Для уровня, мастера или шаблона команды. Velocity_AT — удар, затем давление.","For levels, masters or templates. Velocity_AT combines strike and pressure.")] public Feel Touch{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("При отпускании","On release"),UiHelp("Вернуть — для уровня Exec. Для мастера и команды используй Ноль или Оставить.","Return restores Exec level. For masters and commands choose Zero or Hold.")] public EndMode End{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("Минимум","Minimum")]public int Min{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("Максимум","Maximum")]public int Max{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("Кривая","Curve"),UiHelp("1 — линейная, 2 — точнее внизу, 0,5 — быстрый старт.","1 is linear, 2 gives finer control at the bottom, 0.5 rises faster.")]public double Curve{get;set;}
 [UiGroup("2. Динамика","2. Dynamics"),UiName("Подхват","Pickup"),UiHelp("Ждать пересечения уровня MA для ручек и фейдеров, назначенных на уровень Exec.","Wait until the knob or fader crosses the current MA executor level.")]public bool Pickup{get;set;}
 [TypeConverter(typeof(ShortcutConverter)),UiGroup("3. Команда","3. Command"),UiName("При нажатии","On press"),UiHelp("{v} — масштабированное значение, {raw} — 0–127. КлавишаOnPC — выбери из списка, в onPC включи shortcuts. КлавишаMA — Web Remote. Для Команды на ручке нужен шаблон.","{v} is scaled, {raw} is 0–127. For onPC keys choose a shortcut and enable shortcuts in onPC. MA keys use Web Remote. Knob commands need a template.")]public string Cmd{get;set;}
 [UiGroup("3. Команда","3. Command"),UiName("При отпускании","On release")]public string Up{get;set;}
 [UiGroup("4. Энкодеры MA","4. MA encoders"),UiName("Относительно","Relative"),UiHelp("Для всех действий энкодеров MA. False — абсолютное значение от минимума до максимума.","For all MA encoder actions. False uses absolute values between the limits.")]public bool Relative{get;set;}
 [UiGroup("4. Энкодеры MA","4. MA encoders"),UiName("Шаг","Step"),UiHelp("Базовый шаг 0,01–25 при ×1. Множитель сверху действует сразу. Итоговый шаг ограничен 25.","Base step 0.01–25 at ×1. The top multiplier applies immediately. Maximum step is 25.")]public double Step{get;set;}
 [UiGroup("4. Энкодеры MA","4. MA encoders"),UiName("Инверсия","Invert")]public bool Reverse{get;set;}
 [UiGroup("4. Энкодеры MA","4. MA encoders"),UiName("Атрибут","Attribute"),UiHelp("Для действия АтрибутMA укажи имя, например Zoom.","For MA attribute, enter a name such as Zoom.")] public string AttributeName{get;set;}
 [UiGroup("5. Ускорение","5. Acceleration"),UiName("Включено","Enabled"),UiHelp("Ускорение этой ручки при включённом АВТО.","Accelerate this knob when Auto is on.")] public bool Accel{get;set;}
 [UiGroup("5. Ускорение","5. Acceleration"),UiName("Начало, шаг/с","Start, steps/s"),UiHelp("До этой скорости действует обычный шаг.","Normal step up to this speed.")] public int Slow{get;set;}
 [UiGroup("5. Ускорение","5. Acceleration"),UiName("Максимум, шаг/с","Max, steps/s"),UiHelp("С этой скорости применяется полный разгон.","Full acceleration from this speed.")] public int Fast{get;set;}
 [UiGroup("5. Ускорение","5. Acceleration"),UiName("Множитель","Multiplier"),UiHelp("Во сколько раз увеличится шаг на высокой скорости, от 1 до 20.","Step multiplier at high speed, from 1 to 20.")] public double Boost{get;set;}
 public bool Wheel(){return Action==Act.ЭнкодерMA||Action==Act.Диммер||Action==Act.АтрибутMA||Action==Act.ЭнкодерExec;}
 public Map(){AttributeName="Zoom";Accel=true;Slow=9;Fast=32;Boost=4;Step=1;Relative=true;Num=Key=1;Max=100;Curve=1;Pickup=true;Label=Cmd=Up="";End=EndMode.Оставить;}
 public Map Copy(){return (Map)MemberwiseClone();}
 public bool Analog(){return Action==Act.Уровень||Action==Act.SpeedMaster||Action==Act.RateMaster||Action==Act.Команда&&Valid(Cmd);}
 public void Validate(int i){
 if(Cmd==null||Label==null||Up==null||Num<1||Num>99999||Page<0||Page>9999||Key<1||Key>3||Min<((Action==Act.Команда||Action==Act.АтрибутMA||Action==Act.ЭнкодерMA)?-9999:0)||Max<Min||Max>9999||!(Curve>=.1&&Curve<=5)||!Enum.IsDefined(typeof(Act),Action)||!Enum.IsDefined(typeof(Feel),Touch)||!Enum.IsDefined(typeof(EndMode),End))throw new Exception(Lang.T("Проверь номер, страницу, границы и кривую (0,1–5).","Check number, page, limits and curve (0.1–5)."));
 if(Action==Act.Кнопка&&(Num>190||Num>90&&(Num<101||Key!=1))||Action==Act.Уровень&&(Num>90||Max>100))throw new Exception(Lang.T("Уровни 1–90, диапазон 0–100. Кнопки 1–90 или 101–190 (B1).","Levels 1–90, range 0–100. Buttons 1–90 or 101–190 (B1)."));
 if((Action==Act.SpeedMaster||Action==Act.RateMaster||Action==Act.Learn)&&Num>15)throw new Exception(Lang.T("Мастер 1–15","Master 1–15"));
 if(Action==Act.Команда&&String.IsNullOrWhiteSpace(Cmd))throw new Exception(Lang.T("Укажи команду.","Enter a command."));
 if(Action==Act.АтрибутMA&&!System.Text.RegularExpressions.Regex.IsMatch(AttributeName??"","^[A-Za-z0-9_]+$"))throw new Exception(Lang.T("Укажи имя атрибута MA, например Zoom.","Enter an MA attribute name, e.g. Zoom."));
 if(Action==Act.ЭнкодерExec&&(Num>90||Max>100))throw new Exception(Lang.T("Энкодер Exec 1–90, диапазон 0–100.","Exec encoder 1–90, range 0–100."));
 if(Wheel()&&(Slow<1||Fast<=Slow||Fast>500||!(Boost>=1&&Boost<=20)))throw new Exception(Lang.T("Ускорение: 1 ≤ начало < максимум ≤ 500 шаг/с. Множитель 1–20.","Acceleration requires 1 ≤ start < max ≤ 500 steps/s. Multiplier 1–20."));
 if(Wheel()&&(i>=8||Action==Act.ЭнкодерMA&&Num>4||!(Step>=.01&&Step<=25)||Math.Round(Step,2)!=Step))throw new Exception(Lang.T("Выбери R1–R8, номер энкодера 1–4 и шаг 0,01–25 с точностью до сотых.","Choose R1–R8, MA encoder 1–4 and a step of 0.01–25 with up to two decimals."));
 if(Action==Act.КлавишаOnPC){if(i<16)throw new Exception(Lang.T("Выбери кнопку","Choose a button"));KeysFor(Cmd.Trim().ToUpperInvariant());}
 if(Action==Act.КлавишаMA&&(i<16||!System.Text.RegularExpressions.Regex.IsMatch(Cmd.Trim(),"^[A-Za-z0-9_]+$")))throw new Exception(Lang.T("Укажи одно имя клавиши MA в поле «При нажатии», например STORE.","Enter one MA key name in On press, e.g. STORE."));
 if(i<16&&!Wheel()&&!Analog()&&Action!=Act.Отключено)throw new Exception(Lang.T("Для регулятора выбери уровень, мастер или команду с {v} либо {raw}.","Choose a level, master or command with {v} or {raw}."));
 if(i>=16&&Analog()&&End==EndMode.Вернуть&&Action!=Act.Уровень)throw new Exception(Lang.T("Возврат доступен только для уровня Exec.","Return is available only for Exec level."));
 if(i>=64&&Analog()&&End!=EndMode.Оставить)throw new Exception(Lang.T("У боковой кнопки нет отпускания. Выбери Оставить.","Side buttons have no release event. Choose Hold."));
 }
 }

 // Internal indices across mapO, holds, levels and fb:
 //   0..7 knobs, 8..15 faders, 16..63 pads, 64..69 transport keys.
 // cc packs knobs, faders and transport keys consecutively. Pads use
 // notes instead. Only the six observed transport CCs are mapped.
 static int[] cc={7,74,71,76,77,93,73,75,114,18,19,16,17,91,79,72,2,4,5,6,1,3};
 static string[] side={"▶","▶▶","◀◀","●","■","⟳"};

 // The UI counts rows from the top. Each hardware half is four pads
 // wide, with the right half 32 notes higher. Top left = 64, bottom
 // left = 44, bottom right = 79. Do not treat this as a linear 8x6 map.
 static int Note(int i){int p=i-16;return 64-p/8*4+p%4+(p%8>=4?32:0);}
 static string Id(int i){return i<8?"R"+(i+1):i<16?"F"+(i-7):i<64?"P"+(i-15):side[i-64];}
 static Map[] Default(){
 var a=new Map[70];
 for(int j=0;j<8;j++){
 a[j]=j<4?new Map{Action=Act.ЭнкодерMA,Num=j+1}:j==7?new Map{Action=Act.Диммер,Boost=2}:j==6?new Map{Action=Act.АтрибутMA}:new Map{Action=Act.ЭнкодерExec,Num=32+j-4,Boost=2};
 a[j+8]=new Map{Action=Act.Уровень,Num=16+j};
 a[j+16]=new Map{Action=Act.Кнопка,Num=171+j};
 a[j+24]=new Map{Action=Act.Кнопка,Num=181+j};
 a[j+32]=new Map{Action=Act.Learn,Num=j+1};
 a[j+40]=new Map{Action=Act.Кнопка,Num=16+j,Key=2};
 a[j+48]=new Map{Action=Act.Кнопка,Num=16+j,Key=1};
 a[j+56]=new Map{Action=Act.Уровень,Num=24+j,Touch=Feel.Velocity_AT,End=EndMode.Вернуть};
 }
 a[64]=new Map{Action=Act.Кнопка,Num=16,Key=1};a[65]=new Map{Action=Act.КнопкиВперёд};a[66]=new Map{Action=Act.КнопкиНазад};
 a[67]=new Map{Action=Act.ФейдерыВперёд};a[68]=new Map{Action=Act.ФейдерыНазад};a[69]=new Map{Action=Act.Learn,Num=1};
 return a;}
 static volatile Map[] mapO=Default();
 static string fileO=Path.Combine(root,"ORCA.json");

 // An explicit page pins an assignment. Page zero follows Orca's own
 // button page for Exec 101..190 or its fader page for Exec 1..90.
 static int Page(Map b){return b.Page!=0?b.Page:b.Num>100?Buttons:Sliders;}
 static bool Exec(Map b){return b.Action==Act.Кнопка||b.Action==Act.Уровень||b.Action==Act.ЭнкодерExec;}
 public static int CountFaders(){return mapO.Where(b=>Exec(b)&&b.Num<=90&&Page(b)==fp).Select(b=>b.Num).DefaultIfEmpty(0).Max();}

 // Share the primary MA playback snapshot when possible. Request
 // other (page, executor type) pairs through the same Web Remote
 // session. Missing feedback must stay unknown until a poll succeeds.
 public static void Pages(HashSet<int> pages){foreach(var b in mapO)if(Exec(b)&&Page(b)!=(b.Num>100?bp:fp))pages.Add(PageKey(Page(b),b.Num>100));}
 static Item Info(Map b){
 if(!Exec(b))return null;
 Item[] a;if(Page(b)==(b.Num>100?bp:fp)){if((b.Num>100?lastBP:synced)!=Page(b))return null;a=items;}
 else if(!extra.TryGetValue(PageKey(Page(b),b.Num>100),out a))return null;
 return a[b.Num-1];}
 static int lastBP=-1;
 static volatile Item[] fb=new Item[70];
 static volatile string port=Lang.T("Поиск ORCA…","Looking for ORCA…"),msg=Lang.T("Нажми пэд или сдвинь фейдер","Press a pad or move a fader");
 static int lastSession=-1;
 static HashSet<int> observed=new HashSet<int>();
 static void Diagnostic(int i,int mode,int v){
 if(live)return;
 if(lastSession!=connectionId){observed.Clear();lastSession=connectionId;TraceMidi("ORCA TEST / MA feedback "+fb.Count(x=>x!=null&&x.valid)+" levels / "+fb.Count(x=>x!=null&&x.used)+" assigned / B "+Buttons+" F "+Sliders);}
 if(observed.Add(mode*100+i))TraceMidi("ORCA TEST "+Id(i)+" MIDI "+mode+" value "+v);}
 static volatile int latestId=-1;
 static int[] levels=Enumerable.Repeat(-1,70).ToArray();
 static long[] when=new long[70],wrote=new long[70];
 static bool[] down=new bool[70],picked=new bool[70];
 static int[] saved=new int[70],pendingV=Enumerable.Repeat(-1,70).ToArray(),lastV=Enumerable.Repeat(-1,70).ToArray();
 static Map[] holds=new Map[70];
 static int epoch;
 struct MidiSample {public int Epoch,Raw;public long At;}
 static ConcurrentQueue<MidiSample> inputQ=new ConcurrentQueue<MidiSample>();
 static IntPtr handle;

 // WinMM callback: 964 = MIM_LONGDATA (SysEx header), 963 = MIM_DATA
 // (packed short message). SysEx replies are needed even before MA login
 // and during shutdown. Time-stamp short messages at receipt so a slow
 // network poll does not turn a steady rotation into a burst.
 static Callback callback=delegate(IntPtr h,int m,IntPtr u,IntPtr d,IntPtr t){
 if(m==964&&h==handle){rx.Enqueue(d);signal.Set();return;}
 if(m==963&&h==handle&&connected){inputQ.Enqueue(new MidiSample{Epoch=Volatile.Read(ref epoch),Raw=(int)d.ToInt64(),At=mono.ElapsedMilliseconds});wake.Set();}};
 static volatile bool lost;
 static Thread midiThread;
 static int FindOrca(){
 IntPtr buf=Marshal.AllocHGlobal(128);try{
 for(int i=0;i<midiInGetNumDevs();i++)if(midiInGetDevCapsW(i,buf,76)==0&&Marshal.PtrToStringUni(IntPtr.Add(buf,8))=="ORCA PAD 48")return i;
 return -1;}finally{Marshal.FreeHGlobal(buf);}}

 // Restore must run before stopping input: it uses the same RX buffers
 // to verify preset fields and read back the original counter values.
 static void ClosePort(){var h=handle;if(h!=IntPtr.Zero)Restore();handle=IntPtr.Zero;if(h!=IntPtr.Zero){midiInStop(h);DisposeRx(h);midiInClose(h);lost=true;wake.Set();}}
 static void Listen(){
 try{while(!done){
 try{int i=FindOrca(),actual;
 if(handle!=IntPtr.Zero&&(i<0||midiInGetID(handle,out actual)!=0||i!=actual))ClosePort();
 if(i<0)port=Lang.T("Нет ORCA • жду USB","No ORCA • waiting for USB");
 else if(handle==IntPtr.Zero){
 IntPtr h;Check(midiInOpen(out h,i,callback,IntPtr.Zero,196608),"ORCA IN");handle=h;Prepare();Check(midiInStart(h),"Start");port="ORCA PAD 48   •   IN "+i;TraceMidi(port);}if(handle!=IntPtr.Zero)Hardware();
 }catch(Exception e){ClosePort();port=e.Message;}
 if(!done)centerWake.WaitOne(350);
 }}finally{ClosePort();}}
 public static void FeedbackNow(){
 lastBP=bp;var m=mapO;var data=new Item[70];for(int i=0;i<70;i++){
 var b=m[i];var x=data[i]=Info(b);
 if(i<16&&picked[i]&&x!=null&&x.valid&&mono.ElapsedMilliseconds-wrote[i]>550&&Math.Abs(x.level-ScaledO(b,levels[i])/100.0)>.024){picked[i]=false;lastV[i]=-1;}
 }fb=data;}

 // Apply the response curve to the normalized MIDI position, then
 // interpolate in target units. Limits can both be negative. Commands
 // can also request the unscaled input through the {raw} placeholder.
 static double ScaledO(Map b,int v){return b.Min+(b.Max-b.Min)*Math.Pow(Math.Max(0,v)/127.0,b.Curve);}
 static void TextCmd(string s){if(!String.IsNullOrWhiteSpace(s))Send(new{command=s,session,requestType="command",maxRequests=0});}
 static void WriteValue(Map b,int v){
 double f=ScaledO(b,v);
 if(b.Action==Act.Уровень){Send(new{requestType="playbacks_userInput",execIndex=b.Num-1,pageIndex=Page(b)-1,faderValue=f/100,type=1,session,maxRequests=0});return;}
 var value=f.ToString("0.##",CultureInfo.InvariantCulture);
 if(b.Action==Act.Команда)TextCmd(b.Cmd.Replace("{v}",value).Replace("{raw}",v.ToString()));
 else TextCmd("SpecialMaster "+(b.Action==Act.SpeedMaster?"3.":"4.")+b.Num+" At "+value);}
 // Accumulate hundredths at input time so a speed change never rescales pending motion.
 static int[] delta=new int[8];
 static volatile int multiplier=1;
 static readonly int[] speeds={1,2,3,5,10};
 static int Step100(Map b){return Math.Min(2500,(int)Math.Round(b.Step*100)*multiplier);}
 static volatile bool autoSpeed=true;
 static int[] shownStep=new int[8],direction=new int[8];
 static long[] lastTick=new long[8],lastExec=new long[8];
 static double[] rate=new double[8],targetLevel=new double[8];

 // Estimate steps per second from the magnitude of the signed CC
 // delta. Reversals and pauses of 300 ms or more start at base speed.
 // Smooth fast samples, then use smoothstep between Slow and Fast.
 // The return value is hundredths per step, capped at 25.00.
 static int DynamicStep(int i,Map b,int d,long now){
 long dt=now-lastTick[i];int sign=Math.Sign(d);
 if(!autoSpeed||!b.Accel||direction[i]!=sign||dt>=300||dt<0)rate[i]=0;
 else{
 double sample=Math.Min(b.Fast,1000.0*Math.Abs(d)/Math.Max(1L,dt));
 rate[i]=sample<=b.Slow?sample:rate[i]*.45+sample*.55;}
 lastTick[i]=now;direction[i]=sign;
 double t=Math.Max(0,Math.Min(1,(rate[i]-b.Slow)/(b.Fast-b.Slow)));
 return shownStep[i]=Math.Min(2500,(int)Math.Round(Step100(b)*(1+(b.Boost-1)*t*t*(3-2*t))));}

 // A small burst can outpace MA feedback. For 350 ms build on the
 // last target rather than applying every delta to the same stale
 // level. One hundredth of a percent is 1/10000 in playback units.
 static void RelativeExec(int i,Map b,int amount,long time){
 var current=Info(b);
 if(!Ok(current)){lastExec[i]=0;msg=Id(i)+Lang.T(" • нет уровня MA"," • no MA level");return;}
 double start=lastExec[i]!=0&&time-lastExec[i]<350?targetLevel[i]:current.level;
 double f=b.Relative?Math.Max(b.Min/100.0,Math.Min(b.Max/100.0,start+amount/10000.0)):ScaledO(b,b.Reverse?127-amount:amount)/100.0;
 targetLevel[i]=f;lastExec[i]=time;
 Send(new{requestType="playbacks_userInput",execIndex=b.Num-1,pageIndex=Page(b)-1,faderValue=f,type=1,session,maxRequests=0});}
 static Map[] lastMap=new Map[8];

 // MA command syntax distinguishes a relative "At - 5" from an
 // absolute "At -5". Format numbers independently of the UI locale.
 // $feature is evaluated by MA when the command reaches the console.
 static string WheelCmd(Map b,int v){
 string target=b.Action==Act.Диммер?"":b.Action==Act.АтрибутMA?"Attribute \""+b.AttributeName+"\" ":b.Action==Act.ЭнкодерExec?"Exec "+Page(b)+"."+b.Num+" ":"Feature $feature."+b.Num+" ";
 double value=b.Relative?Math.Abs(v)/100.0:ScaledO(b,b.Reverse?127-v:v);
 return target+"At "+(b.Relative?(v<0?"- ":"+ "):"")+value.ToString("0.##",CultureInfo.InvariantCulture);}
 static void Button(Map b,bool on){
 if(b.Action==Act.КлавишаOnPC){if(on)LocalKey(b.Cmd.Trim().ToUpperInvariant());return;}
 if(b.Action==Act.КлавишаMA){Send(new{requestType="keyname",keyname=b.Cmd.Trim().ToUpperInvariant(),value=on?1:0,session,maxRequests=0});return;}
 if(b.Action==Act.Кнопка){Dispatch(new Binding{type=Kind.Executor,page=Page(b),num=b.Num,key=b.Key},on);return;}
 if(!on){if(b.Action==Act.Команда)TextCmd(b.Up);return;}
 switch(b.Action){
 case Act.Learn:TextCmd("Learn SpecialMaster 3."+b.Num);break;
 case Act.Макрос:TextCmd("Go Macro "+b.Num);break;
 case Act.Команда:TextCmd(b.Cmd);break;
 case Act.КнопкиВперёд:case Act.КнопкиНазад:ChangeOrca(Math.Max(1,Math.Min(9999,Buttons+(b.Action==Act.КнопкиВперёд?1:-1))),Sliders);break;
 case Act.ФейдерыВперёд:case Act.ФейдерыНазад:ChangeOrca(Buttons,Math.Max(1,Math.Min(9999,Sliders+(b.Action==Act.ФейдерыВперёд?1:-1))));break;
 }}

 // Use the assignment captured at press time. In Hold mode flush
 // any pending level before release. Restore uses the saved normalized
 // level in units of 1/100000, not a MIDI velocity.
 static void Up(int i){
 var b=holds[i];holds[i]=null;down[i]=false;
 if(b==null)return;
 if(!b.Analog()){Button(b,false);return;}
 if(b.End==EndMode.Оставить&&pendingV[i]>=0)WriteValue(b,pendingV[i]);
 pendingV[i]=-1;lastV[i]=-1;
 if(b.End==EndMode.Вернуть)Send(new{requestType="playbacks_userInput",execIndex=b.Num-1,pageIndex=Page(b)-1,faderValue=saved[i]/100000.0,type=1,session,maxRequests=0});
 if(b.End==EndMode.Ноль){var z=b.Copy();z.Min=0;WriteValue(z,0);}
 if(b.Action==Act.Команда)TextCmd(b.Up);}

 // Changing mode or page invalidates queued input. Advance epoch
 // before draining so late samples from a previous state can be
 // recognized. With send=true finish outstanding actions first.
 public static void Reset(bool send){
 Array.Clear(lastExec,0,8);Array.Clear(direction,0,8);Array.Clear(shownStep,0,8);Array.Clear(delta,0,8);Array.Clear(lastMap,0,8);Interlocked.Increment(ref epoch);
 for(int i=0;i<70;i++){if(send)Up(i);holds[i]=null;down[i]=picked[i]=false;levels[i]=pendingV[i]=lastV[i]=-1;}
 MidiSample v;while(inputQ.TryDequeue(out v)){}lastBP=-1;}
 static bool Ok(Item x){return x!=null&&x.valid&&x.level>=0&&x.level<=1;}

 // For relative knobs, Baseline accounts for the discontinuity caused
 // by SysEx recentering (Center.cs). Absolute controls bypass it.
 // The first sample after a mapping change establishes a reference.
 // Page actions remain usable in TEST; show output requires LIVE.
 static void Event(int i,int v,int mode,long time){
 var b=mapO[i];int old=levels[i];levels[i]=v;when[i]=time;latestId=i;Diagnostic(i,mode,v);
 msg=Id(i)+"  •  "+(mode==160?"Poly AT":mode==208?"Channel AT":mode==128?"Off":i>=16&&i<64?"Velocity":"CC")+"  "+v;
 if(mode==128){Up(i);return;}
 if(i<16){
 if(b.Wheel()){
 if(lastMap[i]!=b){old=-1;lastMap[i]=b;delta[i]=0;direction[i]=shownStep[i]=0;lastExec[i]=0;}
 if(b.Relative)old=Baseline(i,old,v);
 int step=b.Relative?(v-old)*(b.Reverse?-1:1):v;
 if(b.Relative&&(old<0||step==0)){msg+=Lang.T("   •   старт","   •   start");return;}
 if(b.Relative)step*=DynamicStep(i,b,step,time);
 msg+="   →   "+WheelCmd(b,step);
 if(b.Relative&&(v<=20||v>=108))msg+=Lang.T("   •   центр","   •   center");
 if(live){if(b.Relative)delta[i]+=step;else pendingV[i]=v;}
 else TraceMidi("TEST "+msg);
 return;}
 if(i>=8&&b.Analog())msg+="   →   "+(b.Action==Act.Команда?StripEditor.Caption(b.Cmd):NameOf(b))+"   "+ScaledO(b,v).ToString("0.##");
 if(!live||!b.Analog())return;
 if(b.Pickup&&b.Action==Act.Уровень&&!picked[i]){
 var x=Info(b);if(!Ok(x)){msg+=Lang.T("   нет уровня MA","   no MA level");return;}
 double goal=Math.Max(b.Min,Math.Min(b.Max,100*x.level));double d=ScaledO(b,v)-goal;
 if(Math.Abs(d)>.65&&(old<0||(ScaledO(b,old)-goal)*d>0)){msg+=d>0?Lang.T("   ↓ подхват","   ↓ pickup"):Lang.T("   ↑ подхват","   ↑ pickup");return;}picked[i]=true;}
 pendingV[i]=v;return;}
 if(mode==160||mode==208){if(holds[i]!=null&&b.Analog()&&(b.Touch==Feel.Aftertouch||b.Touch==Feel.Velocity_AT))pendingV[i]=v;return;}
 if(b.Action==Act.КлавишаMA&&mode==176&&v==0)return;
 if(b.Action==Act.КлавишаMA||b.Action==Act.КлавишаOnPC){msg+="   →   "+b.Cmd.ToUpperInvariant()+" ↓↑";if(!live)TraceMidi("TEST "+msg);}
 if(down[i])Up(i);down[i]=i<64;
 if(b.Action==Act.КнопкиВперёд||b.Action==Act.КнопкиНазад||b.Action==Act.ФейдерыВперёд||b.Action==Act.ФейдерыНазад){Button(b,true);return;}
 if(!live||b.Action==Act.Отключено)return;
 b=b.Copy();b.Page=Page(b);
 if(!b.Analog()){
 if(i<64&&b.Action!=Act.КнопкиВперёд&&b.Action!=Act.КнопкиНазад&&b.Action!=Act.ФейдерыВперёд&&b.Action!=Act.ФейдерыНазад)holds[i]=b;
 Button(b,true);if(i>=64)Button(b,false);return;}
 if(b.End==EndMode.Вернуть){
 if(holds.Any(o=>o!=null&&o.Action==Act.Уровень&&o.Num==b.Num&&o.Page==b.Page)){msg+=Lang.T("   Exec уже удерживается","   Exec already held");return;}
 var x=Info(b);if(!Ok(x)){msg+=Lang.T("   нет уровня MA","   no MA level");return;}
 saved[i]=(int)Math.Round(x.level*100000);}
 holds[i]=b;
 if(b.Touch!=Feel.Aftertouch||i>=64){
 int val=b.Touch==Feel.Фиксировано||i>=64?127:v;
 WriteValue(b,val);lastV[i]=val;wrote[i]=time;}
 if(i>=64)Up(i);}

 // WinMM packs status in the low byte, then data bytes 1 and 2.
 // Channel nibbles are zero-based: CCs on channel 1, pads on 10.
 // Channel pressure (D0) has one value shared by all held pads.
 // Poly pressure (A0) addresses one held note. A zero-velocity Note On
 // is a release, not a new strike.
 static void Parse(int raw,long time){
 int m=raw&240,ch=raw&15,k=raw>>8&127,v=raw>>16&127;
 if(m==176&&ch==0){int i=Array.IndexOf(cc,k);if(i>=0&&(i<16||v>0))Event(i<16?i:i+48,v,176,time);return;}
 if(ch!=9)return;
 if(m==208){for(int i=16;i<64;i++)if(down[i])Event(i,k,208,time);return;}
 if(m==144&&v==0)m=128;
 if(m!=144&&m!=128&&m!=160)return;
 for(int i=16;i<64;i++)if(Note(i)==k){if(m!=160||down[i])Event(i,v,m,time);return;}}

 // Limit work per pass to keep socket traffic responsive. Relative
 // knobs accumulate signed motion; absolute controls keep the latest
 // sample. A pending value of -1 means empty, since MIDI zero is valid.
 public static int PumpInput(long time){
 if(lost){lost=false;Reset(true);msg=Lang.T("ORCA • повторное подключение","ORCA • reconnecting");}
 MidiSample x;for(int n=0;n<512&&inputQ.TryDequeue(out x);n++)if(x.Epoch==epoch)Parse(x.Raw,x.At);
 int wait=80;
 if(live)for(int j=0;j<8;j++){
 var w=mapO[j];if(!w.Wheel()||(w.Relative?delta[j]==0:pendingV[j]<0))continue;
 long remaining=32-(time-wrote[j]);if(remaining>0){wait=Math.Min(wait,(int)remaining);continue;}
 int amount=w.Relative?delta[j]:pendingV[j];delta[j]=0;pendingV[j]=-1;wrote[j]=time;
 if(w.Action==Act.ЭнкодерExec)RelativeExec(j,w,amount,time);else TextCmd(WheelCmd(w,amount));}
 if(live)for(int i=0;i<70;i++)if(pendingV[i]>=0&&!mapO[i].Wheel()){
 var b=holds[i]??mapO[i];int gap=b.Action==Act.Уровень?25:55;
 if(time-wrote[i]<gap){wait=Math.Min(wait,Math.Max(1,gap-(int)(time-wrote[i])));continue;}
 int v=pendingV[i];pendingV[i]=-1;if(lastV[i]!=v){WriteValue(b,v);lastV[i]=v;wrote[i]=time;}}
 return inputQ.IsEmpty?wait:0;}
 static PanelO panel;
 static bool bad;
 public class LayoutData{
 public int buttons,faders,mode,columns;
 public Map[] original;
 public Map[][] edits={new Map[48],new Map[48],new Map[48]};
 }
 static volatile LayoutData layoutO;
 static readonly object layoutLock=new object();
 static int Buttons{get{return layoutO==null?bp:layoutO.buttons;}}
 static int Sliders{get{return layoutO==null?fp:layoutO.faders;}}
 static int ModeO{get{return layoutO==null?0:layoutO.mode;}}
 static readonly string[] grids={Lang.T("Своя","Custom"),"8 × 6","8 × 5  +  B1","8 × 4  +  B1, B2"};

 // For 8x5 the last row is B1. For 8x4 the last two are B2 then B1.
 // Follow the actual fader assignment including its pinned page.
 // A master or command has no executor buttons to inherit.
 static Map LayoutKey(LayoutData l,int i){
 if(l==null||l.mode==0||i<16||i>=64)return Default()[i];
 int j=i-16,row=j/8,col=j%8;
 if(row<7-l.mode)return new Map{Action=Act.Кнопка,Num=101+2*l.columns+row*10+col,Key=1};
 var f=l.original[8+col];
 return f.Action==Act.Уровень?new Map{Action=Act.Кнопка,Page=f.Page,Num=f.Num,Key=6-row}:new Map{Action=Act.Отключено};
 }

 // The original map holds all 70 controls. Each generated grid owns
 // 48 optional overrides. A null slot inherits the computed default,
 // so a later fader edit also updates its unmodified B buttons.
 static Map[] Compose(LayoutData l){
 if(l.buttons<1||l.buttons>9999||l.faders<1||l.faders>9999||l.mode<0||l.mode>3||l.columns<0||l.columns>1||l.original.Length!=70||l.edits.Length!=3)throw new FormatException(Lang.T("Сетка Orca","Orca layout"));
 for(int i=0;i<70;i++)l.original[i].Validate(i);
 foreach(var e in l.edits){if(e.Length!=48)throw new FormatException(Lang.T("Нужно 48 пэдов","48 pads required"));for(int j=0;j<48;j++)if(e[j]!=null)e[j].Validate(16+j);}
 var m=(Map[])l.original.Clone();
 if(l.mode>0)for(int i=16;i<64;i++)m[i]=l.edits[l.mode-1][i-16]??LayoutKey(l,i);
 return m;}
 static LayoutData CopyLayout(){
 var l=layoutO;return new LayoutData{mode=l.mode,columns=l.columns,buttons=l.buttons,faders=l.faders,original=(Map[])l.original.Clone(),edits=l.edits.Select(a=>(Map[])a.Clone()).ToArray()};}

 // Validate the complete candidate and replace the file before
 // publishing the new map. A page switch releases held controls
 // against the previous mapping. revision invalidates in-flight polls.
 static void Persist(LayoutData l,bool release){
 var m=Compose(l);
 File.WriteAllText(fileO+".tmp",new JavaScriptSerializer().Serialize(l));
 if(File.Exists(fileO))File.Replace(fileO+".tmp",fileO,fileO+".bak");else File.Move(fileO+".tmp",fileO);
 if(release)Reset(true);
 layoutO=l;mapO=m;fb=new Item[70];Interlocked.Increment(ref revision);}
 static void ChangeOrca(int p,int f){
 try{lock(layoutLock){if(p==Buttons&&f==Sliders)return;
 var l=CopyLayout();l.buttons=p;l.faders=f;Persist(l,true);msg=Lang.T("Orca   •   Кнопки ","Orca   •   Buttons ")+p+Lang.T("   /   Фейдеры ","   /   Faders ")+f;}}
 catch(IOException ex){msg=ex.Message;}catch(UnauthorizedAccessException ex){msg=ex.Message;}}
 static void SaveControls(Map[] m,int start,int count,bool reset=false){
 lock(layoutLock){
 var l=CopyLayout();
 for(int i=start;i<start+count;i++){
 if(i>=16&&i<64&&l.mode!=0)l.edits[l.mode-1][i-16]=reset?null:m[i];
 else l.original[i]=m[i];}
 Persist(l,false);}}
 static LayoutData Decode(string text){
 var js=new JavaScriptSerializer();
 return text.TrimStart().StartsWith("[")?new LayoutData{buttons=bp,faders=fp,original=js.Deserialize<Map[]>(text)}:js.Deserialize<LayoutData>(text);}
 public static bool InputReady{get{return handle!=IntPtr.Zero;}}
 public static bool OutputReady{get{return tx!=IntPtr.Zero;}}
 public static string PortStatus{get{return port;}}
 public static void SelectPollingPages(){bp=Buttons;fp=Sliders;}

 // Read both the original flat array and the layout-aware format.
 // Migrate only after validation. If loading fails, keep the user's
 // file in place rather than overwriting it with defaults.
 public static Form Begin(){
 try{if(File.Exists(fileO)){var text=File.ReadAllText(fileO);var l=Decode(text);if(text.TrimStart().StartsWith("["))Persist(l,false);else{mapO=Compose(l);layoutO=l;}}else Persist(new LayoutData{buttons=bp,faders=fp,original=mapO},false);}
 catch(Exception e){bad=true;MessageBox.Show(Lang.T("ORCA отключена. Проверь ORCA.json. ","ORCA disabled. Check ORCA.json. ")+e.Message);return null;}
 midiThread=new Thread(Listen){IsBackground=true};midiThread.Start();if(useApc)ShowPanel();else panel=new PanelO();return panel;}
 public static void End(){centerWake.Set();if(midiThread!=null)midiThread.Join(4500);}
 public static void ShowPanel(){if(bad)return;if(panel==null||panel.IsDisposed)panel=new PanelO();panel.Show();panel.WindowState=FormWindowState.Normal;panel.Activate();}
 static string NameOf(Map b){
 switch(b.Action){
 case Act.ЭнкодерMA:return "MA "+b.Num;
 case Act.Диммер:return Lang.T("Диммер","Dimmer");
 case Act.АтрибутMA:return b.AttributeName;case Act.ЭнкодерExec:return Page(b)+"."+b.Num;case Act.КлавишаOnPC:case Act.КлавишаMA:return b.Cmd.ToUpperInvariant();
 case Act.Кнопка:return Page(b)+"."+b.Num+(b.Num<=90?" B"+b.Key:"");
 case Act.Уровень:return Page(b)+"."+b.Num;
 case Act.SpeedMaster:return "Speed "+b.Num;
 case Act.RateMaster:return "Rate "+b.Num;
 case Act.Learn:return "Learn "+b.Num;
 case Act.Макрос:return "Macro "+b.Num;
 case Act.Команда:return "CMD";
 case Act.КнопкиНазад:return Lang.T("Кнопки −","Buttons −");
 case Act.КнопкиВперёд:return Lang.T("Кнопки +","Buttons +");
 case Act.ФейдерыНазад:return Lang.T("Фейдеры −","Faders −");
 case Act.ФейдерыВперёд:return Lang.T("Фейдеры +","Faders +");
 default:return "—";}}
 class PanelO:Form{
 Form editBox;
 StripEditor strip=new StripEditor(false);
 DialEditor dial=new DialEditor();Button rowBtn,arm,save,reset;PropertyGrid grid;int selected=0;
 Label monitor;Rectangle[] rect=new Rectangle[70];
 int split,py,fy,margin;
 GraphButton Btn(string s,Action execute){
 var b=new GraphButton{Text=s,FlatStyle=FlatStyle.Flat};UI.Key(b);b.Click+=delegate{execute();};Controls.Add(b);return b;}
 public PanelO(){
 UI.Init(this);Text="Graphite   /   ORCA 2.13    /    grandMA2 onPC";DoubleBuffered=true;KeyPreview=true;
 arm=Btn("TEST   F9",ToggleBoth);
 var back=Btn("⇄   Akai A",delegate{var w=Window.MainDeck;if(w!=null){if(w.WindowState==FormWindowState.Minimized)w.WindowState=FormWindowState.Normal;w.Show();w.Activate();}});
 var pin=Btn(Lang.T("Поверх","On top"),delegate{TopMost=!TopMost;});
 var config=Btn(Lang.T("Настройки","Settings"),LayoutSettings);
 var buttonPage=new GraphNumber{Minimum=1,Maximum=9999,Value=Buttons};
 var sliderPage=new GraphNumber{Minimum=1,Maximum=9999,Value=Sliders};
 Controls.Add(buttonPage);Controls.Add(sliderPage);
 var change=Btn(Lang.T("Сменить","Apply"),delegate{
 int p=(int)buttonPage.Value,f=(int)sliderPage.Value;
 Post(delegate{ChangeOrca(p,f);});});
 var matrix=Btn(grids[ModeO]+"  ▾",LayoutSettings);
 int shownButtons=Buttons,shownSliders=Sliders;
 back.Visible=useApc;var link=Btn("grandMA2",delegate{Window.ConnectionFor(this);});
 monitor=new Label{ForeColor=UI.text,BackColor=UI.top,Font=UI.body,AutoEllipsis=true,TextAlign=ContentAlignment.MiddleLeft,UseMnemonic=false};Controls.Add(monitor);
 grid=new PropertyGrid{ToolbarVisible=false,HelpVisible=true,PropertySort=PropertySort.Categorized,ViewBackColor=UI.bar,ViewForeColor=UI.text,LineColor=UI.line,HelpBackColor=UI.side,HelpForeColor=UI.dim,CategoryForeColor=UI.orange,CategorySplitterColor=UI.edge,BackColor=UI.side,Font=UI.body};Controls.Add(grid);Controls.Add(dial);
 grid.PropertyValueChanged+=delegate{cleared=false;};save=Btn(Lang.T("Сохранить","Save"),Commit);((GraphButton)save).Lit=true;
 reset=Btn(Lang.T("Сбросить","Reset"),delegate{if(selected<8)dial.Set(Default()[selected]);else if(selected<16)strip.Set(Default()[selected]);else{grid.SelectedObject=LayoutKey(layoutO,selected);cleared=true;}});
 rowBtn=Btn(Lang.T("Применить к ряду  •  номера +1","Apply to row  •  increment numbers"),ApplyRow);
 foreach(GraphButton b in new[]{reset,save,rowBtn})b.Surround=UI.side;
 var speedButtons=new GraphButton[speeds.Length];
 for(int j=0;j<speeds.Length;j++){
 int factor=speeds[j];var z=speedButtons[j]=Btn("×"+factor,delegate{multiplier=factor;Invalidate(false);});z.AccessibleName=Lang.T("Скорость ×","Speed ×")+factor;}
 var autoBtn=Btn(Lang.T("Авто","Auto"),delegate{autoSpeed=!autoSpeed;});autoBtn.ToggleStyle=true;
 Action layout=delegate{
 int w=ClientSize.Width,h=ClientSize.Height;split=w;margin=w<1200?12:22;
 int x=w-margin;foreach(GraphButton b in new[]{arm,config,pin,back,link}){
 if(b==back&&!useApc)continue;
 int width=b==arm?100:b==config?94:b==pin?78:b==link?164:90;
 b.SetBounds(x-width,16,width,36);b.Surround=UI.top;x-=width+9;}
 buttonPage.SetBounds(margin+54,85,87,28);sliderPage.SetBounds(margin+216,85,87,28);
 change.SetBounds(margin+313,82,82,34);matrix.SetBounds(margin+405,82,Math.Min(176,w-2*margin-830),34);
 autoBtn.SetBounds(split-margin-79,82,80,34);
 for(int j=0;j<5;j++)speedButtons[j].SetBounds(autoBtn.Left-250+j*47,82,44,34);
 monitor.SetBounds(101,h-39,w-495,33);
 int widthGrid=split-2*margin+7;
 int kh=Math.Min(128,Math.Max(78,h/5-59)),fh=Math.Min(212,Math.Max(120,(h-295)/3)),space=h<800?28:37;
 py=130+kh+space;fy=h-65-fh;
 int padHeight=fy-space-py+7;
 for(int i=0;i<70;i++){
 int row=i<16?0:i<64?(i-16)/8:i-64,col=i<64?1+i%8:0;
 int l=margin+widthGrid*col/9,t=i<8?130:i<16?fy:py+row*padHeight/6;
 rect[i]=new Rectangle(l,t,margin+widthGrid*(col+1)/9-l-7,i<8?kh:i<16?fh:py+(row+1)*padHeight/6-t-7);}
 Invalidate();};
 editBox=new Form{Font=Font,ForeColor=UI.text,BackColor=UI.side,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent,ShowInTaskbar=false};
 foreach(Control c in new Control[]{grid,dial,strip,save,reset,rowBtn})editBox.Controls.Add(c);
 editBox.FormClosing+=delegate(object sender,FormClosingEventArgs args){if(args.CloseReason==CloseReason.UserClosing){args.Cancel=true;editBox.Hide();}};
 FormClosed+=delegate{editBox.Dispose();};
 Resize+=delegate{if(WindowState!=FormWindowState.Minimized)layout();};layout();Pick(0);
 Action refresh=delegate{
 if(!Visible||WindowState==FormWindowState.Minimized)return;
 for(int i=0;i<5;i++){speedButtons[i].Lit=multiplier==speeds[i];speedButtons[i].Invalidate();}
 autoBtn.Lit=autoSpeed;autoBtn.Invalidate();pin.Lit=TopMost;pin.Invalidate();
 link.Online=connected;link.Text=connected?"grandMA2    "+lag+Lang.T(" мс"," ms"):"MA2 offline";config.Enabled=connected&&!live;
 if(shownButtons!=Buttons){shownButtons=Buttons;buttonPage.Value=shownButtons;}
 if(shownSliders!=Sliders){shownSliders=Sliders;sliderPage.Value=shownSliders;}
 matrix.Text=grids[ModeO]+"  ▾";matrix.Enabled=connected&&!live;change.Enabled=connected;
 monitor.Text=connected?(InputReady?msg:port):status+"   "+retryText;
 if(!useApc)Text="Graphite   /   ORCA 2.13   /   "+(live?"LIVE":"TEST")+"   /   "+(connected?"MA2 online":status);
 arm.Text=!connected?Lang.T("Повторить","Retry"):live?"LIVE   F9":"TEST   F9";
 strip.Enabled=dial.Enabled=grid.Enabled=save.Enabled=reset.Enabled=!live;rowBtn.Enabled=!live&&selected<64;Invalidate(false);};
 var timer=new System.Windows.Forms.Timer{Interval=85};timer.Tick+=delegate{refresh();};Shown+=delegate{refresh();};timer.Start();FormClosed+=delegate{timer.Dispose();};
 FormClosing+=delegate(object o,FormClosingEventArgs e){if(!useApc){done=true;wake.Set();centerWake.Set();return;}if(!done&&e.CloseReason==CloseReason.UserClosing){e.Cancel=true;WindowState=FormWindowState.Minimized;}};KeyUp+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.F9)ToggleBoth();};
 }
#if CHECK
 public void CheckGrid(){for(int i=0;i<70;i++){
 Assert(ClientRectangle.Contains(rect[i])&&rect[i].Right<split&&rect[i].Bottom<Height-44,"Orca bounds");
 for(int k=0;k<i;k++)Assert(!rect[i].IntersectsWith(rect[k]),"Orca overlap");}
 OpenEditor(8,false);Assert(strip.Visible&&strip.Read().Num==mapO[8].Num,"strip editor");OpenEditor(64,false);Assert(grid.Visible&&!dial.Visible,"key panel");OpenEditor(6,false);Assert(dial.Visible&&!grid.Visible,"dial panel");foreach(var field in dial.Controls.OfType<GraphNumber>().Where(x=>x.Visible))field.Verify();editBox.Hide();}
#endif
 void LayoutSettings(){
 if(live||!connected)return;
 using(var d=new Form{Text=Lang.T("Orca   /   Раскладка пэдов","Orca   /   Pad layout"),BackColor=UI.side,ForeColor=UI.text,Font=UI.body,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(460,322)}){
 var gridMode=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=UI.dark,ForeColor=UI.text,Bounds=new Rectangle(20,25,420,32)};
 gridMode.Items.AddRange(grids);gridMode.SelectedIndex=ModeO;
 var cols=new ComboBox{DropDownStyle=ComboBoxStyle.DropDownList,FlatStyle=FlatStyle.Flat,BackColor=UI.dark,ForeColor=UI.text,Bounds=new Rectangle(20,68,420,32)};
 cols.Items.AddRange(new[]{Lang.T("Первые 8 из 10    ·    101–108","First 8 of 10    ·    101–108"),Lang.T("Последние 8 из 10    ·    103–110","Last 8 of 10    ·    103–110")});cols.SelectedIndex=layoutO.columns;
 var hint=new Label{Bounds=new Rectangle(20,115,420,52),ForeColor=UI.orange};
 var note=new Label{Bounds=new Rectangle(20,174,420,77),ForeColor=UI.dim,Text=Lang.T("ПКМ — изменить пэд. Сбросить и сохранить — вернуть назначение сетки. У каждой сетки свои правки. Если фейдер не управляет Exec, его B1 и B2 по умолчанию выключены.","Right-click to edit. Reset and save to restore the layout default. Each grid keeps its own edits. B1 and B2 default to off if the fader does not control an Exec.")};
 Action update=delegate{int k=gridMode.SelectedIndex,start=101+2*cols.SelectedIndex,last=start+10*(6-k);cols.Enabled=k>0;
 hint.Text=k==0?Lang.T("Твои исходные 48 назначений","Your original 48 assignments"):start+"–"+(start+7)+"   ···   "+last+"–"+(last+7)+(k==1?"":Lang.T("\nСнизу вверх     ","\nBottom up     ")+(k==2?"B1":"B1, B2")+Lang.T("    ·    по Exec своего фейдера","    ·    follow the corresponding fader Exec"));};
 gridMode.SelectedIndexChanged+=delegate{update();};cols.SelectedIndexChanged+=delegate{update();};update();
 var ok=new GraphButton{Text=Lang.T("Сохранить","Save"),Lit=true,Surround=UI.side};UI.Key(ok);ok.SetBounds(260,260,180,40);
 ok.Click+=delegate{if(live)return;try{lock(layoutLock){var l=CopyLayout();l.mode=gridMode.SelectedIndex;l.columns=cols.SelectedIndex;Persist(l,false);}msg=Lang.T("Сетка   •   ","Grid   •   ")+grids[ModeO];d.Close();}catch(Exception ex){MessageBox.Show(d,ex.Message);}};
 d.Controls.AddRange(new Control[]{gridMode,cols,hint,note,ok});d.ShowDialog(this);}}
 bool cleared;
 void ToggleBoth(){if(!connected){Retry();return;}bool enable=!live;if(connected)Post(delegate{if(enable!=live)SetLive(enable);});}
 void Pick(int i){cleared=false;selected=i;dial.Visible=i<8;strip.Visible=i>=8&&i<16;grid.Visible=i>=16;rowBtn.Visible=i>=8&&i<64;if(i<8)dial.Set(mapO[i]);else if(i<16)strip.Set(mapO[i]);else grid.SelectedObject=mapO[i].Copy();Invalidate();}
 void ApplyRow(){
 if(live||selected>=64)return;
 int start=selected/8*8;Map b;try{b=selected<16?strip.Read():((Map)grid.SelectedObject).Copy();}catch(Exception ex){MessageBox.Show(ex.Message);return;}
 if(MessageBox.Show(Lang.T("Заменить весь ряд ","Replace the entire row ")+Id(start)+" – "+Id(start+7)+Lang.T("? Нумерация с ","? Start numbering at ")+b.Num+Lang.T(" от левого края. Подпись и команды копируются без изменений."," from the left. Labels and commands are copied as entered."),"ORCA",MessageBoxButtons.OKCancel)!=DialogResult.OK||live)return;
 try{var all=(Map[])mapO.Clone();for(int j=0;j<8;j++){if(start==8)all[start+j]=strip.Read(j);else{all[start+j]=b.Copy();all[start+j].Num+=j;}}
 SaveControls(all,start,8,cleared);msg=Lang.T("Ряд сохранён","Row saved");editBox.Hide();}
 catch(Exception ex){MessageBox.Show(ex.Message);}}
 void Commit(){
 try{if(live)return;int ix=selected;var m=(Map[])mapO.Clone();m[ix]=ix<8?dial.Read():ix<16?strip.Read():((Map)grid.SelectedObject).Copy();SaveControls(m,ix,1,cleared);
 msg=Lang.T("Сохранено   •   ","Saved   •   ")+Id(ix);editBox.Hide();}
 catch(Exception ex){MessageBox.Show(ex.Message,"Graphite / ORCA");}}
 void OpenEditor(int i,bool modal){
 int h=Math.Min(788,Screen.FromControl(this).WorkingArea.Height-65);
 editBox.ClientSize=new Size(342,h);
 editBox.Text=Id(i)+"   /   "+(i<8?Lang.T("Настройка энкодера","Encoder settings"):i<16?Lang.T("Настройка фейдера","Fader settings"):Lang.T("Настройка кнопки","Button settings"))+"   /   "+(i>=16&&i<64?"Note "+Note(i):"CC "+cc[i>=64?i-48:i]);
 grid.SetBounds(14,15,314,h-(i<64?134:82));dial.SetBounds(18,15,310,h-82);strip.SetBounds(18,15,314,h-135);
 rowBtn.SetBounds(14,h-109,314,38);reset.SetBounds(14,h-55,129,38);save.SetBounds(155,h-55,173,38);
 Pick(i);rowBtn.Visible=i>=8&&i<64;
 if(modal)editBox.ShowDialog(this);else if(!editBox.Visible)editBox.Show(this);
 }
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button==MouseButtons.Left&&e.X<193&&e.Y<67&&!live){UI.About(this);return;}
 if(e.Button!=MouseButtons.Right||live)return;
 for(int i=0;i<70;i++)if(rect[i].Contains(e.Location)){OpenEditor(i,true);Invalidate();break;}}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;var m=mapO;var data=fb;long now=mono.ElapsedMilliseconds;
 int w=ClientSize.Width,h=ClientSize.Height,span=split-2*margin;
 UI.Header(g,w,h,true,connected&&handle!=IntPtr.Zero,"LAudio Orca PAD48");
 UI.T(g,Lang.T("Кнопки","Buttons"),UI.body,UI.dim,margin,78,55,40);
 UI.T(g,Lang.T("Фейдеры","Faders"),UI.body,UI.dim,margin+150,78,66,40);
 UI.Round(g,new Rectangle(margin+53,82,89,34),UI.dark,UI.edge);
 UI.Round(g,new Rectangle(margin+215,82,89,34),UI.dark,UI.edge);
 UI.T(g,Lang.T("Скорость","Speed"),UI.body,UI.dim,split-margin-413,78,74,40,2);
 int space=h<800?28:37;
 UI.T(g,Lang.T("П Э Д Ы","P A D S"),UI.cap,UI.dim,margin,py-space,110,space);
 UI.T(g,Lang.T("Страница кнопок   ","Button page   ")+Buttons+Lang.T("     ·     Канал 10","     ·     Channel 10"),UI.body,UI.dim,margin,py-space,span,space,2);
 UI.T(g,Lang.T("Ф Е Й Д Е Р Ы","F A D E R S"),UI.cap,UI.dim,margin,fy-space,125,space);
 UI.T(g,Lang.T("Страница фейдеров   ","Fader page   ")+Sliders,UI.body,UI.dim,margin,fy-space,span,space,2);
 UI.T(g,health,UI.tiny,UI.dim,margin,130,rect[0].Width,rect[0].Height,1);
 UI.T(g,Lang.T("Подхват","Pickup"),UI.tiny,UI.dim,margin,fy,rect[8].Width,rect[8].Height,1);
 UI.T(g,Lang.T("ПКМ в TEST — назначение     ·     F9   TEST / LIVE","Right-click in TEST to assign     ·     F9   TEST / LIVE"),UI.body,UI.dim,w-388,h-44,366,44,2);
 for(int i=0;i<70;i++){
 var b=m[i];var r=rect[i];var a=connected?data[i]:null;bool active=a!=null&&a.run,hot=connected&&(down[i]||when[i]>0&&now-when[i]<200);
 int x=r.X,y=r.Y,rw=r.Width,rh=r.Height;
 string title=b.Label!=""?b.Label:a!=null&&!String.IsNullOrWhiteSpace(a.title)?a.title:Exec(b)&&i<64?"Exec "+b.Num:NameOf(b);
 if(b.Label==""&&i<8&&b.Action==Act.ЭнкодерExec)title="Exec "+Page(b)+"."+b.Num;
 if(i<8){
 int step=hot&&autoSpeed&&shownStep[i]>0?shownStep[i]:Step100(b);
 bool rel=b.Wheel()&&b.Relative;
 string detail=Ok(a)?Math.Round(a.level*100)+"%":rel?Lang.T("Шаг ","Step ")+(step/100.0).ToString("0.##"):b.Action==Act.Отключено?"—":b.Min+"…"+b.Max;
 double angle=Ok(a)?a.level:rel?(hot?Math.Min(1,step/(double)Math.Max(1,Step100(b)*b.Boost)):.5):levels[i]<0?.5:levels[i]/127.0;
 UI.Knob(g,r,Id(i),title,detail,editBox.Visible&&selected==i,hot,angle);continue;}
 if(i<16){
 int v=levels[i],dir=0;bool valid=Ok(a);
 if(v>=0&&b.Action==Act.Уровень&&valid&&b.Pickup&&!picked[i]){
 double diff=a.level*100-ScaledO(b,v);if(Math.Abs(diff)>.7)dir=diff>0?1:-1;}
 if(b.Action==Act.Команда&&b.Label=="")title=StripEditor.Caption(b.Cmd);
 UI.Strip(g,r,Id(i),Exec(b)?Page(b)+"."+b.Num:NameOf(b),title,v,v,valid,valid?Math.Max(0,Math.Min(1,a.level)):0,valid?Math.Round(a.level*100)+"%":v>=0&&b.Analog()&&b.Action!=Act.Уровень?ScaledO(b,v).ToString("0.##"):"—",dir,hot);
 continue;}
 bool sideKey=i>=64;string id=sideKey?Id(i):Exec(b)?Page(b)+"."+b.Num:b.Action==Act.Learn?"SM "+b.Num:Id(i);
 string tag=b.Analog()&&b.Touch!=Feel.Фиксировано?(b.Touch==Feel.Velocity_AT?"V+AT":b.Touch==Feel.Aftertouch?"AT":"VEL"):b.Action==Act.Кнопка&&b.Num<=90?"B"+b.Key:"";
 if(hot&&levels[i]>=0&&!sideKey)tag=levels[i].ToString();
 if(rw<78&&title.StartsWith("Exec "))title="E "+b.Num;
 if(b.Label==""&&b.Action==Act.КнопкиВперёд)title=Lang.T("Стр. +","Pg. +");if(b.Label==""&&b.Action==Act.КнопкиНазад)title=Lang.T("Стр. −","Pg. −");
 UI.Tile(g,r,id,title,tag,active||hot,editBox.Visible&&i==selected,b.Action==Act.Отключено,sideKey,a==null?null:a.cue);
 if(Ok(a)&&b.Analog())UI.Fill(g,UI.orange,x+5,y+rh-4,(int)((rw-10)*a.level),2);}
 }}
#if CHECK
 public static int Test(){
 try{
 dual=false;done=false;connected=true;live=false;fp=2;bp=5;synced=2;lastBP=5;sent.Clear();
 var m=mapO;for(int i=0;i<70;i++)m[i].Validate(i);
 layoutO=new LayoutData{buttons=9,faders=11,original=m};
 for(int mode=1;mode<=3;mode++)for(int cols=0;cols<=1;cols++){
 layoutO.mode=mode;layoutO.columns=cols;var trial=Compose(layoutO);
 for(int j=0;j<48;j++){var key=trial[16+j];int r=j/8;bool pad=r<7-mode;
 Assert(key.Num==(pad?101+cols*2+r*10+j%8:16+j%8)&&key.Key==(pad?1:6-r)&&Page(key)==(pad?9:11),"grid mapping");}}
 layoutO.edits[2][40]=new Map{Action=Act.Кнопка,Num=145,Page=17};
 var clone=Decode(new JavaScriptSerializer().Serialize(layoutO));Assert(Page(Compose(clone)[56])==17,"override");
 clone.mode=1;Assert(Compose(clone)[56].Num==153,"separate grids");
 clone.mode=0;Assert(Compose(clone)[56].Action==Act.Уровень,"original");
 var pages=new HashSet<int>();Pages(pages);Assert(pages.Contains(PageKey(9,true))&&pages.Contains(PageKey(11,false)),"independent polling");
 fileO=Path.Combine(root,"OrcaLayoutTest.json");layoutO=new LayoutData{buttons=bp,faders=fp,original=m};
 ChangeOrca(8,4);useApc=false;SelectPollingPages();Assert(bp==8&&fp==4&&FaderCount()>=31,"Orca polling");useApc=true;bp=5;fp=2;Assert(bp==5&&fp==2&&Buttons==8&&Sliders==4,"isolated pages");ChangeOrca(bp,fp);lastBP=bp;
 using(var ed=new DialEditor()){
 var savedMaps=Default();
 for(int r=0;r<8;r++){var a=savedMaps[r];ed.Set(a);var b=ed.Read();b.Validate(r);
 Assert(b.Action==a.Action&&b.Step==a.Step&&b.Num==a.Num&&b.Label==a.Label&&b.Relative==a.Relative,"editor "+r);}
 ed.Set(savedMaps[1]);for(int k=0;k<12;k++){ed.target.SelectedIndex=k;if(k==5)ed.attribute.Text="Focus";if(k==11)ed.cmd.Text="At {v}";
 var b=ed.Read();b.Validate(1);Assert(k==11||b.Cmd=="","command hidden");if(k==5)Assert(WheelCmd(b,100).Contains("Focus"),"attribute");}
 }
 Assert(Mask(m)==255&&Address(4,0)==1&&Address(6,0)==9,"all counters");
 Assert(DynamicStep(0,m[0],1,100)==100&&DynamicStep(0,m[0],1,250)==100,"slow");
 for(int k=1;k<=10;k++)DynamicStep(0,m[0],1,250+20*k);
 Assert(shownStep[0]==400&&DynamicStep(0,m[0],-1,470)==100&&DynamicStep(1,m[1],1,472)==100,"speed reverse independent");
 Assert(DynamicStep(0,m[0],-1,1000)==100,"pause");
 Assert(WheelCmd(m[6],-125).Contains("Zoom")&&WheelCmd(m[6],-125).EndsWith("At - 1.25"),"zoom");
 foreach(var key in ShortcutConverter.Table.Keys)Assert(KeysFor(key).Length>=2,"key "+key);
 var ix=items[31];ix.valid=true;ix.level=.45;live=true;RelativeExec(4,m[4],100,200);RelativeExec(4,m[4],200,245);
 Assert(sent.Count==2&&Math.Abs(targetLevel[4]-.48)<.00001,"exec relative");
 ix.valid=false;RelativeExec(4,m[4],200,290);Assert(sent.Count==2,"no feedback");
 sent.Clear();live=false;Reset(false);autoSpeed=false;
 Assert(TypeDescriptor.GetProperties(m[0])["Cmd"].Converter is ShortcutConverter,"dropdown");
 Assert(KeysFor("ASSIGN").Length==4&&KeysFor("STORE")[0].p.k.vk==83,"onPC");
 Assert(Marshal.SizeOf(typeof(INPUT))==(IntPtr.Size==8?40:28),"struct");
 int total=0;for(int r=0;r<14;r++){int prev=64;for(int z=65;z<=108;z++){total+=z-Baseline(0,prev,z);prev=z;}Assert(Baseline(0,108,63)==64&&Baseline(0,20,65)==64,"recenter");}
 Assert(total==616,"range");
 
 if(Environment.GetCommandLineArgs().Length>1&&Environment.GetCommandLineArgs()[1]=="--map"){
 foreach(var line in File.ReadAllLines("tests/ORCA-MIDI-map.csv").Skip(1)){
 var f=line.Replace("\"","").Split(';');int n=int.Parse(f[5]),i=f[0]=="Pad"?16+(6-int.Parse(f[1]))*8+int.Parse(f[2])-1:f[0]=="Transport"?64+7-int.Parse(f[1]):(f[0]=="Knob"?0:8)+int.Parse(f[2])-1;
 Parse((f[3]=="10"?153:176)+(n<<8)+(90<<16),400);Assert(latestId==i,"map "+line);}
 Reset(true);}
 Assert(sent.Count==0,"TEST mute");
 items[23].valid=items[24].valid=items[15].valid=true;items[23].level=.23;items[24].level=.5;items[15].level=.75;
 live=true;Parse(0x402c99,500);Parse(0x702d99,501);Parse(0x7f2ca9,502);Parse(0x102da9,502);PumpInput(550);
 Assert(sent.Count==4&&sent[2].Contains("execIndex\":23")&&sent[3].Contains("execIndex\":24"),"poly");
 Parse(0x50d9,560);PumpInput(600);Assert(sent.Count==6,"channel pressure");
 Parse(0x2c89,604);Parse(0x2d99,605);Assert(sent[6].Contains("0.23")&&sent[7].Contains("0.5"),"return");
 sent.Clear();Parse(0x0172b0,700);PumpInput(700);Assert(sent.Count==0,"pickup");Parse(0x6572b0,760);PumpInput(760);Assert(sent.Count==1,"cross");
 sent.Clear();Parse(0x7f4099,800);Assert(sent.Count==1&&sent[0].Contains("execIndex\":170"),"top");Reset(true);Assert(sent.Count==2&&sent[1].Contains("released\":true"),"up");
 Parse(0x7f03b0,900);Assert(sent.Last().Contains("Learn SpecialMaster 3.1"),"side");
 sent.Clear();Parse(0x4007b0,901);PumpInput(902);Assert(sent.Count==0,"baseline");
 Parse(0x4107b0,903);Parse(0x4407b0,905);PumpInput(940);Assert(sent.Single().Contains("Feature $feature.1 At + 4"),"delta");
 multiplier=2;Parse(0x4507b0,941);multiplier=5;Parse(0x4607b0,942);PumpInput(975);
 Assert(sent.Last().Contains("At + 7"),"pending speed");
 multiplier=1;Parse(0x4407b0,976);PumpInput(1010);
 m[0].Step=.25;Parse(0x4107b0,1011);PumpInput(1050);Assert(sent.Last().Contains("At - 0.75"),"signed");
 Parse(0x404bb0,981);Parse(0x3f4bb0,985);PumpInput(1020);Assert(sent.Last().Contains("\"At - 1\""),"dimmer");
 m[0].Relative=false;m[0].Min=-270;m[0].Max=270;m[0].Validate(0);Parse(0x0007b0,1060);PumpInput(1100);Assert(sent.Last().Contains("At -270"),"absolute");
 foreach(string key in new[]{"STORE","ASSIGN"}){
 sent.Clear();mapO[64]=new Map{Action=Act.КлавишаMA,Cmd=key};Parse(0x7f02b0,1100);
 Assert(sent.Count==2&&sent[0].Contains("\"keyname\":\""+key+"\"")&&sent[0].Contains("\"value\":1")&&sent[1].Contains("\"value\":0")&&!sent[0].Contains("command"),"keys");}
 live=false;Reset(true);sent.Clear();Parse(0x7f02b0,1200);Parse(0x0107b0,1201);PumpInput(1300);Assert(sent.Count==0,"test mode");
 foreach(int factor in speeds){multiplier=factor;
 var dial=new Map{Action=Act.ЭнкодерMA,Step=.25};
 Assert(Step100(dial)==25*factor&&WheelCmd(dial,-Step100(dial)).Contains("At - "),"factor");
 Assert(WheelCmd(m[0],0).Contains("At -270"),"absolute unchanged");
 dial.Step=25;Assert(Step100(dial)==2500,"cap");}
 multiplier=1;
 live=false;Reset(true);var js=new JavaScriptSerializer();var copy=js.Deserialize<Map[]>(js.Serialize(m));foreach(var b in copy)b.Validate(Array.IndexOf(copy,b));
 mapO=Default();autoSpeed=true;Array.Clear(when,0,70);using(var v=new PanelO()){msg="ORCA  /  TEST";port="ORCA";health="";v.Show();Application.DoEvents();
 v.Controls.OfType<Button>().Single(x=>x.Text=="×5").PerformClick();
 Assert(multiplier==5&&sent.Count==0,"speed button in TEST");
 live=true;v.Controls.OfType<Button>().Single(x=>x.Text=="×1").PerformClick();
 Assert(multiplier==1&&sent.Count==0,"speed button in LIVE");live=false;
 v.ClientSize=new Size(1020,760);v.Refresh();Application.DoEvents();v.CheckGrid();using(var small=new Bitmap(v.Width,v.Height)){v.DrawToBitmap(small,new Rectangle(Point.Empty,small.Size));small.Save("build/check/small.png");}
 v.ClientSize=new Size(1440,948);v.CheckGrid();v.Refresh();Application.DoEvents();using(var bmp=new Bitmap(v.Width,v.Height)){v.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save("build/check/panel.png");}}
 useApc=false;using(var solo=new PanelO()){solo.Show();Application.DoEvents();Assert(Window.MainDeck==null||Window.MainDeck.IsDisposed,"no APC window");Assert(!solo.Controls.OfType<Button>().Any(b=>b.Visible&&b.Text.Contains("Akai")),"solo toolbar");solo.Close();Assert(done,"solo shutdown");}useApc=true;
 Console.WriteLine("OK ORCA 70 / levels / pressure / pickup / release / commands / JSON");return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}}
#endif
 }
}



