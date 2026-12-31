// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System.Drawing;
using System.Security.Cryptography;
using System.Windows.Forms;
using System.Globalization;
using System.Diagnostics;
using System.Linq;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.IO;
using System.Web.Script.Serialization;
using D=System.Collections.Generic.Dictionary<string,object>;
using System.ComponentModel;
using A=Deck<ASlot>;using B=Deck<BSlot>;
[assembly: System.Reflection.AssemblyProduct("Graphite")]
[assembly: System.Reflection.AssemblyTitle("Graphite — Control for grandMA2")]
[assembly: System.Reflection.AssemblyVersion("2.13.0.0")]

// Runtime ownership
// Hub holds one grandMA2 Web Remote session and the shared TEST/LIVE
// state. Each closed generic type Deck<ASlot> or Deck<BSlot> has its
// own static APC state, including MIDI handles, profiles and pages.
// Orca shares deck A's worker even when there is no APC window.
//
// The WinForms thread owns controls. The connection worker processes
// queued actions, pumps MIDI events and polls MA. APC LED output and
// Orca SysEx each have their own I/O path. Keep blocking device calls
// out of WinMM callbacks and out of the MA input pump.
class Hub{
 // Keep the shared mutex and device exclusion compatible with prior builds.
 internal static readonly string LegacyApp = String.Join("-", "MiR", "APC");
 [DllImport(lib)]public static extern int midiInReset(IntPtr h);
 [DllImport(lib)]public static extern int midiInPrepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport(lib)]public static extern int midiInUnprepareHeader(IntPtr h,IntPtr p,int size);
 [DllImport(lib)]public static extern int midiInAddBuffer(IntPtr h,IntPtr p,int size);
 [DllImport("user32.dll")]public static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]public static extern uint GetWindowThreadProcessId(IntPtr h,out uint id);
 [DllImport("user32.dll")]public static extern short GetAsyncKeyState(int k);
 [DllImport("user32.dll")]public static extern uint SendInput(uint count,INPUT[] data,int size);
 [StructLayout(LayoutKind.Sequential)]public struct INPUT{public uint type;public Payload p;}
 [StructLayout(LayoutKind.Explicit)]public struct Payload{[FieldOffset(0)]public KEY k;[FieldOffset(0)]public MOUSE m;}
 [StructLayout(LayoutKind.Sequential)]public struct KEY{public ushort vk,scan;public uint flags,time;public IntPtr extra;}
 [StructLayout(LayoutKind.Sequential)]public struct MOUSE{public int x,y;public uint data,flags,time;public IntPtr extra;}

 public const string lib="winmm.dll";
 [DllImport(lib)]public static extern int midiInGetNumDevs();
 [DllImport(lib)]public static extern int midiOutGetNumDevs();
 [DllImport(lib)]public static extern int midiInGetDevCapsW(int id,IntPtr p,int size);
 [DllImport(lib)]public static extern int midiOutGetDevCapsW(int id,IntPtr p,int size);
 public delegate void Callback(IntPtr h,int m,IntPtr user,IntPtr data,IntPtr t);
 [DllImport(lib)]public static extern int midiInOpen(out IntPtr h,int id,Callback cb,IntPtr u,int flags);
 [DllImport(lib)]public static extern int midiOutOpen(out IntPtr h,int id,IntPtr cb,IntPtr u,int flags);
 [DllImport(lib)]public static extern int midiInStart(IntPtr h);
 [DllImport(lib)]public static extern int midiInStop(IntPtr h);
 [DllImport(lib)]public static extern int midiInClose(IntPtr h);
 [DllImport(lib)]public static extern int midiOutClose(IntPtr h);
 [DllImport(lib)]public static extern int midiOutShortMsg(IntPtr h,int data);
 [DllImport(lib)]public static extern int midiOutPrepareHeader(IntPtr port,IntPtr header,int size);
 [DllImport(lib)]public static extern int midiOutLongMsg(IntPtr port,IntPtr header,int size);
 [DllImport(lib)]public static extern int midiOutUnprepareHeader(IntPtr port,IntPtr header,int size);
 [DllImport(lib)]public static extern int midiOutReset(IntPtr port);
 [DllImport(lib)]public static extern int midiInGetID(IntPtr device,out int id);
 [DllImport(lib)]public static extern int midiOutGetID(IntPtr device,out int id);
 public static ClientWebSocket ws;
 public static JavaScriptSerializer json=new JavaScriptSerializer();
 public static int session;
 public static volatile bool live,connected; 

 public static volatile bool done;
 public static void Send(object o){
 string s=json.Serialize(o);
#if CHECK
 sent.Add(s);
#else

 

 using(var timeout=new CancellationTokenSource(2000))
 ws.SendAsync(new ArraySegment<byte>(Encoding.UTF8.GetBytes(s)),WebSocketMessageType.Text,true,timeout.Token).GetAwaiter().GetResult();
#endif
 }
 // One writer owns MIDI, the socket and the scheduler. No timer can send a stale value.
 public static readonly Stopwatch mono=Stopwatch.StartNew();
 public static readonly AutoResetEvent wake=new AutoResetEvent(false);
 public static volatile int lag=-1;
 public static volatile int stage=-1;
 public static volatile string detail="",retryText="";
 public static volatile bool reconnect,manual;
 public static string[] steps{get{return new string[]{"MIDI IN","MIDI OUT","WebSocket","Web Remote",Lang.T("Авторизация","Login"),Lang.T("Данные MA2","MA2 data")};}}
 public static void Step(int i){stage=i;}
 public static void Measure(int ms){lag=lag<0?ms:(3*lag+ms+2)/4;}
 public static void Retry(){reconnect=true;wake.Set();}

 // Store the Web Remote login separately from exportable profiles.
 // The digest is part of the MA login protocol and can be used to log in.
 // Treat it as a credential. Windows protects the file for this user;
 // the ws:// connection itself provides no transport encryption.
 public static string LinkPath=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Graphite","Connection.bin");
 public sealed class Link {
   public string ip="127.0.0.1",user="",secret="";
   public static string Digest(string text){
     using(var hash=System.Security.Cryptography.MD5.Create())
       return BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(text))).Replace("-","").ToLowerInvariant();
   }
   public static bool Address(string s){
     System.Net.IPAddress ip;
     return System.Net.IPAddress.TryParse(s,out ip)&&ip.AddressFamily==System.Net.Sockets.AddressFamily.InterNetwork&&ip.ToString()==s&&s!="0.0.0.0"&&ip.GetAddressBytes()[0]<224;
   }
   public void Store(){
     var enc=ProtectedData.Protect(Encoding.UTF8.GetBytes(ip+"\n"+user+"\n"+secret),null,DataProtectionScope.CurrentUser);
     Directory.CreateDirectory(Path.GetDirectoryName(LinkPath));
     File.WriteAllBytes(LinkPath+".tmp",enc);
     if(File.Exists(LinkPath))File.Replace(LinkPath+".tmp",LinkPath,null);else File.Move(LinkPath+".tmp",LinkPath);
   }
   public static Link Open(){
     if(!File.Exists(LinkPath))return new Link();
     string[] a=Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(LinkPath),null,DataProtectionScope.CurrentUser)).Split('\n');
     if(a.Length!=3||!Address(a[0])||a[1].Length==0||a[2].Length!=32)throw new FormatException();
     return new Link{ip=a[0],user=a[1],secret=a[2]};
   }
 }
 public static volatile Link link=new Link();
 public static bool configBroken;

 // Assemble fragments until EndOfMessage. The wait loop can run Pump
 // while a receive is outstanding. Do not start a second receive from
 // the pump. Callers must account for page changes during this wait.
 public static D Read(int wait=3000,bool pumpInput=true){
   using(var ms=new MemoryStream())using(var timeout=new CancellationTokenSource(wait)){
     var buf=new byte[32768];
     while(true){
       if(connected&&pumpInput)Pump();
       var task=ws.ReceiveAsync(new ArraySegment<byte>(buf),timeout.Token);
       if(connected&&pumpInput&&!task.IsCompleted){
         // Wait for either MIDI input or the next MA packet, including during a slow poll.
         var events=new WaitHandle[]{((IAsyncResult)task).AsyncWaitHandle,wake};
         while(!task.IsCompleted){int delay=Pump();WaitHandle.WaitAny(events,delay);}
       }
       var x=task.GetAwaiter().GetResult();
       if(x.MessageType==WebSocketMessageType.Close)throw new Exception(Lang.T("MA2 закрыла соединение","MA2 closed the connection"));
       ms.Write(buf,0,x.Count);if(ms.Length>4194304)throw new Exception(Lang.T("Слишком большой ответ MA2","MA2 response too large"));
       if(x.EndOfMessage)break;
     }
     var data=json.Deserialize<D>(Encoding.UTF8.GetString(ms.GetBuffer(),0,(int)ms.Length));
     if(data==null)throw new Exception(Lang.T("Пустой ответ MA2","Empty MA2 response"));
     CheckLimit(data);return data;
   }
 }
 public sealed class Busy:Exception {public Busy():base(Lang.T("Лимит Web Remote. Закрой лишние вкладки или отключи другое устройство.","Web Remote limit reached. Close unused tabs or disconnect another device.")){}}
 public sealed class Refused:Exception {public Refused(string s):base(s){}}
 public static void CheckLimit(D a){
   if(a.ContainsKey("connections_limit_reached")){
     var v=a.Get("connections_limit_reached");
     if(!false.Equals(v)&&!"0".Equals(Convert.ToString(v))&&!"false".Equals(Convert.ToString(v),StringComparison.OrdinalIgnoreCase)){
       Step(4);throw new Busy();
     }
   }
 }
 public static int Session(D a){
   CheckLimit(a);
   int n;if(!int.TryParse(T(a,"session"),out n))throw new Exception(Lang.T("Нет номера сессии. Проверь IP grandMA2.","No session ID. Check the grandMA2 IP address."));
   if(n<0)throw new Exception(Lang.T("MA2 отказала в сессии. Проверь Remotes → Login Enabled.","MA2 refused the session. Check Remotes → Login Enabled."));
   if(n==0)throw new Exception(Lang.T("MA2 не выдала сессию Web Remote. Проверь настройки пульта.","No Web Remote session. Check console settings."));
   return n;
 }
 public static void LoginResult(D b){
   CheckLimit(b);
   if(!true.Equals(b.Get("result")))throw new Refused(Lang.T("Вход отклонён. Проверь имя и пароль в окне «Связь».","Login failed. Check username and password in Connection."));
 }
 public static Uri Endpoint(Link cfg){

   return new Uri("ws://"+cfg.ip+":80/");
 }
 public static Link activeLink;
 public static void SendLogin(){
   Send(new{requestType="login",username=activeLink.user,password=activeLink.secret,session,maxRequests=10});
 }
 public static void Connect(){
   var cfg=activeLink=link;
   Step(2);ws=new ClientWebSocket();ws.Options.Proxy=null;
   using(var timeout=new CancellationTokenSource(3000))
     ws.ConnectAsync(Endpoint(cfg),timeout.Token).GetAwaiter().GetResult();
   Step(3);Read();Send(new{session=0});session=Session(Read());
   if(done||reconnect)throw new OperationCanceledException();
   Step(4);SendLogin();
   LoginResult(Read());Step(5);
 }
 public static void Disconnect(){
   if(ws==null)return;
   try{if(ws.State==WebSocketState.Open||ws.State==WebSocketState.CloseReceived)
     using(var timeout=new CancellationTokenSource(350))
       ws.CloseOutputAsync(WebSocketCloseStatus.NormalClosure,"",timeout.Token).GetAwaiter().GetResult();
   }catch{}finally{ws.Dispose();ws=null;session=0;}
 }
 public static D Obj(D d,string key){return d.Get(key) as D??new D();}
 public static D[] Arr(D d,string key){var l=d.Get(key) as System.Collections.IEnumerable;return l==null?new D[0]:l.OfType<D>().ToArray();}
 public static string T(D d,params string[] keys){for(int j=0;j<keys.Length-1;j++)d=Obj(d,keys[j]);return Convert.ToString(d.Get(keys.Last()));}
 public static volatile bool dual,syncPages;
 public static bool useApc=true,useOrca=true;
 static int Mode(string[] args){
 if(args.Length==1)switch(args[0].ToLowerInvariant()){
 case "--apc":return 1;case "--orca":return 2;case "--both":return 3;}
 return 0;}
 static int Choose(){
 int choice=0;
 using(var d=new Form{Text=Lang.T("Graphite 2.13   /   Контроллеры","Graphite 2.13   /   Controllers"),AutoScaleMode=AutoScaleMode.None,BackColor=UI.bg,ForeColor=UI.text,Font=UI.body,FormBorderStyle=FormBorderStyle.FixedDialog,ClientSize=new Size(508,270),StartPosition=FormStartPosition.CenterScreen,MaximizeBox=false,MinimizeBox=false,KeyPreview=true}){
 d.Paint+=delegate(object o,PaintEventArgs e){var g=e.Graphics;
 UI.T(g,"GRAPHITE",UI.logo,UI.orange,23,7,160,34);
 UI.T(g,"Control for grandMA2",UI.body,UI.dim,24,40,164,22);
 UI.T(g,"v2.13",UI.cap,UI.dim,155,10,60,32);
 UI.T(g,Lang.T("Выбор контроллеров","Choose controllers"),UI.strong,UI.text,222,16,175,42);
  UI.T(g,"TEST",UI.cap,UI.orange,401,17,82,40,2);
 UI.T(g,Lang.T("Для смены контроллеров закрой программу и открой её снова.","To switch controllers, close and reopen the app."),UI.body,UI.dim,23,172,470,36);};
 for(int i=1;i<=3;i++){
 int id=i;var button=new GraphButton{Text=i==1?Lang.T("Только APC","APC only"):i==2?Lang.T("Только ORCA","ORCA only"):Lang.T("Оба","Both"),Bounds=new Rectangle(23+(i-1)*157,77,148,74),Lit=i==3,Surround=UI.bg,AccessibleName=i==1?Lang.T("Только APC","APC only"):i==2?Lang.T("Только ORCA","ORCA only"):Lang.T("Оба","Both")};
 UI.Key(button);button.Click+=delegate{choice=id;d.Close();};d.Controls.Add(button);}
 var language=new GraphCombo{BackColor=UI.cell,ForeColor=UI.text,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(301,221,183,32)};
 language.Items.AddRange(new[]{"English","Русский"});language.SelectedIndex=Lang.Ru?1:0;
 d.Controls.Add(new Label{Text="Language / Язык",BackColor=UI.bg,ForeColor=UI.dim,Bounds=new Rectangle(23,223,210,29)});
 d.Controls.Add(language);
 language.SelectedIndexChanged+=delegate{
 try{Lang.Save(language.SelectedIndex==1);choice=-1;d.Close();}
 catch(Exception error){MessageBox.Show(d,error.Message);}};
 d.KeyDown+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.Escape)d.Close();};
 d.ShowDialog();return choice;}}
 static void SelectMode(int choice){useApc=(choice&1)!=0;useOrca=(choice&2)!=0;if(!useApc)dual=syncPages=false;}

 public static volatile string status=Lang.T("Подключение…","Connecting…");
 public static int connectionId;
 public static string root=AppDomain.CurrentDomain.BaseDirectory;
 public static int Pump(){int n=A.Tick();return dual?Math.Min(n,B.Tick()):n;}
 public static void Mirror(int p,int f){if(dual){A.FollowPages(p,f);B.FollowPages(p,f);}}
 public static string hardware=Path.Combine(root,"Devices.txt");
 public static void Devices(bool pair,bool sync){
   File.WriteAllText(hardware,(pair?"2":"1")+(sync?" sync":""));
 }
