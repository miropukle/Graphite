// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Runtime.InteropServices;
static class UI {
 public static Color Hex(string v){return ColorTranslator.FromHtml("#"+v);}
 public static readonly Color bg=Hex("171819"),top=Hex("202123"),side=Hex("212224"),dark=Hex("18191B"),bar=Hex("242527"),cell=Hex("2D2E31"),edge=Hex("414245"),line=Hex("393A3C"),text=Hex("F1F1F1"),dim=Hex("A7A9AE"),orange=Hex("FF903E"),warm=Hex("FFC18C"),run=Hex("412F23"),rim=Hex("89552D"),green=Hex("74D7AD");
 public static Font FontOf(int size,bool bold=false){return new Font(bold?"Segoe UI Semibold":"Segoe UI",size,GraphicsUnit.Pixel);}
 public static Font normal=FontOf(14),strong=FontOf(14,true),body=FontOf(13),tiny=FontOf(12),cap=FontOf(12,true),key=FontOf(13,true),number=new Font("Consolas",13,GraphicsUnit.Pixel),big=FontOf(21,true),logo=FontOf(24,true),product=FontOf(22),heading=FontOf(16,true);
 public static void About(Form owner){
 MessageBox.Show(owner,"GRAPHITE\nControl for grandMA2\nv2.13\n\nDeveloped by MiR©",Lang.T("О программе","About"),MessageBoxButtons.OK,MessageBoxIcon.Information);
 }
 [DllImport("dwmapi.dll")]
 static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
 static void StyleCaption(Form f){
 if(SystemInformation.HighContrast || Environment.OSVersion.Version.Major<6)return;
 const int DarkMode=20,CaptionColor=35,TextColor=36;
 int darkMode=1,caption=ColorTranslator.ToWin32(top),foreground=ColorTranslator.ToWin32(text);
 // Older Windows versions ignore unsupported attributes and keep the native frame.
 DwmSetWindowAttribute(f.Handle,DarkMode,ref darkMode,sizeof(int));
 DwmSetWindowAttribute(f.Handle,CaptionColor,ref caption,sizeof(int));
 DwmSetWindowAttribute(f.Handle,TextColor,ref foreground,sizeof(int));
 }
 public static void Init(Form f){
 f.HandleCreated+=delegate{StyleCaption(f);};
 if(f.IsHandleCreated)StyleCaption(f);
 f.HelpRequested+=delegate(object sender,HelpEventArgs e){e.Handled=true;About(f);};
 f.AutoScaleMode=AutoScaleMode.None;f.Font=normal;f.BackColor=bg;f.ForeColor=text;f.MinimumSize=new Size(970,720);f.StartPosition=FormStartPosition.CenterScreen;
 var a=Screen.PrimaryScreen.WorkingArea;f.ClientSize=new Size(Math.Min(1440,a.Width-34),Math.Min(948,a.Height-52));
 }
 public static void T(Graphics g,string s,Font f,Color c,int x,int y,int w,int h,int align=0){
 if(w<2||h<2||String.IsNullOrEmpty(s))return;
 TextRenderer.DrawText(g,s,f,new Rectangle(x,y,w,h),c,TextFormatFlags.NoPadding|TextFormatFlags.NoPrefix|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|(align==1?TextFormatFlags.HorizontalCenter:align==2?TextFormatFlags.Right:0));}
 public static void Fill(Graphics g,Color c,int x,int y,int w,int h){if(w<1||h<1)return;using(var b=new SolidBrush(c))g.FillRectangle(b,x,y,w,h);}
 public static void Round(Graphics g,Rectangle r,Color fill,Color border,int rad=6){
 if(r.Width<2||r.Height<2)return;int x=r.X,y=r.Y,w=r.Width-1,h=r.Height-1,d=Math.Min(Math.Min(w,h),rad*2);
 using(var p=new GraphicsPath()){p.AddArc(x,y,d,d,180,90);p.AddArc(x+w-d,y,d,d,270,90);p.AddArc(x+w-d,y+h-d,d,d,0,90);p.AddArc(x,y+h-d,d,d,90,90);p.CloseFigure();
 using(var b=new SolidBrush(fill))g.FillPath(b,p);if(border!=fill)using(var pen=new Pen(border))g.DrawPath(pen,p);}}
 public static void Dot(Graphics g,Color c,int x,int y,int d){using(var b=new SolidBrush(c))g.FillEllipse(b,x,y,d,d);}
 public static void Header(Graphics g,int w,int h,bool orca,bool online,string device){
 g.SmoothingMode=SmoothingMode.AntiAlias;Fill(g,top,0,0,w,67);Fill(g,line,0,67,w,1);
 Fill(g,top,0,h-44,w,44);Fill(g,line,0,h-44,w,1);
 using(var p=new Pen(orange,4){StartCap=LineCap.Round,EndCap=LineCap.Round}){
 g.DrawLine(p,24,28,24,41);g.DrawLine(p,32,21,32,45);g.DrawLine(p,40,25,40,39);g.DrawLine(p,48,33,48,45);}
 T(g,"GRAPHITE",big,text,63,8,126,30);
 T(g,orca?"ORCA":"APC",key,orange,64,35,52,22);
 T(g,"v2.13",tiny,dim,115,35,66,22,2);
 Fill(g,edge,193,21,1,25);T(g,device,normal,dim,211,0,w-775,67);
 Dot(g,online?green:orange,23,h-25,7);T(g,"MIDI",key,dim,40,h-44,44,44);Fill(g,edge,86,h-31,1,18);
 }

