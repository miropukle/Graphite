// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
partial class Deck<Slot>{
 public static partial class Orca{
 public class EditorBase:Panel{
 protected static readonly string[] attrs="Pan Tilt Zoom Focus Iris Frost Shutter Color1 Color2 ColorRGB1 ColorRGB2 ColorRGB3 ColorRGB4 ColorRGB5 ColorRGB6 ColorRGB7 ColorTemperature CTO Tint Hue Saturation Gobo1 Gobo1_Pos Gobo2 Gobo2_Pos Prisma1 Prisma1_Pos EffectWheel EffectIndexRotate AnimationWheel AnimationIndexRotate PositionMSpeed".Split(' ');
 protected T Add<T>(T c) where T:Control{c.ForeColor=UI.text;c.BackColor=c is Label?UI.side:UI.dark;c.Font=UI.body;Controls.Add(c);return c;}
 protected Label Title(string s){return Add(new Label{Text=s,TextAlign=ContentAlignment.MiddleLeft,AutoEllipsis=true});}
 protected ComboBox SelectBox(string[] names,bool edit=false){
 var c=Add(new GraphCombo{FlatStyle=FlatStyle.Flat,DropDownStyle=edit?ComboBoxStyle.DropDown:ComboBoxStyle.DropDownList,MaxDropDownItems=14,IntegralHeight=false,DropDownHeight=282});
 c.Items.AddRange(names);c.ForeColor=UI.text;
 c.DrawMode=DrawMode.OwnerDrawFixed;c.ItemHeight=26;
 c.DrawItem+=delegate(object sender,DrawItemEventArgs e){
 if(e.Index<0)return;
 bool hover=(e.State&DrawItemState.Selected)!=0&&(e.State&DrawItemState.ComboBoxEdit)==0;
 UI.Fill(e.Graphics,hover?UI.run:UI.dark,e.Bounds.X,e.Bounds.Y,e.Bounds.Width,e.Bounds.Height);
 TextRenderer.DrawText(e.Graphics,c.Items[e.Index].ToString(),e.Font,e.Bounds,hover?Color.White:UI.text,TextFormatFlags.NoPrefix|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis);};
 if(edit){c.AutoCompleteMode=AutoCompleteMode.SuggestAppend;c.AutoCompleteSource=AutoCompleteSource.ListItems;}
 return c;}
 protected T Field<T>(string text,T c) where T:Control{c.Tag=Title(text);return c;}
 protected GraphNumber Number(string text,int lo,int hi,int digits=0){return Field(text,Add(new GraphNumber{Minimum=lo,Maximum=hi,DecimalPlaces=digits,Increment=digits==0?1m:.1m}));}
 }