#if CHECK
 public static List<string> sent=new List<string>();
#endif

 // CHECK uses simulated input and captured sends. Normal startup
 // selects hardware before opening ports. In ORCA-only mode the Orca
 // panel owns the message loop and closing it initiates shutdown.
 [STAThread]static int Main(string[] args){
 Application.EnableVisualStyles();Lang.Apply();
#if CHECK
 if(Mode(new[]{"--apc"})!=1||Mode(new[]{"--orca"})!=2||Mode(new[]{"--both"})!=3||Mode(new string[0])!=0)return 1;
 SelectMode(2);if(useApc||!useOrca||dual)return 1;SelectMode(1);if(!useApc||useOrca)return 1;SelectMode(3);
 Lang.Check();int r=A.Tests();if(r!=0)return r;return A.Orca.Test();
#else
 bool first;using(var mutex=new Mutex(true,Hub.LegacyApp+"-23-instance",out first)){
 if(!first){MessageBox.Show(Lang.T("Уже запущена Graphite. Закрой предыдущую версию.","Graphite is already running. Close the other instance."));return 1;}
 int mode=Mode(args);if(mode==0){do{mode=Choose();}while(mode<0);}if(mode==0)return 0;SelectMode(mode);
 try{link=Link.Open();}catch{configBroken=true;}
 Form win=null;
 if(useApc){
 if(File.Exists(hardware)){var x=File.ReadAllText(hardware);dual=x.StartsWith("2");syncPages=x.Contains("sync");}
 A.Init();if(dual)B.Init();
 win=new A.Window();if(dual){var right=new B.Window();right.Show();right.Left+=80;right.Top+=40;}
 }
 if(useOrca){
 var orca=A.Orca.Begin();
 if(orca==null){useOrca=false;if(!useApc)return 1;}
 else if(!useApc)win=orca;
 }
 A.Start();Application.Run(win);done=true;wake.Set();
 if(useApc){A.ledWake.Set();if(dual)B.ledWake.Set();}
 A.worker.Join(2200);if(useApc)A.leds.Join(800);if(dual)B.leds.Join(800);if(useOrca)A.Orca.End();return 0;}
#endif
 }

}
class ASlot{}class BSlot{}
partial class Deck<Slot>:Hub {
 static Deck(){}
 static IntPtr input,output;
 static ConcurrentQueue<int> queue=new ConcurrentQueue<int>();
 static Callback cb=delegate(IntPtr h,int m,IntPtr u,IntPtr d,IntPtr t){if(m==963&&h==input&&connected){queue.Enqueue((int)d);wake.Set();}};
 static int Find(bool recv){int skip=second?1:0;
 IntPtr buf=Marshal.AllocHGlobal(128);
 try{for(int i=0;i<(recv?midiInGetNumDevs():midiOutGetNumDevs());i++){
 if((recv?midiInGetDevCapsW(i,buf,76):midiOutGetDevCapsW(i,buf,84))!=0)continue;
 string n=Marshal.PtrToStringUni(IntPtr.Add(buf,8));
 if(n.IndexOf("APC mini mk2",StringComparison.OrdinalIgnoreCase)>=0 && !n.StartsWith("MIDI",StringComparison.OrdinalIgnoreCase)&&!n.ToUpperInvariant().Contains("MIDIIN2")&&!n.ToUpperInvariant().Contains("MIDIOUT2")&&skip--==0){return i;}
 }}finally{Marshal.FreeHGlobal(buf);}
 throw new Exception(Lang.T("Нет основного MIDI-порта APC mini mk2. Проверь USB.","Main APC mini mk2 MIDI port missing. Check USB."));}

 static volatile bool ledReady;
 static volatile string ledWarning="",inOp="",outOp="";
 static long inAt,outAt;
 static void TraceMidi(string msg){
   try{
     var path=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Graphite.log");
     lock(logLock){
       if(File.Exists(path)&&new FileInfo(path).Length>1048576)File.Copy(path,path+".old",true);
       var line=DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff")+" "+msg+Environment.NewLine;
       if(File.Exists(path)&&new FileInfo(path).Length>1048576)File.WriteAllText(path,line);else File.AppendAllText(path,line);
     }
   }catch{}
 }
 static readonly object logLock=new object();
 static void Check(int err,string op){
   if(err!=0)throw new IOException(op+" / WinMM "+err+(err==4?Lang.T(" — ресурс занят"," — device busy"):err==1?Lang.T(" — общий сбой MIDI"," — MIDI error"):""));
 }
 static void InputOp(string name){Interlocked.Exchange(ref inAt,mono.ElapsedMilliseconds);inOp=name;}
 static void OutputOp(string name){Interlocked.Exchange(ref outAt,mono.ElapsedMilliseconds);outOp=name;}
 static string Warning(){
   if(inOp!=""&&mono.ElapsedMilliseconds-Interlocked.Read(ref inAt)>2000)return Lang.T("Нет ответа MIDI IN (","No MIDI IN response (")+inOp+Lang.T("). Проверь MidiSrv.","). Check MidiSrv.");
   if(outOp!=""&&mono.ElapsedMilliseconds-Interlocked.Read(ref outAt)>2000)return Lang.T("Подсветка зависла (","LED output stalled (")+outOp+Lang.T("). Проверь MidiSrv.","). Check MidiSrv.");
   return connected?ledWarning:"";
 }

 static volatile int rateIn,rateOut,gap=16;
 static long nextProbe,nextMetric;

 // One pending value per physical APC fader. New samples replace
 // unsent positions. An endpoint can go out immediately; otherwise
 // Flush adjusts the interval for recent activity and MA latency.
 // If two lanes address the same Exec or Speed Master, discard the
 // older pending write. Arbitrary command templates have no unique ID.
 static int incoming,outgoing,revision;
 sealed class FaderStream {
   sealed class Lane {public int value=-1,sent=-1;public long input=-1000,output=-1000;}
   readonly Lane[] lanes=Enumerable.Range(0,9).Select(x=>new Lane()).ToArray();
   public void Reset(){foreach(var f in lanes){f.value=f.sent=-1;f.input=f.output=-1000;}gap=16;}
   public void Put(int index,int value,long now){
     int dest=Fader(index);
     for(int i=0;i<9;i++)if(i!=index&&dest<105&&Fader(i)==dest){lanes[i].value=lanes[i].sent=-1;}
     var f=lanes[index];
     if(now-f.input>=150 && f.value<0)f.sent=-1;
     f.input=now;
     f.value=f.sent==value?-1:value;
     if(f.value>=0 && (value==0||value==127))Write(index,now);
   }
   void Write(int index,long now){
     var f=lanes[index];int ix=Fader(index),v=f.value;
     if(ix<90)Send(new{requestType="playbacks_userInput",execIndex=ix,pageIndex=fp-1,faderValue=(Floor(index)+(Ceiling(index)-Floor(index))*v/127.0)/100.0,type=1,session,maxRequests=0});
     else Send(new{command=SendValue(index,v),session,requestType="command",maxRequests=0});
     f.sent=v;f.value=-1;f.output=now;outgoing++;
   }
   public int Flush(long now,bool finish=false){
     int active=0,wait=100;
     foreach(var f in lanes)if(now-f.input<120)active++;
     gap=Math.Min(80,Math.Max(16,7*active)+(lag>=100?24:lag>=45?12:0));
     for(int i=0;i<9;i++){
       var f=lanes[i];if(f.value<0)continue;
       long left=f.output+gap-now;
       if(finish||left<=0)Write(i,now);
       else wait=Math.Min(wait,(int)left);
     }
     return wait;
   }
 }
 static readonly FaderStream stream=new FaderStream();
 static void ClearInput(){int raw;while(queue.TryDequeue(out raw)){}stream.Reset();}
 // Respect MIDI that arrived before the operator confirmed a new fader page.
 static void ApplyPages(int p,int f){
   int pendingInput=queue.Count,raw;
   for(int i=0;i<pendingInput && queue.TryDequeue(out raw);i++)Midi(raw);
   ChangePages(p,f);
 }
 static void ChangePages(int p,int f){
   if(cfg.linkPages){if(p!=bp)f=p;else p=f;}if(p==bp&&f==fp)return;ReleasePages(p,f);if(f!=fp){stream.Reset();ResetPick();synced=-1;}
   bp=p;fp=f;revision++;Save();if(syncPages)Mirror(p,f);
 }

 // Capture the connection generation before crossing threads. An edit
 // queued for a dead session must not run after automatic reconnection.
 static void Post(Action a){
   int id=Volatile.Read(ref connectionId);
   if(!connected)return;
   actions.Enqueue(delegate{if(id==connectionId && connected)a();});wake.Set();
 }
 
 // Both panels share one show-control gate. Release held actions and clear
 // pending input before changing modes. TEST still polls MA and allows
 // local navigation and Orca hardware centering.
 static void SetLive(bool enable){if(useOrca)A.Orca.Reset(true);if(dual)Deck<BSlot>.Arm();Deck<ASlot>.Arm();live=enable;last=live?Lang.T("Управление включено","Control enabled"):Lang.T("Без команд в MA2","No commands sent to MA2");}
 public static void Arm(){ResetPick();
   Release();ClearInput();incoming=outgoing=rateIn=rateOut=0;nextMetric=mono.ElapsedMilliseconds+1000;
 }
 public static int Tick(){
   if(done||reconnect)throw new OperationCanceledException();
   if(!connected)return 80;
   long now=mono.ElapsedMilliseconds;
   if(useApc&&now>=nextProbe){
     nextProbe=now+500;
     ProbeMidi();
   }
   Action act;while(actions.TryDequeue(out act))act();
   int raw;
   for(int count=0;count<512 && queue.TryDequeue(out raw);count++)Midi(raw);
   now=mono.ElapsedMilliseconds;
   if(shiftDown&&!layer&&now-shiftAt>=300)Layer(true);int wait=live?stream.Flush(now):100;if(!second&&useOrca)wait=Math.Min(wait,Orca.PumpInput(now));
   if(now>=nextMetric){rateIn=incoming;rateOut=outgoing;incoming=outgoing=0;nextMetric=now+1000;}
   return queue.IsEmpty?wait:0;
 }
 static int indicator=0,idlePct=20,runPct=100;
 static readonly string[] modes={Lang.T("Цвет MA • постоянный","MA color • steady"),Lang.T("Цвет MA • мигание","MA color • blink"),Lang.T("Зелёный • постоянный","Green • steady")};
 static int RGB(Item a,int mode,bool high){
 if(!a.run&&!a.used)return 0;
 int rgb;
 if(a.tint==null||a.tint.Length!=7||a.tint[0]!='#'||!int.TryParse(a.tint.Substring(1),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out rgb)||rgb==0||rgb==0xffff80||rgb==0x3d3d3d)rgb=0xffa000;
 if(a.run&&mode==2)rgb=0x00ff00;
 int r=rgb>>16,g=(rgb>>8)&255,b=rgb&255;
 int peak=Math.Max(r,Math.Max(g,b)),power=((a.run&&(mode!=1||high)?runPct:idlePct)*255+50)/100;
 return ((r*power+peak/2)/peak<<16)|((g*power+peak/2)/peak<<8)|(b*power+peak/2)/peak;}

 // Akai RGB SysEx only. One message paints an inclusive interval
 // of pad notes. Split each 8-bit component into two 7-bit data bytes.
 // The Orca encoder transport in Center.cs uses a different protocol.
 static byte[] Packet(int start,int end,int rgb){
 byte[] msg={240,71,127,79,36,0,8,(byte)start,(byte)end,0,0,0,0,0,0,247};
 for(int i=0;i<3;i++){int v=(rgb>>(16-i*8))&255;msg[9+i*2]=(byte)(v>>7);msg[10+i*2]=(byte)(v&127);}return msg;}
 static void OutputRGB(byte[] msg){
 int size=IntPtr.Size==8?120:64;
 IntPtr h=Marshal.AllocHGlobal(size+msg.Length);bool prepared=false;
 try{
 Marshal.Copy(new byte[size],0,h,size);
 IntPtr data=IntPtr.Add(h,size);Marshal.Copy(msg,0,data,msg.Length);
 Marshal.WriteIntPtr(h,data);Marshal.WriteInt32(h,IntPtr.Size,msg.Length);
 OutputOp("midiOutPrepareHeader");Check(midiOutPrepareHeader(output,h,size),"midiOutPrepareHeader");prepared=true;
 OutputOp("midiOutLongMsg");Check(midiOutLongMsg(output,h,size),"midiOutLongMsg");
 var watch=Stopwatch.StartNew();
 while(true){
 int code=midiOutUnprepareHeader(output,h,size);
 if(code==0){prepared=false;break;}
 if(code!=65)Check(code,"midiOutUnprepareHeader");
 if(watch.ElapsedMilliseconds>=500)throw new TimeoutException(Lang.T("APC не завершил передачу RGB. Проверь USB.","APC RGB transfer incomplete. Check USB."));
 Thread.Sleep(1);}
 }finally{
 if(prepared){midiOutReset(output);prepared=midiOutUnprepareHeader(output,h,size)!=0;}
 if(!prepared)Marshal.FreeHGlobal(h);}}

