// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.ComponentModel;
using System.Collections.Generic;
using System.Linq;

// Keys are stable command identifiers. Values are ordered Windows
// virtual-key chords. Changing the UI language must not translate
// the stored identifier or change the onPC shortcut mapping.
public class ShortcutConverter:StringConverter {
 public static readonly SortedDictionary<string,ushort[]> Table=new SortedDictionary<string,ushort[]>(StringComparer.OrdinalIgnoreCase){
 {"0",new ushort[]{48}},
 {"1",new ushort[]{49}},
 {"2",new ushort[]{50}},
 {"3",new ushort[]{51}},
 {"4",new ushort[]{52}},
 {"5",new ushort[]{53}},
 {"6",new ushort[]{54}},
 {"7",new ushort[]{55}},
 {"8",new ushort[]{56}},
 {"9",new ushort[]{57}},
 {"ALIGN",new ushort[]{17,65}},
 {"ASSIGN",new ushort[]{18,65}},
 {"AT",new ushort[]{65}},
 {"BACKGROUND",new ushort[]{18,66}},
 {"BACKUP",new ushort[]{17,18,66}},
 {"BLACKOUT",new ushort[]{17,66}},
 {"BLIND",new ushort[]{66}},
 {"BUTTONPAGEMINUS",new ushort[]{17,34}},
 {"BUTTONPAGEPLUS",new ushort[]{17,33}},
 {"CHANNEL",new ushort[]{67}},
 {"CHANNELPAGEMINUS",new ushort[]{18,34}},
 {"CHANNELPAGEPLUS",new ushort[]{18,33}},
 {"CLEAR",new ushort[]{46}},
 {"COMMANDOVERLAY",new ushort[]{17,18,121}},
 {"COMMANDWINDOW",new ushort[]{17,18,112}},
 {"COPY",new ushort[]{17,67}},
 {"CUE",new ushort[]{18,67}},
 {"DEFGOMINUS",new ushort[]{17,32}},
 {"DEFGOPLUS",new ushort[]{32}},
 {"DEFPAUSE",new ushort[]{18,32}},
 {"DELETE",new ushort[]{17,68}},
 {"DOT",new ushort[]{110}},
 {"DOWN",new ushort[]{40}},
 {"EDIT",new ushort[]{69}},
 {"EFFECT",new ushort[]{18,69}},
 {"ENCODER",new ushort[]{17,18,69}},
 {"ESCAPE",new ushort[]{27}},
 {"EXECUTOR",new ushort[]{88}},
 {"EXECUTOR1-15WINDOW",new ushort[]{17,18,118}},
 {"EXECUTOR16-30WINDOW",new ushort[]{17,18,119}},
 {"EXTERN1",new ushort[]{17,18,116}},
 {"EXTERN2",new ushort[]{17,18,117}},
 {"FADERPAGEMINUS",new ushort[]{34}},
 {"FADERPAGEPLUS",new ushort[]{33}},
 {"FIX",new ushort[]{17,18,70}},
 {"FIXTURE",new ushort[]{70}},
 {"FREEZE",new ushort[]{18,70}},
 {"FULL",new ushort[]{17,70}},
 {"GOMINUS",new ushort[]{17,18,71}},
 {"GOPLUS",new ushort[]{17,71}},
 {"GOTO",new ushort[]{18,71}},
 {"GROUP",new ushort[]{71}},
 {"HELP",new ushort[]{17,18,72}},
 {"HIGHLIGHT",new ushort[]{72}},
 {"IF",new ushort[]{73}},
 {"LEARN",new ushort[]{17,76}},
 {"LIST",new ushort[]{76}},
 {"MACRO",new ushort[]{77}},
 {"MASTERSWINDOW",new ushort[]{17,18,120}},
 {"MINUS",new ushort[]{109}},
 {"MOVE",new ushort[]{17,77}},
 {"NEXT",new ushort[]{39}},
 {"OFF",new ushort[]{79}},
 {"ON",new ushort[]{17,79}},
 {"OOPS",new ushort[]{8}},
 {"PAGE",new ushort[]{18,80}},
 {"PAUSE",new ushort[]{17,80}},
 {"PLEASE",new ushort[]{13}},
 {"PLUS",new ushort[]{107}},
 {"PRESET",new ushort[]{80}},
 {"PREVIEW",new ushort[]{17,18,80}},
 {"PREVIOUS",new ushort[]{37}},
 {"SCREEN2",new ushort[]{17,18,113}},
 {"SCREEN3",new ushort[]{17,18,114}},
 {"SCREEN4",new ushort[]{17,18,115}},
 {"SELECT",new ushort[]{17,83}},
 {"SEQUENCE",new ushort[]{18,83}},
 {"SET",new ushort[]{35}},
 {"SETUP",new ushort[]{123}},
 {"SOLO",new ushort[]{17,18,83}},
 {"STORE",new ushort[]{83}},
 {"TEMP",new ushort[]{17,18,84}},
 {"THRU",new ushort[]{111}},
 {"TIME",new ushort[]{17,84}},
 {"TOOLS",new ushort[]{17,123}},
 {"TOP",new ushort[]{18,84}},
 {"U1",new ushort[]{18,112}},
 {"U2",new ushort[]{18,113}},
 {"U3",new ushort[]{18,114}},
 {"UP",new ushort[]{38}},
 {"UPDATE",new ushort[]{85}},
 {"USER1",new ushort[]{17,85}},
 {"USER2",new ushort[]{18,85}},
 {"VIEW",new ushort[]{86}},
 {"X1",new ushort[]{112}},
 {"X10",new ushort[]{121}},
 {"X11",new ushort[]{17,112}},
 {"X12",new ushort[]{17,113}},
 {"X13",new ushort[]{17,114}},
 {"X14",new ushort[]{17,115}},
 {"X15",new ushort[]{17,116}},
 {"X16",new ushort[]{17,117}},
 {"X17",new ushort[]{17,118}},
 {"X18",new ushort[]{17,119}},
 {"X19",new ushort[]{17,120}},
 {"X2",new ushort[]{113}},
 {"X20",new ushort[]{17,121}},
 {"X3",new ushort[]{114}},
 {"X4",new ushort[]{115}},
 {"X5",new ushort[]{116}},
 {"X6",new ushort[]{117}},
 {"X7",new ushort[]{118}},
 {"X8",new ushort[]{119}},
 {"X9",new ushort[]{120}}
 };
 public override bool GetStandardValuesSupported(ITypeDescriptorContext c){
 if(c==null||c.Instance==null)return false;
 var p=TypeDescriptor.GetProperties(c.Instance)["Action"];
 return p!=null&&p.GetValue(c.Instance).ToString()=="КлавишаOnPC";}
 public override bool GetStandardValuesExclusive(ITypeDescriptorContext c){return GetStandardValuesSupported(c);}
 public override StandardValuesCollection GetStandardValues(ITypeDescriptorContext c){return new StandardValuesCollection(Table.Keys.ToArray());}
}
partial class Deck<Slot>{
 public static partial class Orca{
 static INPUT KeyEvent(ushort key,bool up){var a=new INPUT();a.type=1;a.p.k.vk=key;a.p.k.flags=(up?2u:0u)|((key>=33&&key<=40||key==46||key==111)?1u:0u);return a;}

