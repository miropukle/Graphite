// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.Drawing;
using System.Windows.Forms;
using System.Linq;
partial class Deck<Slot>{
 // The action dropdown is ordered for operators, independently of
 // the numeric Kind values already stored in existing profiles.
 // Translate through types in both directions. Reordering the menu
 // requires moving its labels and type entries together.
 sealed class ButtonEditor:Orca.EditorBase{
 static readonly Kind[] types={Kind.Следующая,Kind.Предыдущая,Kind.Страница,Kind.Executor,Kind.Pause,Kind.Macro,Kind.Sequence,Kind.Learn,Kind.SpeedMaster,Kind.RateMaster,Kind.Профиль,Kind.Blackout,Kind.Команда,Kind.Отключено,Kind.Стандарт};
 public ComboBox action,scope;
 ComboBox line,light,profiles;
 GraphNumber number,page,amount;
 TextBox caption,cmd,up,color;
 Label hint;
 public int y;public event Action Arranged;
 TextBox Input(string title,string text){return Field(title,Add(new TextBox{Text=text,BorderStyle=BorderStyle.FixedSingle}));}
 public ButtonEditor(Binding b){
 BackColor=UI.side;AutoScroll=true;DoubleBuffered=true;
 var head=Title(Lang.T("ДЕЙСТВИЕ","ACTION"));head.Font=UI.cap;head.ForeColor=UI.orange;head.SetBounds(2,0,320,22);
 action=SelectBox(new[]{Lang.T("Следующая страница","Next page"),Lang.T("Предыдущая страница","Previous page"),Lang.T("Перейти на страницу №","Go to page number"),Lang.T("Экзекьютор  ·  B1 / B2 / B3","Executor  ·  B1 / B2 / B3"),Lang.T("Пауза экзекьютора","Pause executor"),Lang.T("Запустить макрос","Run macro"),Lang.T("Запустить секвенцию","Go sequence"),"Learn  ·  Speed Master",Lang.T("Уровень Speed Master","Set Speed Master"),Lang.T("Уровень Rate Master","Set Rate Master"),Lang.T("Загрузить профиль APC","Load APC profile"),Lang.T("Blackout  ·  переключатель","Blackout  ·  toggle"),Lang.T("Своя команда MA2","Custom MA2 command"),Lang.T("Отключить","Disable"),Lang.T("По раскладке","Use layout default")});
 action.SetBounds(2,27,340,32);action.SelectedIndex=Array.IndexOf(types,b.type);
 hint=Title("");hint.ForeColor=UI.dim;hint.Font=UI.body;hint.SetBounds(2,61,340,38);
 scope=Field(Lang.T("Страницы","Pages"),SelectBox(new[]{Lang.T("Кнопки","Buttons"),Lang.T("Фейдеры","Faders"),Lang.T("Кнопки и фейдеры","Buttons and faders")}));scope.SelectedIndex=b.scope;
 number=Number(Lang.T("Номер","Number"),1,99999);number.Value=b.num;
 page=Number(Lang.T("Страница  ·  0 = текущая","Page  ·  0 = current"),0,9999);page.Value=b.page;
 amount=Number(Lang.T("Уровень","Level"),0,9999);amount.Value=b.amount;
 line=Field(Lang.T("Кнопка","Button"),SelectBox(new[]{"B1","B2","B3"}));line.SelectedIndex=b.key-1;
 profiles=Field(Lang.T("Профиль","Profile"),SelectBox(System.IO.Directory.GetFiles(folder,"*.json").Select(x=>System.IO.Path.GetFileNameWithoutExtension(x)).OrderBy(x=>x).ToArray()));
 profiles.SelectedItem=b.type==Kind.Профиль?b.text:profile;
 caption=Input(Lang.T("Подпись","Label"),b.name);cmd=Input(Lang.T("При нажатии","On press"),b.type==Kind.Команда?b.text:"");up=Input(Lang.T("При отпускании","On release"),b.up);
 color=Input(Lang.T("Цвет  ·  RRGGBB","Color  ·  RRGGBB"),b.color);
 light=Field(Lang.T("Индикация","LED mode"),SelectBox(new[]{Lang.T("Общая","Global"),Lang.T("Постоянно","Steady"),Lang.T("Мигание","Blink"),Lang.T("Зелёный","Green")}));light.SelectedIndex=(int)b.light;
 action.SelectedIndexChanged+=delegate{Arrange();};number.ValueChanged+=delegate{Arrange();};Arrange();}
 void Row(Control c,bool show,bool wide=false){
 var h=(Label)c.Tag;h.Visible=c.Visible=show;if(!show)return;
 h.ForeColor=UI.dim;h.SetBounds(2,y,wide?340:158,wide?21:30);
 if(wide)y+=23;c.SetBounds(wide?2:162,y,wide?340:180,30);y+=40;}
 void Arrange(){
 SuspendLayout();AutoScrollPosition=Point.Empty;y=106;
 var k=types[action.SelectedIndex];bool nav=Navigation(k),ex=k==Kind.Executor||k==Kind.Pause,master=k==Kind.SpeedMaster||k==Kind.RateMaster,custom=k==Kind.Команда;
 hint.Text=nav?(cfg.linkPages?Lang.T("Страницы кнопок и фейдеров связаны.","Button and fader pages are linked."):Lang.T("Переключает страницы APC в TEST и LIVE.","Switch APC pages in TEST and LIVE.")):ex?Lang.T("Exec 1–90 или 101–190. Страница 0 следует APC.","Exec 1–90 or 101–190. Page 0 follows APC."):custom?Lang.T("Команды выполняются сразу в LIVE.","Commands run immediately in LIVE."):k==Kind.Стандарт?Lang.T("Вернуть назначение текущей раскладки.","Restore the current layout assignment."):k==Kind.Профиль?Lang.T("Загружает сохранённые настройки APC.","Load a saved APC profile."):k==Kind.Отключено?Lang.T("Нажатия игнорируются.","Button presses are ignored."):Lang.T("Действие выполняется при нажатии в LIVE.","Runs on press in LIVE.");
 ((Label)number.Tag).Text=nav?Lang.T("Номер страницы","Page number"):ex?Lang.T("Экзекьютор","Executor"):k==Kind.Macro?Lang.T("Макрос","Macro"):k==Kind.Sequence?Lang.T("Секвенция","Sequence"):Lang.T("Номер мастера","Master number");
 Row(scope,nav);Row(number,ex||k==Kind.Страница||master||k==Kind.Learn||k==Kind.Macro||k==Kind.Sequence);
 Row(page,ex);Row(line,k==Kind.Executor&&number.Value<=90);Row(amount,master);Row(profiles,k==Kind.Профиль,true);
 Row(cmd,custom,true);Row(up,custom,true);
 bool show=k!=Kind.Стандарт;
 Row(caption,show,true);Row(light,show);Row(color,show);ResumeLayout(true);Invalidate();if(Arranged!=null)Arranged();}
 public Binding Read(){
 var k=types[action.SelectedIndex];if(k==Kind.Стандарт)return null;
 var b=new Binding{type=k,name=caption.Text.Trim(),color=color.Text.Trim(),light=(Light)light.SelectedIndex,scope=scope.SelectedIndex,num=(int)number.Value,page=(int)page.Value,amount=(int)amount.Value,key=k==Kind.Executor&&number.Value<=90?line.SelectedIndex+1:1,text=k==Kind.Профиль?profiles.Text:k==Kind.Команда?cmd.Text.Trim():"",up=k==Kind.Команда?up.Text.Trim():""};
 b.Check();if(k==Kind.Профиль&&!System.IO.File.Exists(PathFor(b.text)))throw new Exception(Lang.T("Нет такого профиля.","Profile not found."));
 return b;}
 }
 public partial class Window{
 public static Window MainDeck;
 Rectangle[] strips=new Rectangle[9];
 Button device,swap,fullButton;
 void Place(){
 int w=ClientSize.Width,h=ClientSize.Height;
 int margin=w<1150?12:22;
 int x=w-margin;
 foreach(var b in new[]{mode,config,pin,swap,network}){
 if(b==null)continue;
 ((GraphButton)b).Surround=UI.top;
 int width=b==mode?100:b==config?94:b==pin?78:b==network?164:90;
 b.SetBounds(x-width,16,width,36);x-=width+9;}
 device.SetBounds(206,16,w<1100?110:208,36);((GraphButton)device).Surround=UI.top;
 device.Text=(w<1100?"Akai ":"Akai APC mini mk2   ·   ")+(second?"B":"A")+"  ▾";
 int a=margin;prof.SetBounds(a,81,w<1150?114:152,35);a=prof.Right;
 pads.SetBounds(a+66,90,74,26);fades.SetBounds(pads.Right+79,90,74,26);
 apply.SetBounds(fades.Right+9,81,80,35);
 x=w-margin;foreach(var b in new[]{fullButton,view,opts,shift,touch}){
 int width=b==fullButton?47:b==opts?88:b==touch?102:w<1050?64:79;
 b.SetBounds(x-width,81,width,35);x-=width+7;}
 info.SetBounds(101,h-38,w-430,32);
 }
#if CHECK
 public void CheckGrid(){
 Assert(zones.Count==(cfg.compact?72:81),"Pad count "+zones.Count);
 foreach(var kv in zones){
 Assert(ClientRectangle.Contains(kv.Value),"Offscreen "+kv.Key);
 Assert(!zones.Any(q=>q.Key!=kv.Key&&kv.Value.IntersectsWith(q.Value)),"Overlap "+kv.Key);
 }
 Assert(!apply.Bounds.IntersectsWith(touch.Bounds),"toolbar");
 ((GraphNumber)pads).Verify();((GraphNumber)fades).Verify();}
#endif