 public static readonly AutoResetEvent ledWake=new AutoResetEvent(false);
 static volatile int[] latest;
 public static Thread leds;

 // Build the entire desired LED frame, then hand it to the output
 // thread. Zero marks an unused entry; adding one makes actual black
 // representable. Pickup hints temporarily override executor colors.
 static void Publish(){
   int[] frame=new int[128];
   bool high=(Environment.TickCount&int.MaxValue)%800<400;
   for(int n=0;n<128;n++){
     if(n>=64&&(n<100||n>107)&&(n<112||n>119))continue;
     var b=Bind(n,layer);var x=Feedback(n,b);
     int m=b.light==Light.Общая?indicator:(int)b.light-1;
     frame[n]=n<64?RGB(x,m,high)+1:(x.run&&(m!=1||high)?2:1);
   }
   if(cfg.hints&&cfg.pickup&&!layer&&live)for(int j=0;j<9;j++){
    int d=Direction(j);if(d==0)continue;
    if(j==8)frame[d>0?118:119]=high?2:1;
    else if(!cfg.all&&!cfg.seven)frame[j+(d>0?8:0)]=high?0x10ffff+1:0xff6a00+1;
    else frame[j+100]=(Environment.TickCount&1023)<(d>0?230:770)?2:1;
   }
   latest=frame;ledWake.Set();
 }
 static void Paint(int[] frame){
   for(int n=0;n<128&&!done&&latest!=null;n++){
     int value=frame[n];
     if(value==0||prev[n]==value)continue;
     int end=n;
     if(n<64){
       while(end<63&&frame[end+1]==value)end++;
       OutputRGB(Packet(n,end,value-1));
     }else{
       OutputOp("midiOutShortMsg");
       Check(midiOutShortMsg(output,144+(n<<8)+((value-1)<<16)),"midiOutShortMsg");
     }
     for(int k=n;k<=end;k++)prev[k]=value;
     n=end;
   }
 }
 static void CloseOut(bool blank){
   ledReady=false;OutputOp("midiOutClose");
   if(output!=IntPtr.Zero){
     if(blank)for(int n=0;n<128;n++)if(prev[n]!=0&&midiOutShortMsg(output,144+(n<<8))!=0)break;
     midiOutReset(output);int err=midiOutClose(output);
     if(err!=0)TraceMidi("midiOutClose "+err);
     output=IntPtr.Zero;
   }
   Array.Clear(prev,0,128);OutputOp("");
 }
 static void LedLoop(){
   long probe=0,retry=0;
   try{
     while(!done){
       ledWake.WaitOne(300);
       if(done)break;
       var frame=latest;
       if(frame==null){if(output!=IntPtr.Zero)CloseOut(true);continue;}
       if(mono.ElapsedMilliseconds<retry)continue;
       try{

         if(output==IntPtr.Zero){
           OutputOp("midiOutOpen");
           IntPtr h;Check(midiOutOpen(out h,Find(false),IntPtr.Zero,IntPtr.Zero,0),"midiOutOpen");output=h;
           probe=0;
         }
         if(mono.ElapsedMilliseconds>=probe){
           OutputOp("midiOutGetID");int id;Check(midiOutGetID(output,out id),"midiOutGetID");
           if(Find(false)!=id)throw new IOException(Lang.T("Смена MIDI OUT","MIDI OUT changed"));
           probe=mono.ElapsedMilliseconds+1500;
         }
         Paint(frame);OutputOp("");if(!ledReady)TraceMidi("MIDI OUT frame OK");ledReady=true;
         
         ledWarning="";
       }catch(Exception e){
         ledWarning=Lang.T("Сбой подсветки: ","LED error: ")+e.Message;TraceMidi(ledWarning);
         CloseOut(false);retry=mono.ElapsedMilliseconds+1000;
       }
     }
   }finally{CloseOut(true);}
 }
 static int FaderCount(){
   int max=useApc?offset+9:1;if(!second&&useOrca)max=Math.Max(max,Orca.CountFaders());
   if(useApc)for(int j=0;j<9;j++){int i=MainRoute(j);if(i<90)max=Math.Max(max,i+1);}
   if(useApc)foreach(var b in cfg.keys)if(b!=null&&(b.type==Kind.Executor||b.type==Kind.Pause)&&b.num<=90)max=Math.Max(max,b.num);
   return ((max+14)/15)*15;
 }

 // UI pages and executor numbers are one-based. The Web Remote page
 // index and iExec are zero-based. The fader view starts at index 0,
 // the button view at 100. Combined executors can span several slots.
 static int Poll(bool pads,int page,int size){
 Send(new{requestType="playbacks",startIndex=new[]{pads?100:0},itemsCount=new[]{size},pageIndex=page-1,itemsType=new[]{pads?3:2},view=pads?3:2,execButtonViewMode=pads?2:1,buttonsViewMode=0,session,maxRequests=1});
 D a=null;
 var clock=Stopwatch.StartNew();
 // A session keepalive may ask for login even though the same session is still valid.
 // Playback, login and button replies share the socket and can arrive in either order.
 bool renewing=false,renewed=false;
 long deadline=3000;
 try{
   while(a==null||renewing){
     long left=deadline-clock.ElapsedMilliseconds;
     if(left<=0)throw new OperationCanceledException();
     D reply=Read((int)left,!renewing);
     if(reply.ContainsKey("session")&&T(reply,"session")!=session.ToString(CultureInfo.InvariantCulture))
       throw new IOException(Lang.T("Сессия Web Remote завершена или изменилась.","Web Remote session ended or changed."));
     if(true.Equals(reply.Get("forceLogin"))&&!renewing){
       if(!reply.ContainsKey("session")||renewed)throw new IOException(Lang.T("MA2 не подтвердила текущую сессию.","MA2 did not confirm the current session."));
       if(done||reconnect)throw new OperationCanceledException();
       renewing=true;deadline=Math.Min(3000,clock.ElapsedMilliseconds+1000);
       SendLogin();
     }
     if(renewing&&T(reply,"responseType")=="login"){
       try{LoginResult(reply);}catch(Refused){Step(4);throw;}
       renewing=false;renewed=true;deadline=3000;
     }
     if(reply.Get("itemGroups")!=null)a=reply;
   }
 }catch(OperationCanceledException){
   throw new TimeoutException(renewing?Lang.T("MA2 не подтвердила повторный вход за секунду.","MA2 did not confirm login within one second."):Lang.T("MA2 не прислала состояние экзекьюторов за 3 секунды.","No executor state from MA2 within 3 seconds."));
 }
 Measure((int)clock.ElapsedMilliseconds);
 int count=0;
 foreach(D group in (System.Collections.IEnumerable)a["itemGroups"])foreach(System.Collections.IEnumerable row in (System.Collections.IEnumerable)group["items"])foreach(D cell in row){
 int idx=Convert.ToInt32(cell["iExec"]);
 var blocks=Arr(cell,"executorBlocks");
 for(int k=0;k<Math.Max(1,Convert.ToInt32(cell["combinedItems"]));k++){
 int i=idx+k;if(i>=190||i<0)continue;
 var o=new Item();o.title=T(cell,"tt","t");o.id=(T(cell,"oType","t")+" "+T(cell,"oI","t")).Trim();
 o.run=Convert.ToInt32(cell["isRun"])!=0;o.used=o.title!=""||o.id!="";
 o.tint=T(cell,"bdC");var cues=Arr(Obj(cell,"cues"),"items");if(cues.Length>1){o.before=T(cues[0],"t");o.cue=T(cues[1],"t").Trim();if(cues.Length>2)o.after=T(cues[2],"t");}
 if(pads){var buttons=Arr(Obj(cell,"bottomButtons"),"items");if(buttons.Length>0)o.action=T(buttons[0],"n","t");}
 else if(blocks.Length>k){var b=blocks[k];o.valid=Obj(b,"fader").Get("v")!=null;o.level=Convert.ToDouble(Obj(b,"fader").Get("v"));for(int m=0;m<3;m++)o.keys[m]=T(b,"button"+(m+1),"t");}
 pending[i]=o;count++;
 }}return count;}
 static int roundRobin; class Item{public Item Copy(){return (Item)MemberwiseClone();}public string title="",id="",cue="",action="",tint=""; public bool used,run,valid; public string before="",after="";public double level;public string[] keys=new string[3];}
 static Item[] pending; static volatile Item[] items=Enumerable.Range(0,190).Select(x=>new Item()).ToArray();
 static int[] prev=new int[128];
 static int offset=6;
 static bool follow=true;

 // Stored fader routes: -1 follows the bank (or a legacy F9 override),
 // 0..89 select Exec 1..90, 90..104 select Speed Master 1..15,
 // 105 uses a template, 106 disables the lane. Shift uses cfg.alt.
 // An upper limit of zero can be intentional when the minimum is
 // negative. Older profiles also use zero for an unspecified limit.
 static int MainRoute(int j){int d=cfg.route[j];return d<0?(j==8&&!follow?target:offset+j):d;}
 static int Fader(int j){return layer?89+cfg.alt[j]:MainRoute(j);}
 static int Ceiling(int j){return layer?limit:cfg.maxima[j]!=0||cfg.minima[j]<0?cfg.maxima[j]:MainRoute(j)<90?100:j==8&&!follow?limit:240;}
 static int Floor(int j){return layer?0:cfg.minima[j];}
 static string Pattern(int j){return cfg.pattern[j]??template;}
 static string SendValue(int j,int v){int d=Fader(j);string a=Value(v,Ceiling(j),Floor(j));return d==106?Lang.T("Отключено","Disabled"):d<105?"SpecialMaster 3."+(d-89)+" At "+a:Pattern(j).Replace("{v}",a).Replace("{raw}",v.ToString());}
 public static int bp=4,fp=1,map=0,target=14,limit=240;
 static string template="SpecialMaster 3.1 At {v}",last=Lang.T("Ожидание MIDI","Waiting for MIDI");
 static string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Graphite.ini");

 static readonly string[] maps={Lang.T("Первые 8 из 10    ·    101–108","First 8 of 10    ·    101–108"),Lang.T("Последние 8 из 10    ·    103–110","Last 8 of 10    ·    103–110")};
 static int Pad(int n){return 100+2*map+(7-n/8)*10+n%8;}
 static int Exec(int n){return (n==118||n==119||n==122)?offset+8:n<16?offset+n%8:n<64?Pad(n):offset+n-100;}
 static int ButtonId(int n){return n==118?2:n==119?1:n<8?1:n<16?2:0;}
 static int Page(int n){return n>=16&&n<64?bp:fp;}
 static string Value(int v,int ceiling,int floor=0){return (floor+v*(ceiling-floor)/127.0).ToString("0.##",CultureInfo.InvariantCulture);}
 static HashSet<int> held=new HashSet<int>();
 static int[] pos=Enumerable.Repeat(-1,9).ToArray();
 static bool[] caught=new bool[9];
 static int synced=-1;
 static long[] moved=new long[9];
 static volatile bool layer;
 static bool shiftDown;
 static long shiftAt;
 static void Layer(bool on){if(layer==on)return;stream.Reset();layer=on;ResetPick();revision++;}
 static void ResetPick(){Array.Clear(caught,0,9);}
 static double Level(int j,int v){
 double d=v/127.0;switch(cfg.curve[j]){case 1:return d*d;case 2:return Math.Sqrt(d);case 3:return d*d*(3-2*d);default:return d;}}
 static int Scaled(int j,int v){return (int)Math.Round(Level(j,v)*127);}
 static double ExecLevel(int j,int v){return (Floor(j)+(Ceiling(j)-Floor(j))*Scaled(j,v)/127.0)/100.0;}

 // Pickup compares the transformed position to MA feedback in the
 // same normalized units. A narrowed range clamps the pickup target
 // to the nearest reachable endpoint. Accept either a close sample
 // or a crossing so fast movement cannot skip the pickup point.
 // Direct masters and commands lack this feedback and bypass pickup.
 static bool Move(int j,int v,long now){
 int old=pos[j],dest=Fader(j);pos[j]=v;
 if(!live||dest==106)return false;
 if(dest<90&&cfg.pickup){
 if(synced!=fp||!items[dest].valid||items[dest].level<0||items[dest].level>1)return false;
 double goal=Math.Max(Floor(j)/100.0,Math.Min(Ceiling(j)/100.0,items[dest].level));
 if(!caught[j]){
 double diff=ExecLevel(j,v)-goal;
 if(Math.Abs(diff)>.006&&(old<0||(ExecLevel(j,old)-goal)*diff>0))return false;
 caught[j]=true;}
 }
 moved[j]=now;stream.Put(j,Scaled(j,v),now);return true;}
 static int Direction(int j){
 int d=Fader(j);if(!cfg.pickup||caught[j]||pos[j]<0||d>=90||synced!=fp||!items[d].valid)return 0;
 double x=items[d].level-ExecLevel(j,pos[j]);return Math.Abs(x)<.006?0:x>0?1:-1;}
 static Dictionary<int,Item[]> extra=new Dictionary<int,Item[]>();
 static int PageKey(int p,bool pad){return p*2+(pad?1:0);}
 static int SevenNumber(int n){return cfg.continuous?101+(7-n/8)*8+n%8:Pad(n)+1;}