 // Shared editor for both controllers. It produces an Orca Map as
 // the intermediate representation. Window.EditFader translates it
 // to the APC profile's route, curve, range and optional template.
 public class StripEditor:EditorBase {
 readonly bool apc;
 public ComboBox kind,attr,shape;
 public GraphNumber lo,hi,num,page,curve;
 TextBox label,cmd;
 GraphCheck pickup;
 Label hint;
 Map source;
 bool loading;
 public StripEditor(bool akai){
 apc=akai;AutoScroll=true;BackColor=UI.side;DoubleBuffered=true;
 var head=Title(Lang.T("Назначение","Assignment"));head.ForeColor=UI.dim;head.SetBounds(2,0,275,24);
 var list=new[]{Lang.T("Экзекьютор","Executor"),Lang.T("Энкодер MA 1   ·   текущая группа","MA encoder 1   ·   active feature"),Lang.T("Энкодер MA 2   ·   текущая группа","MA encoder 2   ·   active feature"),Lang.T("Энкодер MA 3   ·   текущая группа","MA encoder 3   ·   active feature"),Lang.T("Энкодер MA 4   ·   текущая группа","MA encoder 4   ·   active feature"),Lang.T("Диммер","Dimmer"),Lang.T("Конкретный атрибут","Specific attribute"),"Speed Master","Rate Master",Lang.T("Диммер группы","Group dimmer"),Lang.T("Диммер прибора","Fixture dimmer"),Lang.T("Своя команда MA2","Custom MA2 command"),Lang.T("Отключить","Disable")};
 kind=SelectBox(list);if(apc)kind.Items.Add(Lang.T("Exec по диапазону","Exec by bank"));
 kind.SetBounds(2,27,280,32);hint=Title("");hint.ForeColor=UI.dim;hint.Font=UI.tiny;hint.SetBounds(2,61,282,24);
 attr=Field(Lang.T("Атрибут MA","MA attribute"),SelectBox(attrs,true));attr.Text="Zoom";
 num=Number(Lang.T("Номер","Number"),1,99999);page=Number(Lang.T("Страница  ·  0 = Orca","Page  ·  0 = Orca"),0,9999);
 label=Field(Lang.T("Подпись","Label"),Add(new TextBox()));cmd=Field(Lang.T("Шаблон","Template"),Add(new TextBox()));
 lo=Number(Lang.T("Нижний предел","Lower limit"),-9999,9999);hi=Number(Lang.T("Верхний предел","Upper limit"),-9999,9999);
 curve=Number(Lang.T("Кривая","Curve"),0,5,2);curve.Minimum=.1m;
 shape=Field(Lang.T("Кривая","Curve"),SelectBox(new[]{Lang.T("Линейная","Linear"),Lang.T("Квадратичная","Quadratic"),Lang.T("Корень","Square root"),Lang.T("S-кривая","S-curve")}));shape.SelectedIndex=0;
 pickup=Add(new GraphCheck{Text=Lang.T("Подхват уровня MA","MA level pickup")});
 kind.SelectedIndexChanged+=delegate{if(!loading){label.Clear();Defaults();Arrange();}};
 attr.TextChanged+=delegate{if(!loading&&kind.SelectedIndex==6){label.Clear();Defaults();}};
 }
 void Defaults(){
 int k=kind.SelectedIndex;string a=k==6?attr.Text.ToLowerInvariant():"";
 int span=a=="pan"?270:a=="tilt"?135:0;
 lo.Value=-span;hi.Value=span>0?span:k==7?240:100;
 }
 int y;
 void Row(Control c,bool show,bool wide=false){
 var t=c.Tag as Label;c.Visible=show;if(t!=null)t.Visible=show;if(!show)return;
 if(t==null)c.SetBounds(2,y,280,30);
 else if(wide){t.SetBounds(2,y,280,21);y+=24;c.SetBounds(2,y,280,31);}
 else{t.SetBounds(2,y,140,30);c.SetBounds(143,y,139,29);}
 y+=41;
 }
 void Arrange(){
 int k=kind.SelectedIndex;AutoScrollPosition=Point.Empty;y=94;
 hint.Text=k==12?Lang.T("Движения игнорируются","Movement is ignored"):k==11?Lang.T("{v} — по шкале, {raw} — MIDI 0…127","{v} = scaled, {raw} = MIDI 0…127"):k==0||k==13?Lang.T("Уровень MA  ·  0…100 %","MA level  ·  0…100 %"):k==6?Lang.T("Диапазон зависит от прибора","Range depends on fixture"):k>=1&&k<=4?Lang.T("Активная группа атрибутов MA","Active MA feature"):Lang.T("Абсолютное управление","Absolute control");
 num.Maximum=k==7||k==8?15:k==0?90:99999;
 Row(attr,k==6,true);Row(num,k==0||k>=7&&k<=10);Row(page,!apc&&k==0);
 Row(cmd,k==11,true);Row(label,!apc&&k!=12,true);
 Row(lo,k!=12);Row(hi,k!=12);Row(curve,!apc&&k!=12);Row(shape,apc&&k!=12,true);Row(pickup,!apc&&k==0);Invalidate();
 }

 // Recognize only templates the editor knows how to reconstruct.
 // If the syntax does not match, keep the original text as a custom
 // command instead of guessing its meaning from a partial match.
 public static string Describe(string s,out int k,out int n){
 n=1;k=11;
 if(s=="At {v}"){k=5;return Lang.T("Диммер","Dimmer");}
 var m=System.Text.RegularExpressions.Regex.Match(s??"", @"^(?:Feature \$feature\.([1-4])|Attribute ""([A-Za-z0-9_]+)""|(Group|Fixture) ([1-9][0-9]{0,4})|SpecialMaster 4\.([1-9]|1[0-5])) At \{v\}$");
 if(!m.Success)return Lang.T("Команда","Command");
 var g=m.Groups;
 if(g[1].Success){k=int.Parse(g[1].Value);return "MA "+k;}
 if(g[2].Success){k=6;return g[2].Value;}
 if(g[5].Success){k=8;n=int.Parse(g[5].Value);return "Rate "+n;}
 k=g[3].Value=="Group"?9:10;n=int.Parse(g[4].Value);return g[3].Value+" "+n;
 }
 public static string Caption(string s){int k,n;return Describe(s,out k,out n);}
 public void Set(Map b,bool bank=false,int shapeIndex=0){
 loading=true;source=b.Copy();int k=bank?13:b.Action==Act.Уровень?0:b.Action==Act.SpeedMaster?7:b.Action==Act.RateMaster?8:b.Action==Act.Отключено?12:11,n=b.Num;
 if(k==11){string a=Describe(b.Cmd,out k,out n);if(k==6)attr.Text=a;}
 kind.SelectedIndex=k;num.Maximum=99999;num.Value=n;page.Value=b.Page;label.Text=b.Label;cmd.Text=k==11?b.Cmd:"";pickup.Checked=b.Pickup;
 lo.Value=b.Min;hi.Value=b.Max;curve.Value=(decimal)b.Curve;shape.SelectedIndex=shapeIndex;Arrange();loading=false;
 }

