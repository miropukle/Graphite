// SPDX-License-Identifier: GPL-3.0-only
// Copyright (C) 2026 MiR©
using System;
using System.IO;
using System.Threading;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Runtime.InteropServices;
using System.Linq;
using System.Globalization;
partial class Deck<Slot>{
 public static partial class Orca{
 static readonly int[] addr={48,1,2,9,11,12,13,14};
 static int sz=IntPtr.Size==8?120:64;
 static Dictionary<IntPtr,IntPtr> buffers=new Dictionary<IntPtr,IntPtr>();
 static ConcurrentQueue<IntPtr> rx=new ConcurrentQueue<IntPtr>();
 static AutoResetEvent signal=new AutoResetEvent(false);
 static IntPtr tx;
 static int[] initial=Enumerable.Repeat(-1,8).ToArray();
 static int changed,configured=-1;
 static volatile int ready=-1;
 static volatile string health=Lang.T("Ожидание MIDI","Waiting for MIDI");
 static bool Relative(Map b){return b.Wheel()&&b.Relative;}
 static int Mask(Map[] m){int r=0;for(int i=0;i<8;i++)if(Relative(m[i]))r|=1<<i;return r;}
 static IntPtr Header(int size){
 var p=Marshal.AllocHGlobal(sz);Marshal.Copy(new byte[sz],0,p,sz);
 Marshal.WriteIntPtr(p,Marshal.AllocHGlobal(size));Marshal.WriteInt32(p,IntPtr.Size,size);return p;}
 static void Free(IntPtr p){Marshal.FreeHGlobal(Marshal.ReadIntPtr(p));Marshal.FreeHGlobal(p);}
 static void Prepare(){
 for(int i=0;i<24;i++){
 var p=Header(256);if(midiInPrepareHeader(handle,p,sz)!=0){Free(p);throw new IOException("SysEx IN");}
 buffers.Add(p,Marshal.ReadIntPtr(p));Check(midiInAddBuffer(handle,p,sz),Lang.T("Буфер ORCA","ORCA buffer"));}}
 static void DisposeRx(IntPtr h){
 midiInReset(h);foreach(var p in buffers.Keys)if(midiInUnprepareHeader(h,p,sz)==0)Free(p);
 buffers.Clear();IntPtr v;while(rx.TryDequeue(out v)){}}
 static void OpenTx(){
 IntPtr buf=Marshal.AllocHGlobal(128);int found=-1;
 try{for(int j=0;j<midiOutGetNumDevs();j++)if(midiOutGetDevCapsW(j,buf,84)==0&&Marshal.PtrToStringUni(IntPtr.Add(buf,8))=="ORCA PAD 48"){
 if(found!=-1)throw new IOException(Lang.T("Две ORCA","Two ORCA devices"));found=j;}}
 finally{Marshal.FreeHGlobal(buf);}
 if(found<0)throw new IOException(Lang.T("Нет ORCA OUT","No ORCA OUT"));
 Check(midiOutOpen(out tx,found,IntPtr.Zero,IntPtr.Zero,0),"ORCA OUT");}
 static void PacketO(int i,int param,int val){
 if(val>=0&&(param!=0||val>127||i<0||i>7))throw new InvalidOperationException();
 var bytes=new List<byte>{240,0,32,107,127,66,(byte)(val<0?1:2),0,(byte)param,(byte)Address(i,param)};
 if(val>=0)bytes.Add((byte)val);bytes.Add(247);
 var p=Header(bytes.Count);
 Marshal.Copy(bytes.ToArray(),0,Marshal.ReadIntPtr(p),bytes.Count);
 Check(midiOutPrepareHeader(tx,p,sz),"Prepare OUT");
 try{Check(midiOutLongMsg(tx,p,sz),"SysEx OUT");
 for(int n=0;n<150&&(Marshal.ReadInt32(p,IntPtr.Size*2+8)&1)==0;n++)Thread.Sleep(2);
 }finally{if(midiOutUnprepareHeader(tx,p,sz)==0)Free(p);}
 Thread.Sleep(18);}
 static readonly int[] counters={48,11,2,13,1,12,9,14};
 static int Address(int i,int field){return field==0?counters[i]:addr[i];}
 static int Take(int id,int field){
 int result=-1;IntPtr p;
 while(rx.TryDequeue(out p)){
 if(!buffers.ContainsKey(p))continue;
 if(Marshal.ReadInt32(p,IntPtr.Size+4)==12){
 var b=new byte[12];Marshal.Copy(buffers[p],b,0,12);
 if(b[0]==240&&b[1]==0&&b[2]==32&&b[3]==107&&b[4]==127&&b[5]==66&&b[6]==2&&b[7]==0&&b[8]==field&&b[9]==id&&b[11]==247)result=b[10];}
 Marshal.WriteInt32(p,IntPtr.Size+4,0);Check(midiInAddBuffer(handle,p,sz),"ORCA RX");
 }return result;}
 static int Query(int i,int field){
 Take(-1,-1);PacketO(i,field,-1);long end=mono.ElapsedMilliseconds+190;
 do{int v=Take(Address(i,field),field);if(v>=0)return v;signal.WaitOne(12);}while(mono.ElapsedMilliseconds<end);
 throw new IOException(Lang.T("Нет ответа ","No response ")+Id(i));}