 // Store the exact painted rectangle under its MIDI note number.
 // Mouse editing, simulated presses and tooltips all use these zones,
 // including the smaller side keys and the Shift layer.
 void DrawKey(Graphics g,int n,Rectangle r,bool center){
 var b=Bind(n,AltView);var item=Feedback(n,b);bool on=item.run||pressed[n],page=Navigation(b.type);
 zones[n]=r;bool ex=b.type==Kind.Executor;
 string id=ex?Pg(b)+"."+b.num:Lang.Choice(b.type);
 string title=b.name!=""?b.name:page?NavName(b):item.title!=""?item.title:ex?(item.used?"Exec "+b.num:""):LabelFor(b);
 string fn=ex?(b.num>100?item.action:item.keys[b.key-1]):"";
 if(center&&ex&&String.IsNullOrEmpty(b.name))title=(n==122&&cfg.shift?"Shift":b.num>100?"":"B"+b.key)+"  "+id;
 if(!center&&r.Height<36)title=String.IsNullOrEmpty(b.name)?(page?NavName(b):id):b.name;
 if(center)id="";
 UI.Tile(g,r,page?"":id,title,fn,on,page&&on,!item.used&&!on,center,item.cue);
 if(cfg.ma&&item.used&&r.Height>40&&!page){int rgb=RGB(item,0,true);if(rgb!=0)UI.Dot(g,C(rgb.ToString("X6")),r.Right-13,r.Bottom-12,6);}
 }