 // The orange fill represents normalized MA feedback. The handle
 // represents the physical position. These may differ before pickup
 // or when the assigned range covers only part of the MA scale.
 // Missing feedback must remain distinct from a known zero level.
 public static void Strip(Graphics g,Rectangle r,string label,string id,string name,int physical,int slider,bool valid,double lev,string value,int dir,bool hot){
 int x=r.X,z=r.Y,bw=r.Width,by=r.Bottom,pad=bw<110?7:12;
 UI.Round(g,r,hot?UI.run:UI.bar,hot?UI.rim:UI.line);
 UI.T(g,label,UI.number,UI.dim,x+pad,z+5,28,20);
 UI.T(g,id,UI.number,UI.dim,x+31,z+5,bw-31-pad,20,2);
 UI.T(g,name,UI.key,UI.text,x+pad,z+25,bw-2*pad,20);
 int track=by-z-67,ty=z+55,tx=x+pad+14;
 if(track>=16){
 for(int i=0;i<=8;i++){int yy=ty+track*i/8;UI.Fill(g,UI.Hex("58595A"),tx-14,yy,5,1);UI.Fill(g,UI.Hex("58595A"),tx+9,yy,5,1);}
 UI.Round(g,new Rectangle(tx-3,ty,7,track),UI.dark,UI.dark,3);
 int filled=(int)(track*lev);if(filled>1)UI.Round(g,new Rectangle(tx-3,ty+track-filled,7,filled),UI.orange,UI.orange,3);
 if(physical>=0){int yy=ty+track-track*slider/127;UI.Round(g,new Rectangle(tx-15,yy-7,31,15),UI.Hex("606165"),UI.dark,3);UI.Fill(g,Color.LightGray,tx-13,yy,27,2);}
 }
 int left=track>=16?x+pad+33:x+4;
 UI.T(g,value,bw>117&&track>38?UI.big:UI.strong,UI.text,left,z+44, x+bw-pad-left,Math.Max(16,by-z-47-(track>38?11:0)),2);
 if(track>38)UI.T(g,physical>=0?(dir==1?"↑ ":dir<0?"↓ ":"")+Math.Round(physical*100/127.0)+"%":valid?"":Lang.T("Жду MA","Wait MA"),UI.tiny,dir!=0?UI.orange:UI.dim,left,z+46+(by-z-44)/2,x+bw-pad-left,20,2);

 }
 public static void Tile(Graphics g,Rectangle r,string id,string name,string tag,bool active,bool selected,bool empty=false,bool center=false,string cue=null){
 int x=r.X,y=r.Y,w=r.Width,h=r.Height;
 Round(g,r,active||selected?run:empty?top:center?bar:cell,selected?orange:active?rim:empty?cell:edge);
 if(active&&!selected)Round(g,new Rectangle(x,y+8,4,h-16),orange,orange,2);
 if(center||h<36){
 if(center&&h>48&&!String.IsNullOrEmpty(id)){T(g,id,normal,dim,x+4,y+4,w-8,(h-7)/2,1);y+=h/2-2;h=h/2;}
 T(g,name,w<84?cap:strong,selected||active?warm:text,x+3,y,w-6,h,1);return;}
 int m=w<94?6:10;var c=active?warm:empty?Hex("83868A"):dim;
 if(w<80&&id.Length>=4&&tag=="V+AT")tag="AT";int tw=active?12:String.IsNullOrEmpty(tag)?0:Math.Min(w/2,tag.Length*7+3);
 T(g,id,number,c,x+m,y+3,w-2*m-tw,Math.Min(22,h/2));
 T(g,active?"▶":tag,tiny,active?orange:dim,x+w-tw-m,y+3,tw+2,Math.Min(22,h/2),2);
 bool detail=h>=70&&!String.IsNullOrWhiteSpace(cue);
 T(g,name,w<96?key:strong,active?warm:text,x+m,detail?y+22:y+h-Math.Min(30,h/2+1),w-m-4,Math.Min(24,h/2+1));
 if(detail)T(g,cue,tiny,dim,x+m,y+h-24,w-2*m,20);}