 static readonly AutoResetEvent centerWake=new AutoResetEvent(false);
 static bool[] waiting=new bool[8];
 static int[] request=new int[8];
 static int Baseline(int i,int old,int v){
 if(v>26&&v<101)waiting[i]=false;
 if(!waiting[i]&&ready>=0&&(ready&(1<<i))!=0&&(v<=20||v>=108)){
 waiting[i]=true;Interlocked.Exchange(ref request[i],1);centerWake.Set();}
 if(old>=0&&Math.Abs(v-old)>24){
 if((old<=26||old>=101)&&Math.Abs(v-64)<=16)return 64;
 return -1;}
 return old;}
 static void Center(int i){
 Interlocked.Exchange(ref request[i],0);
 PacketO(i,0,64);
 int actual=Query(i,0);
 if(Math.Abs(actual-64)>20)throw new IOException(Lang.T("Сбой центра ","Centering failed ")+Id(i));
 TraceMidi("CENTER "+Id(i)+" "+actual);}
 static void Configure(int mask){
 ready=-1;health=Lang.T("Сверка","Checking");
 if(mask!=0&&tx==IntPtr.Zero)OpenTx();
 for(int i=0;i<8;i++){
 int bit=1<<i;
 if(((mask|changed)&bit)==0)continue;
 if(Query(i,3)!=cc[i]||Query(i,1)!=1||Query(i,6)!=0)throw new IOException(Lang.T("Проверь пресет ","Check preset ")+Id(i));
 if((mask&bit)!=0){
 if(initial[i]<0)initial[i]=Query(i,0);
 changed|=bit;Center(i);}
 else ReturnValue(i);
 }
 configured=mask;ready=mask;health=mask==0?"":"Auto 64";}
 static void Hardware(){
 int mask=Mask(mapO);
 try{
 if(configured!=mask)Configure(mask);
 else Take(-1,-1);
 if(ready<0)return;
 for(int i=0;i<8;i++)if((mask&(1<<i))!=0&&Volatile.Read(ref request[i])!=0)Center(i);
 }catch(Exception e){health=e.Message;TraceMidi("ORCA "+health);configured=mask;ready=-1;}}
 static void ReturnValue(int i){
 PacketO(i,0,initial[i]);if(Query(i,0)!=initial[i])throw new IOException(Lang.T("Возврат ","Restore ")+Id(i));
 changed&=~(1<<i);initial[i]=-1;}
 static void Restore(){
 ready=-1;
 for(int i=0;i<8;i++)if((changed&(1<<i))!=0&&tx!=IntPtr.Zero){
 try{if(Query(i,3)==cc[i]&&Query(i,1)==1&&Query(i,6)==0)ReturnValue(i);}catch(Exception e){TraceMidi("Restore "+Id(i)+" "+e.Message);}}
 TraceMidi("ORCA restore outstanding "+changed);
 if(tx!=IntPtr.Zero){midiOutClose(tx);tx=IntPtr.Zero;}
 configured=-1;changed=0;initial=Enumerable.Repeat(-1,8).ToArray();}
 }
}