 // Custom bindings win over the layout. The second bank of 128 slots
 // holds Shift assignments. The physical matrix starts at the bottom,
 // whereas the first MA row is displayed at the top. In the shorter
 // layouts the lowest rows provide B2 and optionally B3 instead.
 static Binding Bind(int n,bool alt){
 var b=cfg.keys[n+(alt?128:0)];
 if(b!=null&&b.type!=Kind.Стандарт)return b;
 if(n>=112&&n<=117)return new Binding{type=Kind.Страница,num=n-111};
 bool square=n<64;int num=Exec(n)+1,k=ButtonId(n)+1;
 if(cfg.seven&&square&&n>=8){num=SevenNumber(n);k=1;}else if(square&&cfg.all){num=Pad(n)+1;k=1;}
 
 return new Binding{type=Kind.Executor,num=num,key=k,page=alt&&square&&(cfg.all||n>=(cfg.seven?8:16))?Math.Min(9999,bp+1):0};}
 static int Pg(Binding b){return b.page>0?b.page:b.num>100?bp:fp;}
 static string Command(Binding b){
 switch(b.type){
 case Kind.Macro:return "Go Macro "+b.num;
 case Kind.Sequence:return "Go Sequence "+b.num;
 case Kind.SpeedMaster:return "SpecialMaster 3."+b.num+" At "+b.amount;
 case Kind.RateMaster:return "SpecialMaster 4."+b.num+" At "+b.amount;
 case Kind.Learn:return "Learn SpecialMaster 3."+b.num;
 case Kind.Blackout:return "Blackout";
 case Kind.Pause:return "Pause Executor "+Pg(b)+"."+b.num;
 case Kind.Команда:return b.text;
 default:return "";}}
 static bool Navigation(Kind k){return k==Kind.Страница||k==Kind.Следующая||k==Kind.Предыдущая;}
 static string NavName(Binding b){
 string title=b.scope==1?Lang.T("Фейд.","Fad."):b.scope==2?Lang.T("Оба","Both"):Lang.T("Стр.","Pg.");
 return title+" "+(b.type==Kind.Следующая?"+":b.type==Kind.Предыдущая?"−":b.num.ToString());}
 static string LabelFor(Binding b){
 if(b.name!="")return b.name;
 if(Navigation(b.type))return NavName(b);
 if(b.type==Kind.Executor)return Pg(b)+"."+b.num+"  B"+b.key;
 if(b.type==Kind.Профиль)return b.text;
 if(b.type==Kind.Команда)return b.text;
 return Lang.Choice(b.type)+(b.type==Kind.Blackout||b.type==Kind.Отключено?"":" "+b.num);}
 static Item Feedback(int n,Binding b){
 Item x=null;
 if(b.type==Kind.Executor||b.type==Kind.Pause){
 Item[] data;
 if(Pg(b)==(b.num>100?bp:fp))x=items[b.num-1];
 else if(extra.TryGetValue(PageKey(Pg(b),b.num>100),out data))x=data[b.num-1];}
 if(x==null)x=new Item{used=b.type!=Kind.Отключено,run=b.type==Kind.Страница?(b.scope==1?fp==b.num:b.scope==2?bp==b.num&&fp==b.num:bp==b.num):pressed[n]};
 if(b.color!=""||b.name!=""){x=x.Copy();if(b.color!="")x.tint="#"+b.color.TrimStart('#');x.used=true;}
 return x;}
 static bool[] pressed=new bool[128];
 static Dictionary<int,Binding> presses=new Dictionary<int,Binding>();
 static void Dispatch(Binding b,bool down){
 if(b.type==Kind.Executor){Send(new{requestType="playbacks_userInput",cmdline="",execIndex=b.num-1,pageIndex=Pg(b)-1,buttonId=b.key-1,pressed=down,released=!down,type=0,session,maxRequests=0});return;}
 string cmd=down?Command(b):b.type==Kind.Команда?b.up:"";
 if(cmd!="")Send(new{command=cmd,session,requestType="command",maxRequests=0});}

 // Dispatch releases using the binding retained at press time, even
 // if the user has since changed the Shift layer. Page navigation
 // is local and also works in TEST. ReleasePages handles held Exec
 // buttons that follow the page being left before bp or fp changes.
 static void Key(int n,bool down){
 if(!down){pressed[n]=false;Binding old;if(presses.TryGetValue(n,out old)){presses.Remove(n);held.Remove(n);Dispatch(old,false);}return;}
 if(pressed[n])return;
 Binding b=Bind(n,layer);
 last=LabelFor(b);
 if(Navigation(b.type)){
 pressed[n]=true;
 int step=b.type==Kind.Следующая?1:b.type==Kind.Предыдущая?-1:0;
 int p=step==0?b.num:Math.Max(1,Math.Min(9999,bp+step));
 int f=step==0?b.num:Math.Max(1,Math.Min(9999,fp+step));
 ChangePages(b.scope==1?bp:p,b.scope==0?fp:f);return;}
 if(b.type==Kind.Профиль){Switch(b.text);return;}
 pressed[n]=true;
 if(!live||b.type==Kind.Отключено)return;
 held.Add(n);presses[n]=b;Dispatch(b,true);}
 static void ReleasePages(int p,int f){
 foreach(int n in held.ToArray()){
 Binding b=presses[n];
 if(b.type==Kind.Executor&&b.page==0&&(b.num>100?p!=bp:f!=fp))Key(n,false);
 }}
 static void Release(){
 foreach(int n in held.ToArray())Key(n,false);
 Array.Clear(pressed,0,128);shiftDown=false;Layer(false);}

 // APC note ranges: matrix 0..63, lower buttons 100..107, side keys
 // 112..119 and Shift 122. CC 48..56 are the nine faders. With the
 // second layer enabled, a Shift tap can still trigger its own key;
 // another control or the hold timeout activates the alternate layer.
 static void Midi(int raw){
 int mode=raw&240,n=(raw>>8)&127,v=(raw>>16)&127;
 long now=mono.ElapsedMilliseconds;
 if(mode==176&&n>=48&&n<=56){
 if(shiftDown)Layer(true);
 int j=n-48,ix=Fader(j);

 last="F"+(j+1)+"   "+(ix<90?"Exec "+fp+"."+(ix+1)+"   "+v+" / 127":SendValue(j,Scaled(j,v)));
 incoming++;Move(j,v,now);return;}
 if(mode!=144&&mode!=128)return;
 bool down=mode==144&&v>0;
 if(n>=64&&(n<100||n>107)&&(n<112||n>119)&&n!=122)return;
 if(n==122&&cfg.shift){
 if(down){if(!shiftDown){shiftAt=now;shiftDown=true;}}
 else if(shiftDown){bool tap=!layer&&now-shiftAt<300;shiftDown=false;Layer(false);if(tap){Key(n,true);Key(n,false);}}
 return;}
 if(shiftDown&&down)Layer(true);
 Key(n,down);}
 static int Number(string s,int min,int max){int x=int.Parse(s);if(x<min||x>max)throw new FormatException();return x;}
 static int Percent(string[] s,int idx,int fallback){int x;return s.Length>idx&&int.TryParse(s[idx],out x)&&x>=0&&x<=100?x:fallback;}
 public static void Load(){
 if(!File.Exists(file))return;
 try{var s=File.ReadAllLines(file);bp=Number(s[0],1,9999);fp=Number(s[1],1,9999);map=Number(s[2],0,3);if(s.Length<12&&map>=2)map=5-map;target=Number(s[3],0,105);limit=Number(s[4],1,9999);template=s[5];if(s.Length>6)int.TryParse(s[6],out indicator);if(indicator<0||indicator>2)indicator=0;if(target==105&&!Valid(template))throw new FormatException();idlePct=Percent(s,7,20);runPct=Percent(s,8,100);offset=s.Length>9&&s[9]=="1"?0:6;follow=s.Length>10?s[10]=="1":target==14;}
 catch{bp=4;fp=1;map=0;target=14;limit=240;template="SpecialMaster 3.1 At {v}";last=Lang.T("Сброс повреждённых настроек","Invalid settings reset");}}
 static bool Valid(string s){return s.Contains("{v}")||s.Contains("{raw}");}
 static readonly bool second=typeof(Slot)==typeof(BSlot);
 public static void StartLeds(){leds=new Thread(LedLoop){IsBackground=true};leds.Start();}
 public static void Shutdown(){
   try{if(ws!=null&&ws.State==WebSocketState.Open)Release();}catch{}
   held.Clear();presses.Clear();Array.Clear(pressed,0,128);shiftDown=layer=false;ResetPick();synced=-1;
   ClearInput();CloseMidi();items=Enumerable.Range(0,190).Select(x=>new Item()).ToArray();
   extra=new Dictionary<int,Item[]>();Array.Clear(pos,0,9);for(int i=0;i<9;i++)pos[i]=-1;
 }
 public static void FollowPages(int p,int f){if(bp==p&&fp==f)return;ReleasePages(p,f);if(f!=fp){stream.Reset();ResetPick();synced=-1;}bp=p;fp=f;revision++;Save();}
 public enum Kind { Стандарт,Executor,Macro,Sequence,SpeedMaster,RateMaster,Learn,Blackout,Pause,Команда,Профиль,Страница,Отключено,Следующая,Предыдущая }
 public enum Light { Общая,Постоянно,Мигание,Зелёный }
 public class Binding{
 public int scope{get;set;}
 [UiName("01   Действие","01   Action")]public Kind type{get;set;}
 [UiName("02   Подпись","02   Label")]public string name{get;set;}
 [UiName("03   Номер","03   Number"),UiHelp("Exec 1–90, 101–190, номер макроса, секвенции, мастера или страницы.","Exec 1–90 or 101–190, macro, sequence, master or page number.")]public int num{get;set;}
 [UiName("04   Страница","04   Page"),UiHelp("0 следует странице своего типа. Укажи номер, чтобы закрепить.","0 follows the current page. Enter a number to pin it.")]public int page{get;set;}
 [UiName("05   Кнопка B","05   Button B"),UiHelp("1, 2 или 3 для фейдерного Exec, 1 для кнопочного.","1, 2 or 3 for fader executors, 1 for button executors.")]public int key{get;set;}
 [UiName("06   Уровень","06   Level"),UiHelp("Значение At для Speed Master или Rate Master.","At value for Speed Master or Rate Master.")]public int amount{get;set;}
 [UiName("07   Команда / профиль","07   Command / profile")]public string text{get;set;}
 [UiName("08   При отпускании","08   On release"),UiHelp("Отдельная команда MA2 для действия «Команда».","Separate MA2 release command for the Command action.")]public string up{get;set;}
 [UiName("09   Цвет","09   Color"),UiHelp("RRGGBB или пусто для цвета MA2.","RRGGBB or blank for MA2 color.")]public string color{get;set;}
 [UiName("10   Индикация","10   LED mode")]public Light light{get;set;}
 public Binding(){name=text=up=color="";key=1;num=1;amount=100;}
 public void Check(){
 if(scope<0||scope>2||!Enum.IsDefined(typeof(Kind),type)||!Enum.IsDefined(typeof(Light),light)||name==null||text==null||up==null||color==null||num<1||num>99999||page<0||page>9999||key<1||key>3||amount<0||amount>9999)throw new Exception(Lang.T("Проверь поля назначения.","Check assignment fields."));
 if(color!=""&&!System.Text.RegularExpressions.Regex.IsMatch(color,"^#?[A-Fa-f0-9]{6}$"))throw new Exception(Lang.T("Пример цвета — FF9900","Color example: FF9900"));
 if((type==Kind.Executor||type==Kind.Pause)&&(num>190||num>90&&num<101||num>100&&key!=1))throw new Exception(Lang.T("Exec 1–90 или 101–190. Для кнопочного выбери B1.","Exec 1–90 or 101–190. Use B1 for button executors."));
 if((type==Kind.Learn||type==Kind.SpeedMaster||type==Kind.RateMaster)&&num>15||type==Kind.Страница&&num>9999)throw new Exception(Lang.T("Проверь номер.","Check the number."));
 if(type==Kind.Профиль)PathFor(text);
 if(type==Kind.Команда&&String.IsNullOrWhiteSpace(text))throw new Exception(Lang.T("Введи команду.","Enter a command."));
 }
 }
 public class Profile{
 public int buttons=4,faders=1,layout,bank=6,ninth=14,scale=240,led,idle=20,run=100;
 public string cmd="SpecialMaster 3.1 At {v}";
 public bool follows=true,pickup=true,hints=true,shift,all,seven,continuous,ma=true,touch,compact,linkPages;
 public int[] alt=Enumerable.Range(1,9).ToArray(),curve=new int[9];
 public int[] minima=new int[9];
 public int[] route=Enumerable.Repeat(-1,9).ToArray(),maxima=new int[9];
 public string[] pattern=new string[9];
 public Binding[] keys=new Binding[256];
 public void Validate(){
 if(all&&seven||buttons<1||buttons>9999||faders<1||faders>9999||layout<0||layout>3||!new[]{0,6,9}.Contains(bank)||ninth<0||ninth>105||scale<1||scale>9999||led<0||led>2||idle<0||idle>100||run<0||run>100||cmd==null||ninth==105&&!Valid(cmd)||keys==null||keys.Length!=256||curve==null||curve.Length!=9||curve.Any(x=>x<0||x>3)||alt==null||alt.Length!=9||alt.Any(x=>x<1||x>15))throw new FormatException(Lang.T("Неверный профиль","Invalid profile"));
 if(minima==null||minima.Length!=9||route==null||maxima==null||pattern==null||route.Length!=9||maxima.Length!=9||pattern.Length!=9)throw new FormatException(Lang.T("Фейдеры","Faders"));
 for(int i=0;i<9;i++)if(route[i]<-1||route[i]>106||minima[i]<-9999||maxima[i]>9999||minima[i]>9999||maxima[i]<-9999||route[i]<105&&minima[i]<0||maxima[i]!=0&&maxima[i]<=minima[i]||route[i]<90&&!(i==8&&route[i]<0&&!follows&&ninth>=90)&&(maxima[i]>100||minima[i]>=100)||route[i]==105&&!Valid(pattern[i]??cmd))throw new FormatException(Lang.T("Назначение F","Assignment F")+(i+1));
 foreach(var b in keys)if(b!=null)b.Check();
 }
 }
 static volatile Profile cfg=new Profile();
 static string folder=Path.Combine(root,"Profiles",second?"B":"A");
 static string active=Path.Combine(folder,"active.txt");
 static string profile="TOUR";
 static string PathFor(string n){
 if(String.IsNullOrWhiteSpace(n)||!System.Text.RegularExpressions.Regex.IsMatch(n,@"^[\p{L}\p{N}_ -]{1,48}$"))throw new FormatException(Lang.T("Имя профиля — буквы, цифры, пробел, дефис или подчёркивание.","Use letters, digits, spaces, hyphens or underscores for the profile name."));
 return Path.Combine(folder,n+".json");}