 // Press modifiers before the final key, then unwind in reverse.
 // LocalKey checks the foreground process and window again just
 // before SendInput to reduce the risk of typing in another app.
 static INPUT[] KeysFor(string k){
 ushort[] chord;
 if(!ShortcutConverter.Table.TryGetValue(k,out chord))throw new ArgumentException(Lang.T("Выбери клавишу onPC из списка «При нажатии».","Choose an onPC key from the On press list."));
 return chord.Select(x=>KeyEvent(x,false)).Concat(chord.Reverse().Select(x=>KeyEvent(x,true))).ToArray();}
 static void LocalKey(string k){
 if(!connected||!live)return;
 try{
 var h=GetForegroundWindow();uint pid;GetWindowThreadProcessId(h,out pid);
 using(var p=Process.GetProcessById((int)pid)){
 if(!String.Equals(p.ProcessName,"gma2onpc",StringComparison.OrdinalIgnoreCase)||p.MainWindowHandle!=h){msg=Lang.T("Выведи главное окно grandMA2 onPC на передний план","Bring the main grandMA2 onPC window to the front");return;}}
 foreach(int v in new[]{16,17,18,91,92,(int)ShortcutConverter.Table[k].Last()})if(GetAsyncKeyState(v)<0){msg=Lang.T("Отпусти клавиши клавиатуры","Release the keyboard keys");return;}
 var keys=KeysFor(k);
 if(GetForegroundWindow()!=h||!live||!connected)return;
 if(SendInput((uint)keys.Length,keys,Marshal.SizeOf(typeof(INPUT)))!=keys.Length)msg=Lang.T("Windows не приняла сочетание ","Windows rejected shortcut ")+k;
 else TraceMidi("onPC shortcut "+k);
 }catch(Exception e){msg="onPC: "+e.Message;}
 }
 }
}