 // The caller supplies a normalized display value. For relative
 // controls the arc may indicate step size rather than a position;
 // never use the rendered angle to calculate outgoing commands.
 public static void Knob(Graphics g,Rectangle r,string id,string label,string detail,bool picked,bool hot,double fraction){
 int x=r.X,y=r.Y,w=r.Width,h=r.Height;
 Round(g,r,picked?run:bar,picked?orange:edge,8);
 T(g,id,tiny,picked?orange:dim,x+6,y+3,24,18);
 int d=Math.Min(Math.Min(w-22,h-56),78);int cx=x+w/2,cy=y+(h-47)/2+3;if(w<82){d=Math.Min(d,h-71);cy+=6;}
 if(d>22){int a=d/2;
 using(var pen=new Pen(dim,1)){
 for(int j=0;j<=26;j++){double p=(140+j*10)*Math.PI/180;double c=Math.Cos(p),s=Math.Sin(p);int b=a-(j%13==0?4:2);
 g.DrawLine(pen,cx+(float)(a*c),cy+(float)(a*s),cx+(float)(b*c),cy+(float)(b*s));}
 int t=a-7;
 Dot(g,Hex("101113"),cx-t-2,cy-t-2,2*t+4);
 pen.Width=3;pen.Color=hot?warm:orange;pen.StartCap=pen.EndCap=LineCap.Round;
 double angle=260*Math.Min(1,Math.Max(0,fraction));
 if(angle>0)g.DrawArc(pen,cx-t,cy-t,2*t,2*t,140,(float)angle);
 t=Math.Max(4,t-5);var face=new Rectangle(cx-t,cy-t,t*2,t*2);
 using(var brush=new LinearGradientBrush(face,Hex("595A5F"),cell,90f))g.FillEllipse(brush,face);
 double pos=(140+angle)*Math.PI/180;pen.Color=text;pen.Width=2.5f;
 g.DrawLine(pen,cx+(float)(Math.Cos(pos)*t*.55),cy+(float)(Math.Sin(pos)*t*.55),cx+(float)(Math.Cos(pos)*(t-2)),cy+(float)(Math.Sin(pos)*(t-2)));}}
 if(w<91&&label.StartsWith(Lang.T("Энкодер ","Encoder ")))label=label.Replace(Lang.T("Энкодер ","Encoder "),"MA ");T(g,label,w<90?cap:key,text,x+3,y+h-46,w-6,21,1);
 T(g,detail,tiny,picked||hot?orange:dim,x+2,y+h-24,w-4,19,1);}
 public static void Switch(Graphics g,int x,int y,bool on){Round(g,new Rectangle(x,y,33,19),on?orange:edge,on?orange:edge,10);Dot(g,on?dark:text,x+(on?17:3),y+3,12);}
 public static void Key(Button b){b.FlatAppearance.BorderSize=0;b.UseVisualStyleBackColor=false;b.Font=key;b.ForeColor=text;b.BackColor=cell;}
}
class GraphButton:Button{
 public bool Lit,ToggleStyle,Online;public Color Surround=UI.bg;
 bool hover,down;
 protected override void OnMouseEnter(EventArgs e){base.OnMouseEnter(e);hover=true;Invalidate();}
 protected override void OnMouseLeave(EventArgs e){base.OnMouseLeave(e);hover=down=false;Invalidate();}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);down=true;Invalidate();}
 protected override void OnMouseUp(MouseEventArgs e){base.OnMouseUp(e);down=false;Invalidate();}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(Surround);
 bool test=Text.StartsWith("TEST "),live=Text.StartsWith("LIVE ");
 Color fill=live?UI.Hex("A82E27"):test?UI.run:Lit?UI.orange:UI.cell;
 if(hover&&Enabled)fill=ControlPaint.Light(fill,.12f);
 if(down)fill=UI.rim;
 if(ToggleStyle){UI.Switch(g,3,(Height-18)/2,Lit);UI.T(g,Text,UI.key,Enabled?UI.text:UI.dim,44,0,Width-44,Height);return;}
 UI.Round(g,ClientRectangle,fill,Focused&&ShowFocusCues?UI.orange:test?UI.rim:Lit?fill:UI.edge);
 if(Online)UI.Dot(g,UI.green,10,(Height-7)/2,7);UI.T(g,Text,UI.key,!Enabled?UI.dim:test?UI.warm:Lit?UI.dark:UI.text,4,0,Width-8,Height,1);}
}
class GraphCheck:CheckBox {
 public GraphCheck(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(UI.side);g.SmoothingMode=SmoothingMode.AntiAlias;UI.T(g,Text,UI.normal,Enabled?UI.text:UI.dim,0,0,Width-42,Height);UI.Switch(g,Width-35,(Height-18)/2,Checked);if(Focused&&ShowFocusCues)ControlPaint.DrawFocusRectangle(g,ClientRectangle);}
}