 // Validate before replacing a profile. Serialize to a sibling file
 // so the previous JSON stays intact until the replacement succeeds.
 // Keep enum ordinals stable: saved bindings use numeric values.
 static void WriteProfile(string name,Profile x){
 string path=PathFor(name);x.Validate();var data=new JavaScriptSerializer().Serialize(x);
 File.WriteAllText(path+".tmp",data);
 if(File.Exists(path))File.Replace(path+".tmp",path,null);else File.Move(path+".tmp",path);}
 static Profile ReadProfile(string path){
 if(new FileInfo(path).Length>524288)throw new FormatException(Lang.T("Слишком большой профиль","Profile too large"));
 var x=new JavaScriptSerializer().Deserialize<Profile>(File.ReadAllText(path));x.Validate();return x;}
 static void CaptureConfig(){
 cfg.buttons=bp;cfg.faders=fp;cfg.layout=map;cfg.bank=offset;cfg.ninth=target;cfg.follows=follow;cfg.scale=limit;cfg.led=indicator;cfg.idle=idlePct;cfg.run=runPct;cfg.cmd=template;}
 static void Save(){
 try{CaptureConfig();WriteProfile(profile,cfg);File.WriteAllText(active,profile);}
 catch(Exception e){last=Lang.T("Ошибка записи. ","Write error. ")+e.Message;}}
 static void Apply(string name,Profile x){
 Release();ClearInput();ResetPick();synced=-1;revision++;profile=name;cfg=x;
 bp=x.buttons;fp=x.linkPages?bp:x.faders;map=x.layout%2;offset=x.bank;target=x.ninth;follow=x.follows;limit=x.scale;indicator=x.led;idlePct=x.idle;runPct=x.run;template=x.cmd;last=Lang.T("Профиль ","Profile ")+name;
 File.WriteAllText(active,name);if(connected&&syncPages)Mirror(bp,fp);}
 static void Switch(string name){try{var x=ReadProfile(PathFor(name));Apply(name,x);}catch(IOException e){last=e.Message;}catch(Exception e){last=e.Message;}}
 public static void Init(){
 Directory.CreateDirectory(folder);Load();if(second){offset=9;target=17;follow=true;bp=2;}
 CaptureConfig();if(!File.Exists(PathFor("TOUR")))WriteProfile("TOUR",cfg);
 foreach(var name in new[]{"STANDALONE","FULL","BUSKING","TIMECODE","CLUB"}){
 if(File.Exists(PathFor(name)))continue;
 var x=new Profile();
 if(name=="STANDALONE"){x.bank=0;x.buttons=1;}
 if(name=="FULL"){x.bank=9;x.ninth=17;x.faders=2;}
 if(name=="BUSKING"){x.all=true;x.shift=true;}
 if(name=="TIMECODE"){x.buttons=6;x.idle=12;}
 if(name=="CLUB"){x.shift=true;x.led=1;x.ninth=90;x.follows=false;}
 WriteProfile(name,x);}
 try{string n=File.Exists(active)?File.ReadAllText(active):"TOUR";Apply(n,ReadProfile(PathFor(n)));}
 catch{profile=Lang.T("Восстановление","Recovery");last=Lang.T("Профиль не прочитан. Загружены настройки INI.","Could not read profile. Loaded INI settings.");}
 }
 static ConcurrentQueue<Action> actions=new ConcurrentQueue<Action>();
 static System.Threading.Tasks.Task<Exception> probeJob;
 static void ProbeMidi(){
   InputOp("midiInGetID");
   probeJob=System.Threading.Tasks.Task.Run<Exception>(delegate{
     try{VerifyInput();return null;}catch(Exception ex){return ex;}
   });
   if(!probeJob.Wait(1500)){Step(0);throw new IOException(Lang.T("MIDI IN не отвечает. Проверь USB и MidiSrv.","MIDI IN is not responding. Check USB and MidiSrv."));}
   InputOp("");
   if(probeJob.Result!=null){Step(0);throw probeJob.Result;}
 }
 static void VerifyInput(){



   int id;Check(midiInGetID(input,out id),"midiInGetID");
     if(Find(true)!=id)throw new IOException(Lang.T("Смена MIDI IN","MIDI IN changed"));

 }
 public static void OpenMidi(){

   Step(0);
   foreach(string suffix in new[]{"","-1.2","-1.3","-1.4","-1.5","-1.6","-1.7","-1.8","-1.8.1","-1.8.2","-2.2"})
     if(Process.GetProcessesByName(Hub.LegacyApp+suffix).Length>0)throw new Refused(Lang.T("Закрой предыдущую Graphite и нажми «Повторить».","Close the previous Graphite and click Retry."));

   InputOp("midiInOpen");
   try{
     IntPtr h;Check(midiInOpen(out h,Find(true),cb,IntPtr.Zero,196608),"midiInOpen");input=h;
     InputOp("midiInStart");Check(midiInStart(input),"midiInStart");
   }finally{InputOp("");}
 }
 static void CloseMidi(){
   latest=null;ledWake.Set();
   if(probeJob!=null){probeJob.Wait();probeJob=null;InputOp("");}
   if(input!=IntPtr.Zero){
     InputOp("midiInStop");midiInStop(input);InputOp("midiInClose");
     int err=midiInClose(input);if(err!=0)TraceMidi("midiInClose "+err);
     input=IntPtr.Zero;InputOp("");
   }
 }

 // A poll may pump input and change revision. Discard its stale
 // snapshot instead of showing the old page under the new labels.
 // Poll the primary pages every cycle and rotate through additional
 // pinned pages one at a time to bound traffic on the shared socket.
 public static void RefreshData(){
   int rev=revision;
   if(!useApc)Orca.SelectPollingPages();
   pending=new Item[190];
   for(int j=0;j<190;j++)pending[j]=new Item();
   int f=Poll(false,fp,FaderCount());if(rev!=revision)return;
   int b=Poll(true,bp,90);if(rev!=revision)return;
   if(f==0||b==0)throw new IOException(Lang.T("MA2 вернула пустые данные Exec.","MA2 returned empty Exec data."));
   items=pending;synced=fp;
   if(useApc)for(int j=0;j<9;j++){
     int dest=Fader(j);
     if(dest<90&&caught[j]&&mono.ElapsedMilliseconds-moved[j]>420&&Math.Abs(items[dest].level-ExecLevel(j,pos[j]))>.025)caught[j]=false;}
   var pages=new HashSet<int>();
   if(!second&&useOrca)Orca.Pages(pages);
   if(useApc)for(int i=0;i<128;i++){
     Binding k=Bind(i,layer);
     if((k.type==Kind.Executor||k.type==Kind.Pause)&&Pg(k)!=(k.num>100?bp:fp))pages.Add(PageKey(Pg(k),k.num>100));}
   if(pages.Count>0){
     int q=pages.ElementAt((roundRobin++&int.MaxValue)%pages.Count);
     pending=Enumerable.Range(0,190).Select(x=>new Item()).ToArray();
     Poll((q&1)==1,q/2,90);if(rev!=revision)return;
     var tmp=extra.Where(k=>pages.Contains(k.Key)).ToDictionary(k=>k.Key,k=>k.Value);
     tmp[q]=pending;extra=tmp;
   }
   if(!second&&useOrca)Orca.FeedbackNow();if(useApc)Publish();
 }