 // Build geometry from the current client area each time. Compact
 // mode keeps the full 8x8 note matrix but omits the physical faders
 // and their separate lower row. CheckGrid checks bounds and overlap.
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);var g=e.Graphics;zones.Clear();int w=ClientSize.Width,h=ClientSize.Height;
 UI.Header(g,w,h,false,connected,"");
 foreach(var n in new[]{pads,fades})UI.Round(g,new Rectangle(n.Left-1,82,n.Width+2,33),UI.dark,UI.edge);UI.T(g,Lang.T("Кнопки","Buttons"),UI.body,UI.dim,pads.Left-54,79,54,38);
 UI.T(g,Lang.T("Фейдеры","Faders"),UI.body,UI.dim,fades.Left-66,79,66,38);
 UI.T(g,Lang.T("ПКМ в TEST — назначение     ·     F9   TEST / LIVE","Right-click in TEST to assign     ·     F9   TEST / LIVE"),UI.body,UI.dim,w-326,h-44,305,44,2);
 int m=w<1150?12:22,gap=w<1150?5:8,cw=w-2*m+gap,rows=8;
 int top=131,baseY=h-64,section=cfg.compact?0:Math.Min(254,Math.Max(160,(h-160)/3));
 int small=cfg.compact?0:(h<800?33:42);
 int gridHeight=baseY-top-section-small+gap;
 for(int row=0;row<rows;row++)for(int j=0;j<9;j++){
 int y=top+row*gridHeight/rows,x=m+j*cw/9;
 int width=m+(j+1)*cw/9-x-gap,height=top+(row+1)*gridHeight/rows-y-gap;
 if(j==8){int sw=Math.Min(94,width-14),sh=Math.Min(35,height-4);
 DrawKey(g,112+row,new Rectangle(x+(width-sw)/2,y+(height-sh)/2,sw,sh),true);}
 else DrawKey(g,(7-row)*8+j,new Rectangle(x,y,width,height),!cfg.all&&row>=(cfg.seven?7:6));}
 if(cfg.compact)return;
 int t=baseY-section,cap=section<210?31:42,fy=t+cap,fh=baseY-fy;
 for(int j=0;j<9;j++){
 int x=m+cw*j/9,bw=m+cw*(j+1)/9-x-gap,sw=Math.Min(94,bw-14);
 DrawKey(g,j==8?122:100+j,new Rectangle(x+(bw-sw)/2,t-small+3,sw,small-7),true);}
 UI.T(g,Lang.T("ФЕЙДЕРЫ     /     Страница ","FADERS     /     Page ")+fp,UI.cap,UI.dim,m,t,345,cap);
 UI.T(g,Lang.T("●   Уровень MA","●   MA level"),UI.body,UI.orange,w-m-441,t,111,cap);
 UI.T(g,Lang.T("▬   Положение фейдера       /       ","▬   Fader position       /       ")+(cfg.pickup?Lang.T("Подхват включён","Pickup on"):Lang.T("Прямое управление","Direct control")),UI.body,UI.dim,w-m-336,t,336,cap,2);
 for(int j=0;j<9;j++){
 int x=m+cw*j/9,bw=m+cw*(j+1)/9-x-gap;
 int d=AltView?90+cfg.alt[j]-1:MainRoute(j),z=fy;
 var a=d<90?items[d]:new Item();int dir=AltView?0:Direction(j);
 strips[j]=new Rectangle(x,z,bw,fh);
 int physical=pos[j];
 string id=d<90?fp+"."+(d+1):d<105?"SM "+(d-89):d==106?"OFF":"CMD";
 string name=d<90?(a.title!=""?a.title:"Exec "+(d+1)):d<105?"Speed "+(d-89):d==106?Lang.T("Отключено","Disabled"):Orca.StripEditor.Caption(Pattern(j));
 bool valid=d<90&&a.valid&&synced==fp;double lev=valid?Math.Max(0,Math.Min(1,a.level)):0;
 string value=valid?Math.Round(lev*100)+"%":d<90?"—":physical<0||d==106?"—":Value(Scaled(j,physical),AltView?limit:Ceiling(j),AltView?0:Floor(j));
 UI.Strip(g,strips[j],"F"+(j+1),id,name,physical,physical,valid,lev,value,dir,false);
 }}
 }
}