 // The optional offset numbers a row from its leftmost control.
 // Validate each generated mapping before the caller saves the row.
 public Map Read(int add=0){
 var b=source.Copy();int k=kind.SelectedIndex,n=(int)num.Value+add;
 b.Action=k==0||k==13?Act.Уровень:k==7?Act.SpeedMaster:k==8?Act.RateMaster:k==12?Act.Отключено:Act.Команда;
 b.Min=(int)lo.Value;b.Max=(int)hi.Value;b.Pickup=pickup.Checked;b.Curve=(double)curve.Value;b.Label=label.Text.Trim();b.Num=n;b.Page=(int)page.Value;
 if(k==12){b.Min=0;b.Max=100;b.Cmd="";return b;}
 if(b.Min>=b.Max)throw new Exception(Lang.T("Верхний предел должен быть больше нижнего.","Upper limit must exceed lower limit."));
 if((k==0||k==13||k==5||k==9||k==10)&&(b.Min<0||b.Max>100))throw new Exception(Lang.T("Для уровня Exec и диммера выбери диапазон внутри 0…100 %.","Choose an Exec or dimmer range within 0…100%."));
 if((k==7||k==8)&&b.Min<0)throw new Exception(Lang.T("Для мастера минимум 0.","Master minimum is 0."));
 string a=attr.Text.Trim();
 if(k==6&&!System.Text.RegularExpressions.Regex.IsMatch(a,@"^[A-Za-z0-9_]+$"))throw new Exception(Lang.T("Выбери атрибут MA.","Choose an MA attribute."));
 b.Cmd=k>=1&&k<=4?"Feature $feature."+k+" At {v}":k==5?"At {v}":k==6?"Attribute \""+a+"\" At {v}":k==9?"Group "+n+" At {v}":k==10?"Fixture "+n+" At {v}":k==11?cmd.Text.Trim():"";
 if(b.Action==Act.Команда&&!Valid(b.Cmd))throw new Exception(Lang.T("В шаблоне нужен {v} или {raw}.","The template needs {v} or {raw}."));
 b.Validate(8);return b;
 }
 }