 // A fresh connection starts in TEST. Publish connected only after
 // the first playback refresh. A refused login waits for manual retry;
 // transient failures use a bounded delay. On teardown release held
 // controls while the WebSocket is still available, then close ports.
 static void Run(){
   int failures=0;
   while(!done){
     reconnect=false;retryText="";stage=-1;detail="";status=Lang.T("Подключение…","Connecting…");manual=false;
     lag=-1;rateIn=rateOut=incoming=outgoing=0;
     int delay=0;
     try{
       if(!configBroken&&link.user=="")throw new Refused(Lang.T("Открой grandMA2 в верхней панели и укажи данные Web Remote.","Open MA2 offline in the top bar and enter Web Remote credentials."));
       if(configBroken)throw new Refused(Lang.T("Не удалось прочитать подключение. Открой «Связь» и сохрани параметры.","Could not read connection settings. Open Connection and save them again."));
       if(useApc)OpenMidi();if(dual)Deck<BSlot>.OpenMidi();Connect();
       long heartbeat=mono.ElapsedMilliseconds+1200;
       while(!done&&!reconnect){
         int rev=revision;
         RefreshData();if(dual)Deck<BSlot>.RefreshData();
         if(rev!=revision)continue;
         if(done||reconnect)break;
         if(!connected){
           if(useApc)ProbeMidi();ClearInput();if(dual){Deck<BSlot>.ProbeMidi();Deck<BSlot>.Arm();}TraceMidi("Exec levels "+items.Take(FaderCount()).Count(x=>x.valid)+" of "+FaderCount()+", normalized "+items.Take(FaderCount()).All(x=>!x.valid||x.level>=0&&x.level<=1));failures=0;
           nextProbe=mono.ElapsedMilliseconds+500;nextMetric=mono.ElapsedMilliseconds+1000;
           last=Lang.T("Ожидание MIDI","Waiting for MIDI");status=(useApc?"APC mini mk2":"Orca PAD48")+"    /    MA2 online";stage=6;
           Interlocked.Increment(ref connectionId);connected=true;TraceMidi(useApc?"MIDI IN + MA2 OK / TEST":"ORCA only / MA2 OK / TEST");
         }
         if(mono.ElapsedMilliseconds>=heartbeat){Send(new{session});heartbeat=mono.ElapsedMilliseconds+1200;}
         long end=mono.ElapsedMilliseconds+95;
         while(rev==revision&&!done&&!reconnect){
           int left=Pump();
           int remaining=(int)(end-mono.ElapsedMilliseconds);
           if(remaining<=0)break;
           wake.WaitOne(Math.Min(left,remaining));
         }
       }
     }catch(Exception e){
       if(!done&&!reconnect){
         if(stage==6)Step(e is WebSocketException||ws==null||ws.State!=WebSocketState.Open?2:5);
         var message=e.Message;
         if(stage==2)message=Lang.T("Нет связи с ","Cannot reach ")+link.ip+Lang.T(". Проверь onPC, сеть и адрес.",". Check onPC, network and address.");
         else if(e is OperationCanceledException)message=Lang.T("Истекло время ожидания ответа MA2.","MA2 response timed out.");
         manual=e is Refused;
         delay=e is Busy?15:Math.Min(10,2<<Math.Min(failures++,3));
         detail=message;status=message;TraceMidi("stage "+stage+" "+message);
       }
     }finally{
       try{if(useOrca)Orca.Reset(ws!=null&&ws.State==WebSocketState.Open);}catch{}live=false;connected=false;Interlocked.Increment(ref connectionId);
       try{if(ws!=null&&ws.State==WebSocketState.Open)Release();}catch{}held.Clear();
       ClearInput();Action act;while(actions.TryDequeue(out act)){}
       if(dual)Deck<BSlot>.Shutdown();Disconnect();if(useApc)Shutdown();
       items=Enumerable.Range(0,190).Select(x=>new Item()).ToArray();
     }
     long retryAt=mono.ElapsedMilliseconds+delay*1000;
     while(!done&&!reconnect){
       int seconds=(int)((retryAt-mono.ElapsedMilliseconds+999)/1000);
       if(!manual&&seconds<=0)break;
       retryText=manual?Lang.T("После исправления нажми «Повторить»","Click Retry after fixing the issue"):Lang.T("Повтор через ","Retry in ")+seconds+Lang.T(" с"," s");
       wake.WaitOne(250);
     }
     if(reconnect)failures=0;
   }
 }
 public static Thread worker;
 public static void Start(){
   TraceMidi("Start / APC="+useApc+" ORCA="+useOrca);if(useApc)StartLeds();if(dual)Deck<BSlot>.StartLeds();
   worker=new Thread(Run){IsBackground=true};worker.Start();
 }
 static Color C(string hex){return ColorTranslator.FromHtml("#"+hex);}
 public partial class Window:Form{
 Button mode,config,pin,apply,network;
 GraphNumber pads,fades;
 Label info;
 bool editing;
 Font small=new Font("Segoe UI",8f),bold=new Font("Segoe UI",10f,FontStyle.Bold);
 public Window(){
 Text="Graphite   /   APC   /   v2.13    /    grandMA2 onPC";UI.Init(this);DoubleBuffered=true;KeyPreview=true;MainDeck=this;
 pads=new GraphNumber{Font=UI.body,Minimum=1,Maximum=9999,Value=bp};fades=new GraphNumber{Font=UI.body,Minimum=1,Maximum=9999,Value=fp};Controls.Add(pads);Controls.Add(fades);
 pads.ValueChanged+=delegate{if(!sync)editing=true;};fades.ValueChanged+=delegate{if(!sync)editing=true;};
 apply=B(this,Lang.T("Сменить","Apply"),446,10,92,delegate{int p=(int)pads.Value,f=(int)fades.Value;editing=false;Post(delegate{ApplyPages(p,f);});});
 config=B(this,Lang.T("Настройки","Settings"),548,10,112,Settings);
 pin=B(this,Lang.T("Поверх","On top"),670,10,94,delegate{TopMost=!TopMost;((GraphButton)pin).Lit=TopMost;pin.Invalidate();});
 mode=B(this,"TEST   F9",774,10,120,Toggle);if(!second&&useOrca)swap=B(this,"⇄   Orca",0,0,90,delegate{Orca.ShowPanel();});
 network=B(this,"grandMA2",0,0,168,Connection);
 info=L(this,"",0,0,400);info.BackColor=UI.top;info.Font=UI.body;info.UseMnemonic=false;
 var timer=new System.Windows.Forms.Timer();timer.Interval=120;timer.Tick+=delegate{Sync();Invalidate();};timer.Start();
 Install();Resize+=delegate{if(WindowState!=FormWindowState.Minimized)Place();};Place();FormClosing+=delegate(object o,FormClosingEventArgs e){if(second&&!done){e.Cancel=true;WindowState=FormWindowState.Minimized;}else{done=true;wake.Set();}};KeyUp+=delegate(object o,KeyEventArgs e){if(e.KeyCode==Keys.F9){e.Handled=true;Toggle();}if(e.KeyCode==Keys.F11)Full();if(e.KeyCode==Keys.Escape){if(full)Full();else Close();}};
 }
 bool sync;
 string lastWarn=""; int seenFader=-1;
 public void Sync(){
 SyncTools();sync=true;if(!editing){pads.Value=bp;fades.Value=fp;}sync=false;
 apply.Enabled=editing&&connected;config.Enabled=connected&&!live;mode.Text=!connected?Lang.T("Повторить","Retry"):live?"LIVE   F9":"TEST   F9";mode.BackColor=C(live?"B03B32":"494400");
 ((GraphButton)network).Online=connected;network.Text=connected?"grandMA2    "+lag+Lang.T(" мс"," ms"):"MA2 offline";
 network.BackColor=C(!connected?"8A4F24":lag>=100?"734731":"000000");
 if(connected&&!live&&rateIn>0&&seenFader!=connectionId){seenFader=connectionId;TraceMidi("TEST fader input OK, events/s "+rateIn);}
 string warn=Warning();
 if(warn!=""&&warn!=lastWarn)TraceMidi(warn);
 lastWarn=warn;
 string shown=warn==""?status:warn;
 string caption="Graphite   /   APC   /   v2.13   /   "+(second?"B":"A")+"   /   "+(live?"LIVE":"TEST")+"   /   "+shown;if(Text!=caption)Text=caption;info.Text=shown+(connected?"      •      "+last:retryText==""?"":"    •    "+retryText);info.ForeColor=connected&&warn==""?UI.text:UI.orange;}
 void Toggle(){if(!connected){Retry();return;}if(mode.Text==Lang.T("Повторить","Retry"))return;bool enable=!live;Post(delegate{if(enable!=live)SetLive(enable);});}
 public void Connection(){ConnectionFor(this);}
 public static void ConnectionFor(Form owner){
 var bold=UI.strong;var small=UI.tiny;
   using(var d=new Form{Text=Lang.T("Graphite 2.13   /   Связь с grandMA2","Graphite 2.13   /   grandMA2 connection"),Font=owner.Font,BackColor=owner.BackColor,ForeColor=owner.ForeColor,ClientSize=new Size(572,579),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
     var head=L(d,"",20,10,530);head.Font=new Font("Segoe UI",9,FontStyle.Bold);
     var labels=new Label[6];
     for(int i=0;i<6;i++){
       var l=L(d,"",20+(i%2)*271,48+(i/2)*34,261);
       l.BackColor=C("080808");labels[i]=l;
     }
     var why=L(d,"",20,151,534);why.Height=44;why.UseMnemonic=false;
     var perf=L(d,"",20,200,536);perf.Font=bold;
     var pace=L(d,"",20,228,536);pace.ForeColor=C("DADADA");
     var line=L(d,"",20,269,532);line.Height=1;line.BackColor=C("2B4458");
     L(d,Lang.T("Подключение","Connection"),20,281,246).Font=bold;
     L(d,"IP grandMA2",20,317,173);L(d,Lang.T("Пользователь","Username"),20,354,173);L(d,Lang.T("Пароль","Password"),20,391,173);
     var ip=new TextBox{BackColor=UI.dark,ForeColor=UI.text,Text=link.ip,MaxLength=15,Bounds=new Rectangle(190,317,359,26)};
     var name=new TextBox{BackColor=UI.dark,ForeColor=UI.text,Text=link.user,MaxLength=100,Bounds=new Rectangle(190,354,359,26)};
     var pwd=new TextBox{BackColor=UI.dark,ForeColor=UI.text,UseSystemPasswordChar=true,MaxLength=250,Bounds=new Rectangle(190,391,359,26)};
     d.Controls.AddRange(new Control[]{ip,name,pwd});
     var hint=L(d,Lang.T("Первый вход требует пароля. Затем пустое поле сохраняет его.","Enter a password on first login. Leave blank to keep it."),190,416,367);hint.ForeColor=C("DADADA");hint.Font=small;
     var note=L(d,Lang.T("Адрес и вход сохраняются только для твоей учётной записи Windows.\nWeb Remote работает без шифрования. Используй доверенную сеть.","Connection details are saved for your Windows account only.\nWeb Remote is unencrypted. Use a trusted network."),20,449,536);
     note.Font=small;note.ForeColor=C("EDBD79");note.Height=48;
     var reset=B(d,Lang.T("Локальный IP","Local IP"),20,518,125,delegate{ip.Text="127.0.0.1";});
     var close=B(d,Lang.T("Закрыть","Close"),157,518,98,delegate{d.Close();});
     d.CancelButton=close;
     var save=B(d,Lang.T("Сохранить и подключить","Save and connect"),280,518,270,delegate{
       if(live)return;
       if(!Link.Address(ip.Text.Trim())){MessageBox.Show(d,Lang.T("Введи IPv4, например 127.0.0.1, без порта.","Enter an IPv4 address without a port, e.g. 127.0.0.1."));return;}
       if(name.Text.Trim()==""||name.Text.Contains("\n")||name.Text.Contains("\r")){MessageBox.Show(d,Lang.T("Проверь имя пользователя MA2.","Check the MA2 username."));return;}
       if(pwd.Text.Length==0&&link.secret==""){MessageBox.Show(d,Lang.T("Введи пароль Web Remote.","Enter the Web Remote password."));return;}
       var next=new Link{ip=ip.Text.Trim(),user=name.Text.Trim(),secret=pwd.Text.Length==0?link.secret:Link.Digest(pwd.Text)};
       try{next.Store();}catch{MessageBox.Show(d,Lang.T("Не удалось сохранить параметры в профиле Windows. Проверь доступ к LocalAppData.","Could not save Windows user settings. Check LocalAppData permissions."));return;}
       link=next;configBroken=false;Retry();d.Close();
     });
     Action draw=delegate{
       bool ok=connected,locked=live;int s=stage;
       head.Text=(locked?"LIVE":"TEST")+"    /    "+(ok?Lang.T("На связи с ","Connected to ")+link.ip:retryText==""?Lang.T("Подключение к ","Connecting to ")+link.ip:retryText);
       string warning=useApc?Warning():Orca.InputReady?"":Lang.T("Нет MIDI IN Orca. Проверь USB.","No Orca MIDI IN. Check USB.");
       for(int i=0;i<6;i++){
         if(!useApc&&i<2){
 bool good=i==0?Orca.InputReady:Orca.OutputReady;
 labels[i].Text="   ORCA   "+steps[i]+(good?"   OK":i==0?"   …":"   —");
 labels[i].ForeColor=good?UI.green:UI.dim;continue;}
 if(i==1||i==0&&inOp!=""&&warning!=""){
           bool bad=i==0||ledWarning!=""||warning.StartsWith(Lang.T("Подсветка","LED"));
           bool ready=i==1&&ledReady&&!bad;
           labels[i].Text="   "+steps[i]+(bad?Lang.T("   сбой","   failed"):ready?"   OK":"   …");
           labels[i].ForeColor=C(bad?"FFAC7A":ready?"82E5C8":"829BB1");continue;
         }
         bool fail=i==s&&detail!="";
         labels[i].Text="   "+(i<s?"✓  ":fail?"×  ":"·   ")+steps[i]+(i<s?"   OK":fail?Lang.T("   сбой","   failed"):i==s?"   …":"");
         labels[i].ForeColor=C(i<s?"82E5C8":fail?"FFAC7A":"829BB1");
       }
       why.ForeColor=C(detail==""?"AFCDD9":"FFBD84");
       why.Text=warning!=""?warning:detail!=""?detail:!ok?Lang.T("Проверяем MIDI и доступ к MA2…","Checking MIDI and MA2 access…"):locked?Lang.T("Для изменения подключения закрой это окно и перейди в TEST.","Close this dialog and switch to TEST to edit connection settings."):Lang.T("Можно проверить MIDI. Чтобы включить LIVE, закрой это окно и нажми F9.","Check MIDI input. Close this dialog and press F9 to enable LIVE.");
       perf.Text=!useApc?Orca.PortStatus:Lang.T("Фейдеры за секунду      MIDI   ","Faders per second      MIDI   ")+(ok?rateIn+"":"—")+"      →      MA2   "+(ok?rateOut+"":"—");
       pace.Text=!useApc?Lang.T("Ответ MA2   ","MA2 latency   ")+(ok?lag+Lang.T(" мс"," ms"):"—"):Lang.T("Ответ MA2   ","MA2 latency   ")+(ok?lag+Lang.T(" мс"," ms"):"—")+Lang.T("        /        Интервал фейдеров   ","        /        Fader interval   ")+(ok&&locked?gap+Lang.T(" мс"," ms"):Lang.T("авто","auto"));
       ip.Enabled=name.Enabled=pwd.Enabled=reset.Enabled=save.Enabled=!locked;
     };
     using(var timer=new System.Windows.Forms.Timer{Interval=200}){
       timer.Tick+=delegate{draw();};draw();timer.Start();

       d.ShowDialog(owner);
     }
   }
 }
 static Label L(Control p,string name,int x,int y,int w){var a=new Label{Text=name,AutoEllipsis=true,Bounds=new Rectangle(x,y,w,26),TextAlign=ContentAlignment.MiddleLeft};p.Controls.Add(a);return a;}
 static NumericUpDown N(Control p,int x,int y,int v,int max){var a=new NumericUpDown{BackColor=UI.dark,ForeColor=UI.text,Minimum=1,Maximum=max,Value=v,Bounds=new Rectangle(x,y,74,28)};p.Controls.Add(a);return a;}
 static Button B(Control p,string name,int x,int y,int w,Action action){var a=new GraphButton{Text=name,Bounds=new Rectangle(x,y,w,35),FlatStyle=FlatStyle.Flat,BackColor=C("000000"),ForeColor=Color.White};UI.Key(a);a.Click+=delegate{action();};p.Controls.Add(a);return a;}
 static ComboBox Combo(Control p,int y,string[] s,int i){var a=new ComboBox{BackColor=UI.dark,ForeColor=UI.text,FlatStyle=FlatStyle.Flat,DropDownStyle=ComboBoxStyle.DropDownList,Bounds=new Rectangle(190,y,285,30),MaxDropDownItems=14};a.Items.AddRange(s);a.SelectedIndex=i;p.Controls.Add(a);return a;}
 static NumericUpDown Brightness(Form d,string label,int y,int value){
 L(d,label,20,y,167);
 var track=new TrackBar{Minimum=0,Maximum=100,TickStyle=TickStyle.None,Value=value,Bounds=new Rectangle(181,y,195,32),LargeChange=5};
 d.Controls.Add(track);var box=N(d,382,y,1,100);box.Minimum=0;box.Value=value;L(d,"%",459,y,24);
 track.ValueChanged+=delegate{box.Value=track.Value;};box.ValueChanged+=delegate{track.Value=(int)box.Value;};return box;}
 public void Settings(){
 using(var d=new Form{Text=Lang.T("Graphite   /   Настройки в TEST","Graphite   /   TEST settings"),Font=Font,BackColor=BackColor,ForeColor=ForeColor,ClientSize=new Size(500,500),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,MinimizeBox=false}){
 L(d,Lang.T("Диапазон фейдеров","Fader bank"),20,14,167);var bank=Combo(d,14,new[]{"Exec 1–9","Exec 7–15","Exec 10–18"},offset==0?0:offset==6?1:2);
 L(d,Lang.T("Матрица","Matrix"),20,52,167);
 var matrix=Combo(d,52,new[]{Lang.T("48 пэдов + B3 и B2","48 pads + B3 and B2"),Lang.T("56 пэдов + B2","56 pads + B2"),Lang.T("64 пэда","64 pads")},cfg.all?2:cfg.seven?1:0);
 L(d,Lang.T("Раскладка","Layout"),20,90,167);var m=Combo(d,90,maps,map);
 var preview=L(d,"",20,134,458);preview.ForeColor=UI.orange;
 var hint=L(d,"",20,170,458);
 L(d,Lang.T("ПКМ на кнопке или фейдере — своё назначение.","Right-click a button or fader to assign it."),20,215,462);
 L(d,Lang.T("Подхват, кривые и Shift — в меню «Фейдеры».","Pickup, curves and Shift are in the Faders menu."),20,249,462);
 Action update=delegate{
 int k=matrix.SelectedIndex;
 if(k==1&&m.Items.Count==2)m.Items.Add(Lang.T("Подряд    ·    101–156","Sequential    ·    101–156"));
 if(k!=1&&m.Items.Count==3){if(m.SelectedIndex==2)m.SelectedIndex=map;m.Items.RemoveAt(2);}
 int start=m.SelectedIndex==1?103:101,end=start+(5+k)*(m.SelectedIndex==2?8:10);
 preview.Text=(6+k)+" × 8     "+start+"–"+(start+7)+"   ···   "+end+"–"+(end+7);
 hint.Text=k==0?Lang.T("Снизу вверх     B1   /   B2   /   B3","Bottom up     B1   /   B2   /   B3"):k==1?Lang.T("Снизу вверх     B1   /   B2","Bottom up     B1   /   B2"):Lang.T("B1 под матрицей    ·    все 64 пэда на странице кнопок","B1 below matrix    ·    all 64 pads on the button page");};
 matrix.SelectedIndexChanged+=delegate{update();};m.SelectedIndexChanged+=delegate{update();};update();if(cfg.seven&&cfg.continuous)m.SelectedIndex=2;
 L(d,Lang.T("Запуск пэда","Active pad"),20,298,167);var lights=Combo(d,298,modes,indicator);
 var dim=Brightness(d,Lang.T("В ожидании","Idle"),344,idlePct);
 var bright=Brightness(d,Lang.T("При запуске","Active"),391,runPct);
 B(d,Lang.T("Отмена","Cancel"),220,446,110,delegate{d.Close();});
 B(d,Lang.T("Сохранить","Save"),340,446,135,delegate{
 int idle=(int)dim.Value,active=(int)bright.Value,light=lights.SelectedIndex,start=bank.SelectedIndex==2?9:bank.SelectedIndex*6,layout=m.SelectedIndex==2?map:m.SelectedIndex,k=matrix.SelectedIndex;
 bool contiguous=m.SelectedIndex==2;
 Post(delegate{if(!live){Release();revision++;ResetPick();synced=-1;stream.Reset();idlePct=idle;runPct=active;indicator=light;cfg.all=k==2;cfg.seven=k==1;cfg.continuous=contiguous;map=layout;offset=start;Save();}});d.Close();});d.ShowDialog(this);}}
 static void Box(Graphics g,int x,int y,int w,int h,string color){using(var b=new SolidBrush(C(color)))g.FillRectangle(b,x,y,w,h);}
 void Txt(Graphics g,int x,int y,int w,int h,string text,string color,bool strong=false){
 TextRenderer.DrawText(g,text,strong?bold:small,new Rectangle(x,y,w,h),C(color),TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding);}
 Button prof,opts,view,touch,shift;
 bool full;FormWindowState was;Rectangle bounds;
 int mouse=-1;bool editLayer;
 Dictionary<int,Rectangle> zones=new Dictionary<int,Rectangle>();
 ToolTip keyTooltip=new ToolTip{AutoPopDelay=10000,InitialDelay=380};
 protected override void OnMouseMove(MouseEventArgs e){
 base.OnMouseMove(e);string hint="";
 foreach(var zone in zones)if(zone.Value.Contains(e.Location)){
 int n=zone.Key;var b=Bind(n,AltView);var a=Feedback(n,b);
 hint=String.Join(Environment.NewLine,new[]{LabelFor(b),a.title,a.before,"› "+a.cue,a.after}.Where(x=>!String.IsNullOrWhiteSpace(x)&&x!="› "));break;}
 if(hint!=keyTooltip.GetToolTip(this))keyTooltip.SetToolTip(this,hint);}
 void Full(){
 if(!full){was=WindowState;bounds=Bounds;WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.None;WindowState=FormWindowState.Maximized;}
 else{WindowState=FormWindowState.Normal;FormBorderStyle=FormBorderStyle.Sizable;Bounds=bounds;WindowState=was;}full=!full;}
 void Install(){
 prof=B(this,Lang.T("Профили","Profiles"),14,51,174,Profiles);
 opts=B(this,Lang.T("Фейдеры","Faders"),194,51,121,Options);
 view=B(this,Lang.T("Вид","View"),321,51,116,Views);
 touch=B(this,Lang.T("Касания","Touch"),443,51,144,delegate{if(!live)Post(delegate{if(!live){cfg.touch=!cfg.touch;Save();}});});
 shift=B(this,"Shift",593,51,135,delegate{if(!live){editLayer=!editLayer;Invalidate();}});
 fullButton=B(this,"F11",734,51,53,Full);
 device=B(this,"Akai "+(second?"B":"A"),793,51,112,DevicesMenu);
 MouseCaptureChanged+=delegate{if(!Capture)Up();};Deactivate+=delegate{Up();};
 }
 void SyncTools(){
 prof.Text=profile+"  ▾";prof.Enabled=opts.Enabled=touch.Enabled=!live&&connected;
 touch.Text=Lang.T("Касания","Touch");((GraphButton)touch).ToggleStyle=true;((GraphButton)touch).Lit=cfg.touch;touch.Invalidate();touch.BackColor=C(cfg.touch?"99562A":"000000");
 shift.Visible=cfg.shift;shift.Enabled=cfg.shift&&!live;shift.Text=AltView?Lang.T("Слой 2","Layer 2"):Lang.T("Слой 1","Layer 1");
 if(live||!cfg.shift)editLayer=false;
 view.Text=cfg.ma?"MA2  ▾":Lang.T("Вид  ▾","View  ▾");}
 bool AltView{get{return cfg.shift&&(layer||editLayer&&!live);}}
 void DevicesMenu(){
 var m=new ContextMenuStrip();
 m.Items.Add(dual?Lang.T("Два Akai  •  один Web Remote","Two Akai devices  •  one Web Remote"):Lang.T("Один Akai","One Akai device")).Enabled=false;
 var a=m.Items.Add(dual?Lang.T("Оставить один после перезапуска","Use one after restart"):Lang.T("Добавить второй после перезапуска","Add a second after restart"),null,delegate{try{Devices(!dual,false);MessageBox.Show(Lang.T("После перезапуска подключи ","After restarting, connect ")+(dual?Lang.T("один Akai.","one Akai device."):Lang.T("оба Akai. Сначала проверь A и B в TEST.","both Akai devices. Check A and B in TEST first.")));}catch(Exception e){MessageBox.Show(e.Message);}});
 a.Enabled=!live;
 if(dual)m.Items.Add(syncPages?Lang.T("Разделить страницы A и B","Separate A and B pages"):Lang.T("Связать страницы A и B","Link A and B pages"),null,delegate{if(!live)Post(delegate{if(live)return;syncPages=!syncPages;Devices(true,syncPages);if(syncPages)Mirror(bp,fp);});}).Enabled=!live;
 m.Show(Cursor.Position);}
 void Views(){
 var m=new ContextMenuStrip();
 m.Items.Add(cfg.ma?Lang.T("Тема Graphite","Graphite theme"):Lang.T("Тема MA2","MA2 theme"),null,delegate{Post(delegate{cfg.ma=!cfg.ma;Save();});});
 m.Items.Add(cfg.compact?Lang.T("Полное окно","Full window"):Lang.T("Только матрица","Matrix only"),null,delegate{Post(delegate{cfg.compact=!cfg.compact;Save();});});
 m.Items.Add(Lang.T("Во весь экран   F11","Full screen   F11"),null,delegate{Full();});m.Show(Cursor.Position);}
 Form Dialog(string title,int w,int h){return new Form{Text=title,Font=Font,BackColor=BackColor,ForeColor=ForeColor,ClientSize=new Size(w,h),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false};}
 CheckBox Option(Form d,string s,int x,int y,bool on,int width=275){
 var a=new CheckBox{Bounds=new Rectangle(x,y,width,27),Text=s,Checked=on};d.Controls.Add(a);return a;}
 void Options(){
 using(var d=Dialog(Lang.T("Фейдеры   /   ","Faders   /   ")+profile,596,584)){
 var pick=Option(d,Lang.T("Мягкий подхват Exec","Soft pickup for Exec"),18,12,cfg.pickup);
 var hints=Option(d,Lang.T("Подсказка на Akai","Pickup hints on Akai"),300,12,cfg.hints);
 var mod=Option(d,Lang.T("Shift открывает второй слой","Shift opens layer 2"),18,43,cfg.shift);
 L(d,Lang.T("Верхний предел Shift","Shift upper limit"),300,43,177);var maxShift=N(d,485,43,limit,9999);
 var linkP=Option(d,Lang.T("Связать страницы кнопок и фейдеров","Link button and fader pages"),18,74,cfg.linkPages,550);
 L(d,Lang.T("Кривая уровня","Level curve"),103,116,220);L(d,Lang.T("Shift + фейдер","Shift + fader"),358,116,210);
 var curves=new ComboBox[9];var speeds=new ComboBox[9];
 for(int i=0;i<9;i++){
 int y=150+i*35;L(d,"F"+(i+1),25,y,58);
 curves[i]=Combo(d,y,new[]{Lang.T("Линейная","Linear"),Lang.T("Квадратичная","Quadratic"),Lang.T("Корень","Square root"),Lang.T("S-кривая","S-curve")},cfg.curve[i]);curves[i].Left=100;curves[i].Width=210;
 speeds[i]=Combo(d,y,Enumerable.Range(1,15).Select(n=>"Speed Master "+n).ToArray(),cfg.alt[i]-1);speeds[i].Left=350;speeds[i].Width=215;}
 L(d,Lang.T("Прямые мастера и команды без обратной связи работают сразу.","Direct masters and commands without feedback take effect immediately."),18,472,568);
 B(d,Lang.T("Сохранить","Save"),393,525,175,delegate{
 var v=curves.Select(a=>a.SelectedIndex).ToArray();var z=speeds.Select(a=>a.SelectedIndex+1).ToArray();
 int ceiling=(int)maxShift.Value;bool p=pick.Checked,h=hints.Checked,m=mod.Checked,l=linkP.Checked;
 Post(delegate{if(live)return;Release();ResetPick();stream.Reset();cfg.curve=v;cfg.alt=z;cfg.pickup=p;cfg.hints=h;cfg.shift=m;if(!follow&&target>=90&&cfg.maxima[8]==0)cfg.maxima[8]=limit;limit=ceiling;cfg.linkPages=l;revision++;if(l)ChangePages(bp,bp);Save();});d.Close();});
 d.ShowDialog(this);}}
 void Profiles(){
 using(var d=Dialog(Lang.T("Профили   /   Akai ","Profiles   /   Akai ")+(second?"B":"A"),488,371)){
 var list=new ListBox{Bounds=new Rectangle(16,16,450,157),BackColor=C("050505"),ForeColor=Color.White};
 list.Items.AddRange(Directory.GetFiles(folder,"*.json").Select(x=>Path.GetFileNameWithoutExtension(x)).ToArray());d.Controls.Add(list);
 var box=new TextBox{BackColor=UI.dark,ForeColor=UI.text,Bounds=new Rectangle(16,190,450,32),Text=profile};d.Controls.Add(box);
 list.SelectedIndexChanged+=delegate{box.Text=Convert.ToString(list.SelectedItem);};
 B(d,Lang.T("Загрузить","Load"),16,235,139,delegate{try{string n=box.Text.Trim();var x=ReadProfile(PathFor(n));Post(delegate{if(!live)Apply(n,x);});d.Close();}catch(Exception e){MessageBox.Show(e.Message);}});
 B(d,Lang.T("Создать копию","Duplicate"),162,235,153,delegate{try{string n=box.Text.Trim();if(File.Exists(PathFor(n)))throw new Exception(Lang.T("Введи новое имя.","Enter a new name."));Post(delegate{if(!live){profile=n;Save();}});d.Close();}catch(Exception e){MessageBox.Show(e.Message);}});
 B(d,Lang.T("Экспорт","Export"),322,235,143,delegate{using(var f=new SaveFileDialog{FileName=profile+".json",Filter="Graphite|*.json"})if(f.ShowDialog()==DialogResult.OK)try{File.Copy(PathFor(profile),f.FileName,true);}catch(Exception e){MessageBox.Show(e.Message);}});
 B(d,Lang.T("Импорт","Import"),16,280,139,delegate{using(var f=new OpenFileDialog{Filter="Graphite|*.json"})if(f.ShowDialog()==DialogResult.OK)try{
 var x=ReadProfile(f.FileName);string n=Path.GetFileNameWithoutExtension(f.FileName);if(File.Exists(PathFor(n)))n=Lang.T("Импорт ","Import ")+DateTime.Now.ToString("yyyyMMdd HHmmss");
 if(MessageBox.Show(Lang.T("Профиль может содержать команды MA2. Загрузить в TEST?","Profiles may contain MA2 commands. Load in TEST?"),Lang.T("Импорт","Import"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 WriteProfile(n,x);Post(delegate{if(!live)Apply(n,x);});d.Close();}catch(Exception e){MessageBox.Show(e.Message);}});
 L(d,Lang.T("Экспорт сохраняет текущий профиль. Правки сохраняются сразу.","Export saves the current profile. Changes are saved immediately."),14,328,460).Font=small;
 d.ShowDialog(this);}}
 void EditFader(int j){
 if(AltView){Options();return;}
 using(var d=Dialog(Lang.T("Фейдер F","Fader F")+(j+1)+"   /   "+profile,342,Math.Min(580,Screen.FromControl(this).WorkingArea.Height-60)))
 using(var ed=new Orca.StripEditor(true)){
 int r=MainRoute(j);var b=new Orca.Map{Action=r<90?Orca.Act.Уровень:r<105?Orca.Act.SpeedMaster:r==106?Orca.Act.Отключено:Orca.Act.Команда,Num=r<90?r+1:r<105?r-89:1,Cmd=r==105?Pattern(j):"",Min=Floor(j),Max=Ceiling(j)};
 d.BackColor=UI.side;ed.SetBounds(20,15,310,d.ClientSize.Height-84);d.Controls.Add(ed);
 ed.Set(b,cfg.route[j]<0&&(j!=8||follow),cfg.curve[j]);
 B(d,Lang.T("Отмена","Cancel"),18,d.ClientSize.Height-55,121,delegate{d.Close();});
 B(d,Lang.T("Сохранить","Save"),152,d.ClientSize.Height-55,166,delegate{
 try{
 var m=ed.Read();int c=ed.shape.SelectedIndex;
 int ix=ed.kind.SelectedIndex==13?-1:m.Action==Orca.Act.Уровень?m.Num-1:m.Action==Orca.Act.SpeedMaster?89+m.Num:m.Action==Orca.Act.Отключено?106:105;
 string text=m.Action==Orca.Act.RateMaster?"SpecialMaster 4."+m.Num+" At {v}":m.Cmd;
 Post(delegate{if(live)return;stream.Reset();ResetPick();synced=-1;revision++;cfg.route[j]=ix;cfg.curve[j]=c;cfg.minima[j]=m.Min;cfg.maxima[j]=m.Max;cfg.pattern[j]=ix==105?text:null;if(j==8){follow=true;target=offset+8;}Save();});d.Close();}
 catch(Exception ex){MessageBox.Show(d,ex.Message,Lang.T("Фейдер","Fader"));}});
 d.ShowDialog(this);}}
 void Edit(int n){
 if(live||!connected)return;
 int index=n+(AltView?128:0);
 var ser=new JavaScriptSerializer();var b=ser.Deserialize<Binding>(ser.Serialize(cfg.keys[index]??Bind(n,AltView)));
 using(var d=Dialog("APC   /   "+(n>=112&&n<=119?Lang.T("Правая кнопка ","Right button ")+(n-111):LabelFor(b))+Lang.T("   /   Слой ","   /   Layer ")+(AltView?2:1),386,Math.Min(586,Screen.FromControl(this).WorkingArea.Height-60)))
 using(var ed=new ButtonEditor(b)){
 d.BackColor=UI.side;ed.SetBounds(18,14,360,d.ClientSize.Height-83);d.Controls.Add(ed);
 Action<Binding> assign=delegate(Binding val){Post(delegate{if(!live){Release();cfg.keys[index]=val;revision++;Save();}});d.Close();};
 int y=d.ClientSize.Height-54;
 var reset=(GraphButton)B(d,Lang.T("Сброс","Reset"),18,y,86,delegate{assign(null);});
 var cancel=(GraphButton)B(d,Lang.T("Отмена","Cancel"),114,y,96,delegate{d.Close();});
 var save=(GraphButton)B(d,Lang.T("Сохранить","Save"),220,y,143,delegate{try{assign(ed.Read());}catch(Exception e){MessageBox.Show(d,e.Message,"APC");}});
 reset.Surround=cancel.Surround=save.Surround=UI.side;save.Lit=true;d.CancelButton=cancel;
 Action resize=delegate{int h=Math.Min(ed.y+82,Screen.FromControl(this).WorkingArea.Height-60);d.ClientSize=new Size(386,h);ed.Height=h-83;reset.Top=cancel.Top=save.Top=h-54;
 if(d.Visible)d.Top=Math.Min(d.Top,Screen.FromControl(this).WorkingArea.Bottom-d.Height);};
 ed.Arranged+=resize;resize();d.ShowDialog(this);}}
 protected override void OnMouseDown(MouseEventArgs e){
 if(e.Button==MouseButtons.Left&&e.X<193&&e.Y<67&&!live){UI.About(this);return;}
 base.OnMouseDown(e);if(mouse>=0)return;
 if(e.Button==MouseButtons.Right&&!cfg.compact&&!live&&connected)for(int j=0;j<9;j++)if(strips[j].Contains(e.Location)){EditFader(j);return;}
 foreach(var kv in zones.ToArray())if(kv.Value.Contains(e.Location)){
 int n=kv.Key;
 if(e.Button==MouseButtons.Right){Edit(n);return;}
 if(e.Button==MouseButtons.Left&&cfg.touch&&connected){
 mouse=n;Capture=true;Post(delegate{Midi(0x7f0090+(n<<8));});}return;}}
 void Up(){int n=mouse;if(n<0)return;mouse=-1;Capture=false;Post(delegate{Midi(0x80+(n<<8));});}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);Up();}

}

#if CHECK
 static void Assert(bool b,string msg){if(!b)throw new Exception(msg);}
 public static int Tests(){
 try{
 root=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,"Sandbox"+DateTime.Now.Ticks);
 folder=Path.Combine(root,"Profiles","A");active=Path.Combine(folder,"active.txt");
 A.Init();B.Init();session=78;
 using(var ed=new Orca.StripEditor(true)){
 ed.Set(new Orca.Map{Action=Orca.Act.Уровень});ed.kind.SelectedIndex=6;ed.attr.Text="Pan";var b=ed.Read();
 Assert(b.Min==-270&&b.Max==270&&Orca.StripEditor.Caption(b.Cmd)=="Pan","Pan defaults");
 cfg.route[0]=105;cfg.pattern[0]=b.Cmd;cfg.minima[0]=-270;cfg.maxima[0]=-15;
 Assert(SendValue(0,0)=="Attribute \"Pan\" At -270"&&SendValue(0,127).EndsWith("-15"),"signed range");
 cfg.maxima[0]=0;Save();Apply("TOUR",ReadProfile(PathFor("TOUR")));Assert(SendValue(0,127).EndsWith("At 0"),"zero ceiling");
 cfg.route[0]=-1;cfg.minima[0]=20;cfg.maxima[0]=80;Assert(ExecLevel(0,0)==.2&&ExecLevel(0,127)==.8,"exec limits");
 cfg.minima[0]=cfg.maxima[0]=0;cfg.pattern[0]=null;
 }
 int initBP=bp,initFP=fp;
 using(var ed=new ButtonEditor(Bind(112,false))){
 ed.action.SelectedIndex=0;cfg.keys[112]=ed.Read();
 using(var preview=new Form{BackColor=UI.side,ClientSize=new Size(386,ed.y+28)}){ed.SetBounds(18,14,360,ed.y);preview.Controls.Add(ed);preview.Show();Application.DoEvents();using(var bmp=new Bitmap(386,ed.y+28)){ed.DrawToBitmap(bmp,new Rectangle(0,0,360,ed.y));bmp.Save("build/check/editor.png");}preview.Controls.Remove(ed);}
 Key(112,true);Key(112,true);Key(112,false);Assert(bp==initBP+1&&fp==initFP&&sent.Count==0,"next once");
 Assert(ReadProfile(PathFor("TOUR")).keys[112].type==Kind.Следующая,"next saved");
 ed.action.SelectedIndex=1;cfg.keys[112]=ed.Read();Key(112,true);Key(112,false);Assert(bp==initBP,"previous");
 ed.scope.SelectedIndex=1;ed.action.SelectedIndex=0;cfg.keys[112]=ed.Read();Key(112,true);Key(112,false);Assert(fp==initFP+1&&bp==initBP,"next fader");
 cfg.keys[112]=null;ChangePages(initBP,initFP);}
 Assert(profile=="TOUR"&&B.offset==9,"init");
 dual=true;live=false;Key(56,true);Key(56,false);Assert(sent.Count==0,"TEST");
 SetLive(true);synced=fp;items[offset].valid=true;items[offset].level=.15;
 Assert(!Move(0,115,0)&&!Move(0,110,1)&&Direction(0)==-1,"block 90%");
 Assert(Move(0,18,4)&&caught[0],"cross");stream.Flush(25);Assert(sent.Count==1,"one");
 ChangePages(bp,fp+1);Assert(!Move(0,44,55)&&!caught[0],"next page");
 for(int k=0;k<4;k++){cfg.curve[0]=k;for(int i=1;i<=127;i++)Assert(Scaled(0,i)>=Scaled(0,i-1),"curve");}
 Console.WriteLine("Pickup, four curves and page reset OK");
 cfg.shift=true;sent.Clear();Midi(0x7f7a90);Midi(0x7a80);
 Assert(sent.Count==2&&sent[0].Contains("buttonId\":0"),"short shift");
 sent.Clear();Midi(0x7f7a90);Midi(0x7f3890);Midi(0x7a80);Midi(0x3880);
 Assert(sent.Count==2&&sent[0].Contains("pageIndex\":"+bp)&&sent[1].Contains("pageIndex\":"+bp),"shift release");
 Midi(0x7f7a90);Midi(0x7f30b0);Midi(0x7a80);Assert(sent.Last().Contains("SpecialMaster 3.1 At"),"alt");
 cfg.shift=false;
 cfg.keys[56]=new Binding{type=Kind.Executor,page=12,num=125,key=1,name="test",color="aa7722"};
 sent.Clear();Key(56,true);Key(56,false);Assert(sent.Count==2&&sent[0].Contains("execIndex\":124")&&sent[0].Contains("pageIndex\":11"),"fixed");
 Save();var y=ReadProfile(PathFor("TOUR"));Assert(y.keys[56].page==12&&y.keys[56].color=="aa7722","JSON");
 foreach(Kind t in Enum.GetValues(typeof(Kind))){if(t==Kind.Профиль||t==Kind.Страница)continue;cfg.keys[56]=new Binding{type=t,text="Go Macro 3"};Key(56,true);Key(56,false);}
 cfg.keys[56]=null;cfg.all=true;
 Assert(Enumerable.Range(0,64).Select(i=>Bind(i,false).num).Distinct().Count()==64&&Bind(7,false).num==178,"64");
 map=1;Assert(Bind(56,false).num==103&&Bind(7,false).num==180,"64 last");
 cfg.all=false;map=0;cfg.route[0]=89;cfg.route[1]=105;cfg.pattern[1]="Test {v}";cfg.maxima[1]=400;
 Assert(FaderCount()==90&&SendValue(1,127)=="Test 400","routing");
 sent.Clear();stream.Reset();stream.Put(0,127,99);Assert(sent.Last().Contains("execIndex\":89"),"Exec 90");cfg.route[0]=cfg.route[1]=-1;cfg.maxima[1]=0;cfg.pattern[1]=null;
 cfg.seven=true;cfg.continuous=true;Assert(Bind(56,false).num==101&&Bind(8,false).num==149&&Bind(15,false).num==156,"56 order");
 for(int m=0;m<3;m++){
 cfg.continuous=m==2;map=m%2;
 Assert(Bind(8,false).num==(m==2?149:161+2*m),"56 bottom");
 var numbers=Enumerable.Range(8,56).Select(n=>Bind(n,false).num).ToArray();
 Assert(numbers.All(i=>i>=101&&i<=190)&&numbers.Distinct().Count()==56,"56 addresses");
 for(int n=8;n<64;n++){
 var b=Bind(n,false);var shifted=Bind(n,true);
 Assert(b.key==1&&Pg(b)==bp&&shifted.page==bp+1&&shifted.num==b.num,"56 shift");
 sent.Clear();Key(n,true);Key(n,false);
 Assert(sent.Count==2&&sent.All(x=>x.Contains("execIndex\":"+(b.num-1)+",")&&x.Contains("buttonId\":0")&&x.Contains("pageIndex\":"+(bp-1)+",")),"56 dispatch");}
 for(int i=0;i<8;i++){
 Assert(Bind(i,false).num==offset+i+1&&Bind(i,false).key==2&&Bind(i+100,false).key==1,"B2 B1");
 items[Bind(i+8,false).num-1]=new Item{used=true,run=true,tint="#5500FF"};
 pos[i]=0;items[offset+i].valid=true;items[offset+i].level=1;
 }
 synced=fp;Publish();
 for(int i=8;i<16;i++)Assert(latest[i]==RGB(items[Bind(i,false).num-1],0,true)+1,"56 LED");
 Assert(Bind(118,false).key==3&&Bind(119,false).key==2&&Bind(122,false).key==1,"side");
 }
 Save();Assert(ReadProfile(PathFor("TOUR")).seven,"56 saved");cfg.seven=false;
 Console.WriteLine("56 LED + dispatch + Shift + B2 + side + JSON OK");
 Console.WriteLine("Short/long Shift, original release, masters, bindings, 64, layouts and JSON OK");
 syncPages=true;ChangePages(14,15);Assert(B.bp==14&&B.fp==15,"sync");
 syncPages=false;B.ChangePages(17,18);Assert(fp==15&&bp==14,"independent");
 sent.Clear();A.Key(56,true);B.Key(56,true);A.Key(56,false);B.Key(56,false);
 Assert(sent.Count==4&&sent.All(x=>x.Contains("session\":78")),"dual session");
 SetLive(false);Assert(!live&&!layer&&held.Count==0,"stop");
 SetLive(true);cfg.all=false;map=1;
 for(int n=0;n<64;n++)Assert(Bind(n,true).num<=190,"shift range");
 Key(100,true);Key(57,true);ChangePages(bp+1,fp);Assert(held.Contains(100)&&!held.Contains(57),"flash preserved");
 ChangePages(bp,fp+1);Assert(held.Count==0,"flash released");SetLive(false);
 Console.WriteLine("Two decks + shared session + independent/linked pages OK");
 if(Environment.GetCommandLineArgs().Contains("--view")){
 connected=true;stage=6;lag=3;status="MA2 online";cfg.all=false;cfg.seven=true;cfg.continuous=false;map=0;
 bp=5;fp=synced=2;offset=6;map=0;profile="BUTTON 56";cfg.shift=false;
 useOrca=false;using(var solo=new Window()){solo.Show();Application.DoEvents();Assert(!solo.Controls.OfType<Button>().Any(b=>b.Text.Contains("Orca")),"APC only toolbar");solo.Close();}done=false;useOrca=true;
 using(var v=new Window()){v.ClientSize=new Size(1440,948);v.Show();v.Sync();Application.DoEvents();
 foreach(int width in new[]{960,1050,1440})foreach(int rows in new[]{6,7,8,9}){
 cfg.seven=rows==7;cfg.all=rows==8;cfg.compact=rows==9;
 v.ClientSize=new Size(width,width==960?700:948);v.PerformLayout();v.Refresh();Application.DoEvents();v.CheckGrid();}
 cfg.seven=true;cfg.all=cfg.compact=false;v.Refresh();Application.DoEvents();using(var bmp=new Bitmap(v.Width,v.Height)){v.DrawToBitmap(bmp,new Rectangle(Point.Empty,bmp.Size));bmp.Save("build/check/akai.png");}v.Close();}}
 return 0;
 }catch(Exception e){Console.WriteLine(e);return 1;}
 }
#endif

}
static class Values{public static object Get(this D d,string key){object v;return d.TryGetValue(key,out v)?v:null;}}