// Preview the same smoothstep transition as Orca.DynamicStep.
// This graph describes steady motion; it does not simulate the
// input filter, pauses or direction reversals.
class CurveView:Control{
 public GraphNumber Low,High,Gain,Step;
 public CurveView(){DoubleBuffered=true;}
 protected override void OnPaint(PaintEventArgs e){
 var g=e.Graphics;g.SmoothingMode=SmoothingMode.AntiAlias;g.Clear(UI.side);UI.Round(g,ClientRectangle,UI.dark,UI.line);
 double a=(double)Low.Value,b=Math.Max(a+1,(double)High.Value),k=(double)Gain.Value,s=(double)Step.Value;
 int w=Width-28;double end=Math.Max(40,b*1.25);
 using(var p=new Pen(UI.edge){DashStyle=DashStyle.Dash}){
 for(int i=0;i<3;i++)g.DrawLine(p,14,15+i*24,Width-14,15+i*24);
 foreach(double val in new[]{a,b})g.DrawLine(p,14+(int)(w*val/end),12,14+(int)(w*val/end),68);}
 var pts=new PointF[w+1];for(int i=0;i<=w;i++){double t=Math.Min(1,Math.Max(0,(i*end/w-a)/(b-a)));pts[i]=new PointF(i+14,63-(float)(48*(Math.Min(25,s*(1+(k-1)*t*t*(3-2*t)))-s)/Math.Max(.01,Math.Min(25,s*k)-s)));}
 using(var path=new GraphicsPath()){path.AddLines(pts);path.AddLine(w+14,72,14,72);path.CloseFigure();using(var f=new LinearGradientBrush(new Rectangle(0,0,Width,73),Color.FromArgb(68,UI.orange),Color.Transparent,90f))g.FillPath(f,path);}
 using(var pen=new Pen(UI.orange,2))g.DrawLines(pen,pts);
 foreach(double val in new[]{a,b}){var point=pts[(int)(val*w/end)];UI.Dot(g,UI.orange,(int)point.X-3,(int)point.Y-3,7);}
 UI.T(g,Lang.T("Медленно  ×1","Slow  ×1"),UI.tiny,UI.dim,12,73,125,21);UI.T(g,Lang.T("Быстро  ×","Fast  ×")+k.ToString("0.##"),UI.tiny,UI.dim,Width-139,73,126,21,2);}
}
class GraphNumber:Panel{
 readonly Panel clip=new Panel();
 readonly NumericUpDown val=new NumericUpDown{BorderStyle=BorderStyle.None,TextAlign=HorizontalAlignment.Center,BackColor=UI.dark,ForeColor=UI.text,Font=UI.body};
 public event EventHandler ValueChanged{add{val.ValueChanged+=value;}remove{val.ValueChanged-=value;}}
 public decimal Value{get{return val.Value;}set{val.Value=value;}}
 public decimal Minimum{get{return val.Minimum;}set{val.Minimum=value;}}
 public decimal Maximum{get{return val.Maximum;}set{val.Maximum=value;}}
 public int DecimalPlaces{get{return val.DecimalPlaces;}set{val.DecimalPlaces=value;}}
 public decimal Increment{get{return val.Increment;}set{val.Increment=value;}}
 public GraphNumber(){DoubleBuffered=true;BackColor=UI.dark;clip.BackColor=UI.dark;clip.Controls.Add(val);Controls.Add(clip);Resize+=delegate{Fit();};Fit();}
 int Wing{get{return Width<90?16:25;}}
 void Fit(){clip.SetBounds(Wing,Math.Max(0,(Height-val.Height)/2),Math.Max(12,Width-2*Wing),val.Height);val.Width=clip.Width+SystemInformation.VerticalScrollBarWidth;}
 protected override void OnPaint(PaintEventArgs e){var g=e.Graphics;g.Clear(UI.dark);UI.T(g,"−",UI.strong,UI.dim,0,0,Wing,Height,1);UI.T(g,"+",UI.strong,UI.dim,Width-Wing,0,Wing,Height,1);}
 protected override void OnMouseDown(MouseEventArgs e){base.OnMouseDown(e);if(e.Button!=MouseButtons.Left)return;
 if(e.X<Wing)val.DownButton();else if(e.X>=Width-Wing)val.UpButton();}
#if CHECK
 public void Verify(){if(clip.Left<Wing||clip.Right>Width-Wing)throw new Exception("step control width");
 decimal old=Value;if(Value<Maximum){OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,Width-5,6,0));
 if(Value<=old)throw new Exception("step up");OnMouseDown(new MouseEventArgs(MouseButtons.Left,1,5,6,0));Value=old;}}
#endif
}
class GraphCombo:ComboBox{
 protected override void WndProc(ref Message m){
 base.WndProc(ref m);
 if((m.Msg!=15&&m.Msg!=792)||!IsHandleCreated||Width<30)return;
 using(var g=m.Msg==792&&m.WParam!=IntPtr.Zero?Graphics.FromHdc(m.WParam):Graphics.FromHwnd(Handle)){
 int x=Width-25;int y=Height/2;
 UI.Fill(g,UI.dark,x,0,25,Height);
 using(var p=new Pen(Focused?UI.orange:UI.edge))g.DrawRectangle(p,0,0,Width-1,Height-1);
 using(var p=new Pen(UI.dim,1.5f)){g.SmoothingMode=SmoothingMode.AntiAlias;g.DrawLines(p,new[]{new Point(x+7,y-2),new Point(x+12,y+3),new Point(x+17,y-2)});}
 }}}