 // Edit a copy of the mapping. Relative targets use step, direction
 // and acceleration. Absolute targets map a MIDI position into limits.
 // The editor hides fields that do not apply to the selected target.
 class DialEditor:EditorBase {
 static readonly string[] choices={Lang.T("Энкодер MA 1   •   текущая группа","MA encoder 1   •   active feature"),Lang.T("Энкодер MA 2   •   текущая группа","MA encoder 2   •   active feature"),Lang.T("Энкодер MA 3   •   текущая группа","MA encoder 3   •   active feature"),Lang.T("Энкодер MA 4   •   текущая группа","MA encoder 4   •   active feature"),Lang.T("Диммер","Dimmer"),Lang.T("Конкретный атрибут","Specific attribute"),Lang.T("Экзекьютор   •   относительный","Executor   •   relative"),Lang.T("Экзекьютор   •   абсолютный","Executor   •   absolute"),"Speed Master","Rate Master",Lang.T("Отключить","Disable"),Lang.T("Своя команда   •   вручную","Custom command   •   manual")};
 public ComboBox target,attribute,mode;
 public TextBox label,cmd;
 GraphNumber num,page,step,slow,fast,boost,min,max,curve;
 CheckBox reverse,accel,pickup;
 Label note,section;
 Map original;bool loading;
 int y;CurveView graph;GraphButton relBtn,absBtn;
 public DialEditor(){
 AutoScroll=true;DoubleBuffered=true;BackColor=UI.side;ForeColor=Color.White;
 var heading=Title(Lang.T("Назначение","Assignment"));heading.ForeColor=UI.dim;heading.SetBounds(2,0,280,25);
 target=SelectBox(choices);target.SetBounds(2,28,272,32);
 note=Title("");note.ForeColor=Color.Silver;note.SetBounds(2,60,272,22);note.Font=UI.tiny;note.ForeColor=UI.dim;
 attribute=Field(Lang.T("Атрибут MA","MA attribute"),SelectBox(attrs,true));mode=Field(Lang.T("Режим","Mode"),SelectBox(new[]{Lang.T("Относительный","Relative"),Lang.T("Абсолютный","Absolute")}));
 num=Number(Lang.T("Номер","Number"),1,90);page=Number(Lang.T("Страница • 0 = Orca","Page • 0 = Orca"),0,9999);
 label=Field(Lang.T("Подпись","Label"),Add(new TextBox{BorderStyle=BorderStyle.FixedSingle}));
 cmd=Field(Lang.T("Шаблон","Template"),Add(new TextBox{BorderStyle=BorderStyle.FixedSingle}));
 min=Number(Lang.T("Минимум","Minimum"),-9999,9999);max=Number(Lang.T("Максимум","Maximum"),-9999,9999);curve=Number(Lang.T("Кривая","Curve"),0,5,2);curve.Minimum=.1m;
 step=Number(Lang.T("Базовый шаг","Base step"),0,25,2);step.Minimum=.01m;
 reverse=Add(new GraphCheck{Text=Lang.T("Инверсия","Invert")});pickup=Add(new GraphCheck{Text=Lang.T("Подхват уровня MA","MA level pickup")});
 section=Title(Lang.T("   Ускорение","   Acceleration"));section.BackColor=UI.side;section.Visible=false;
 accel=Add(new GraphCheck{Text=Lang.T("Ускорение","Acceleration")});
 slow=Number(Lang.T("Начало, шаг/с","Start, steps/s"),1,499);fast=Number(Lang.T("Максимум, шаг/с","Max, steps/s"),2,500);boost=Number(Lang.T("Множитель","Multiplier"),1,20,2);
 mode.Visible=false;((Label)mode.Tag).Visible=false;
 relBtn=Add(new GraphButton{Text=Lang.T("Относительный","Relative"),Surround=UI.side});absBtn=Add(new GraphButton{Text=Lang.T("Абсолютный","Absolute"),Surround=UI.side});
 UI.Key(relBtn);UI.Key(absBtn);
 relBtn.Click+=delegate{mode.SelectedIndex=0;};absBtn.Click+=delegate{mode.SelectedIndex=1;};
 graph=Add(new CurveView{Low=slow,High=fast,Gain=boost,Step=step});foreach(var n in new[]{slow,fast,boost,step})n.ValueChanged+=delegate{graph.Invalidate();};
 target.SelectedIndexChanged+=delegate{if(!loading)Change();};
 mode.SelectedIndexChanged+=delegate{if(!loading)Arrange();};
 accel.CheckedChanged+=delegate{if(!loading)Arrange();};
 attribute.TextChanged+=delegate{if(!loading)label.Clear();};
 num.ValueChanged+=delegate{if(!loading)label.Clear();};
 }
 public void Set(Map b){
 loading=true;original=b.Copy();
 int k=b.Action==Act.ЭнкодерMA?b.Num-1:b.Action==Act.Диммер?4:b.Action==Act.АтрибутMA?5:b.Action==Act.ЭнкодерExec?(b.Relative?6:7):b.Action==Act.Уровень?7:b.Action==Act.SpeedMaster?8:b.Action==Act.RateMaster?9:b.Action==Act.Команда?11:10;
 target.SelectedIndex=k;mode.SelectedIndex=b.Relative?0:1;attribute.Text=b.AttributeName??"Zoom";
 num.Maximum=k==8||k==9?15:90;num.Value=Math.Min(num.Maximum,b.Num);page.Value=b.Page;
 label.Text=b.Label;cmd.Text=k==11?b.Cmd:"";step.Value=(decimal)b.Step;reverse.Checked=b.Reverse;
 min.Value=b.Min;max.Value=b.Max;curve.Value=(decimal)b.Curve;pickup.Checked=b.Pickup;
 accel.Checked=b.Accel;slow.Value=b.Slow;fast.Value=b.Fast;boost.Value=(decimal)b.Boost;
 loading=false;Arrange();}
 void Change(){
 int k=target.SelectedIndex;loading=true;
 label.Clear();mode.SelectedIndex=0;
 bool keepExec=(k==6||k==7)&&(original.Action==Act.Уровень||original.Action==Act.ЭнкодерExec);
 num.Maximum=k==8||k==9?15:90;num.Value=keepExec?original.Num:1;page.Value=keepExec?original.Page:0;
 min.Value=0;max.Value=k==8?240:100;curve.Value=1;pickup.Checked=true;
 loading=false;Arrange();}
 void Row(Control c,bool show=true){
 var title=c.Tag as Label;
 c.Visible=show;if(title!=null)title.Visible=show;if(!show)return;
 if(c==mode){
 c.Visible=false;title.ForeColor=UI.dim;title.SetBounds(2,y,271,21);y+=24;
 relBtn.Lit=mode.SelectedIndex==0;absBtn.Lit=!relBtn.Lit;
 relBtn.SetBounds(2,y,136,32);absBtn.SetBounds(141,y,133,32);relBtn.Invalidate();absBtn.Invalidate();y+=40;return;}
 if(c==label||c==attribute||c==cmd){
 title.ForeColor=UI.dim;title.SetBounds(2,y,274,21);y+=24;c.SetBounds(2,y,272,32);y+=c==attribute?39:33;return;}
 if(title!=null){title.SetBounds(2,y,148,28);title.ForeColor=UI.text;c.SetBounds(161,y+2,113,28);}
 else c.SetBounds(2,y,272,30);
 y+=39;}
 void Arrange(){
 SuspendLayout();AutoScrollPosition=Point.Empty;y=87;
 int k=target.SelectedIndex;bool wheel=k<=6,rel=k==6||k<6&&mode.SelectedIndex==0,range=!rel&&k!=10;
 note.Text=k<4?Lang.T("Следует группе атрибутов в grandMA2","Follows the active feature in grandMA2"):k==4?Lang.T("Яркость выбранных приборов","Selected fixture intensity"):k==5?Lang.T("Выбери из списка или введи имя","Choose or enter an attribute name"):k==6?Lang.T("От текущего уровня MA","Relative to current MA level"):k==7?Lang.T("Уровень по положению ручки","Level follows knob position"):k<10?Lang.T("Номер мастера от 1 до 15","Master number from 1 to 15"):k==10?Lang.T("Повороты будут игнорироваться","Rotation is ignored"):Lang.T("Для шаблона используй {v} или {raw}","Use {v} or {raw} in the template");
 relBtn.Visible=absBtn.Visible=k<6;Row(attribute,k==5);Row(num,k>=6&&k<=9);Row(page,k==6||k==7);Row(cmd,k==11);
 Row(label,k!=10);Row(mode,k<6);Row(step,rel);Row(reverse,wheel);Row(min,range||k==6);Row(max,range||k==6);Row(curve,range);Row(pickup,k==7);
 y+=5;Row(accel,rel);Row(slow,rel&&accel.Checked);Row(fast,rel&&accel.Checked);Row(boost,rel&&accel.Checked);
 graph.Visible=rel&&accel.Checked;graph.SetBounds(2,y+2,272,100);ResumeLayout(true);Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
 base.OnPaint(e);e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
 foreach(Control c in Controls)if(c.Visible&&c is GraphNumber)UI.Round(e.Graphics,new Rectangle(c.Left-1,c.Top-2,c.Width+2,c.Height+4),UI.dark,UI.edge);}
 public Map Read(){
 var b=original.Copy();int k=target.SelectedIndex;
 b.Action=k<4?Act.ЭнкодерMA:k==4?Act.Диммер:k==5?Act.АтрибутMA:k==6?Act.ЭнкодерExec:k==7?Act.Уровень:k==8?Act.SpeedMaster:k==9?Act.RateMaster:k==10?Act.Отключено:Act.Команда;
 b.Num=k<4?k+1:(int)num.Value;b.Page=(int)page.Value;b.Label=label.Text.Trim();b.Cmd=k==11?cmd.Text.Trim():"";b.Up="";
 b.AttributeName=attribute.Text.Trim();b.Relative=k==6||k<6&&mode.SelectedIndex==0;b.Step=(double)step.Value;b.Reverse=reverse.Checked;
 b.Min=(int)min.Value;b.Max=(int)max.Value;b.Curve=(double)curve.Value;b.Pickup=pickup.Checked;
 b.Accel=accel.Checked;b.Slow=(int)slow.Value;b.Fast=(int)fast.Value;b.Boost=(double)boost.Value;
 return b;}
 }
 }
}

