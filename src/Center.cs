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
 // ORCA PAD48 encoder SysEx: observations from the LAudio unit without "H"
 // in its serial number. These are the bytes used by this driver, not a
 // vendor specification. Verify a different revision with reads first.
 //
 // The shaft turns freely. In the tested preset, rotation sends absolute
 // 7-bit CC values. At 0 or 127 there is no more travel in one direction.
 // To emulate endless relative motion, we periodically write 64 to the
 // device's running counter and integrate the next CC deltas in Orca.cs.
 // 64 is an internal reference, never a physical angle or an MA level.
 //
 // Three identifiers refer to each physical knob. Column order is physical
 // left to right. CC numbers are decimal as in tests/ORCA-MIDI-map.csv.
 // The two address rows are HEX. The C# arrays use decimal literals.
 //
 //     knob                 R1 R2 R3 R4 R5 R6 R7 R8
 //     MIDI CC (decimal)     7 74 71 76 77 93 73 75
 //     config: addr         30 01 02 09 0B 0C 0D 0E
 //     field 00: counters   30 0B 02 0D 01 0C 09 0E
 //
 // We matched CC events to field 00 readbacks after moving individual
 // knobs. For example, R2 emitted CC 74 ending at 36. Address 0B then
 // read 36, although its configuration fields describe R5. Reusing addr
 // for field 00 can move a different knob's counter and leave R2 stuck
 // at the end of its MIDI range. See Address() and the examples below.
 static readonly int[] addr={48,1,2,9,11,12,13,14};
 static int sz=IntPtr.Size==8?120:64;
 static Dictionary<IntPtr,IntPtr> buffers=new Dictionary<IntPtr,IntPtr>();
 static ConcurrentQueue<IntPtr> rx=new ConcurrentQueue<IntPtr>();
 static AutoResetEvent signal=new AutoResetEvent(false);
 static IntPtr tx;

 // One bit per knob, bit 0 = R1. initial stores the pre-write value
 // (-1 means unsampled). changed tracks possible writes still owed a
 // restore. configured records the last attempted relative-knob mask.
 // ready is published only after configuration succeeds. A negative
 // value disables new centering requests, while zero is a valid mask.
 static int[] initial=Enumerable.Repeat(-1,8).ToArray();
 static int changed,configured=-1;
 static volatile int ready=-1;
 static volatile string health=Lang.T("Ожидание MIDI","Waiting for MIDI");
 static bool Relative(Map b){return b.Wheel()&&b.Relative;}
 static int Mask(Map[] m){int r=0;for(int i=0;i<8;i++)if(Relative(m[i]))r|=1<<i;return r;}

 // WinMM retains pointers asynchronously. Each MIDIHDR and its lpData
 // payload live in separate unmanaged allocations. sz is the native
 // header size, not the number of bytes in the SysEx message.
 static IntPtr Header(int size){
 var p=Marshal.AllocHGlobal(sz);Marshal.Copy(new byte[sz],0,p,sz);
 Marshal.WriteIntPtr(p,Marshal.AllocHGlobal(size));Marshal.WriteInt32(p,IntPtr.Size,size);return p;}
 static void Free(IntPtr p){Marshal.FreeHGlobal(Marshal.ReadIntPtr(p));Marshal.FreeHGlobal(p);}

 // Queue input buffers before midiInStart. The MIM_LONGDATA callback
 // hands completed header pointers to rx. Take() consumes and requeues
 // them on the listener thread. Only short messages enter the CC path.
 static void Prepare(){
 for(int i=0;i<24;i++){
 var p=Header(256);if(midiInPrepareHeader(handle,p,sz)!=0){Free(p);throw new IOException("SysEx IN");}
 buffers.Add(p,Marshal.ReadIntPtr(p));Check(midiInAddBuffer(handle,p,sz),Lang.T("Буфер ORCA","ORCA buffer"));}}

 // Reset returns queued headers to the application. Free only headers
 // that WinMM successfully unprepared, then drop stale callback entries.
 static void DisposeRx(IntPtr h){
 midiInReset(h);foreach(var p in buffers.Keys)if(midiInUnprepareHeader(h,p,sz)==0)Free(p);
 buffers.Clear();IntPtr v;while(rx.TryDequeue(out v)){}}

 // Input and output device numbers are independent. Require one exact
 // output name so writes cannot silently target an arbitrary second unit.
 static void OpenTx(){
 IntPtr buf=Marshal.AllocHGlobal(128);int found=-1;
 try{for(int j=0;j<midiOutGetNumDevs();j++)if(midiOutGetDevCapsW(j,buf,84)==0&&Marshal.PtrToStringUni(IntPtr.Add(buf,8))=="ORCA PAD 48"){
 if(found!=-1)throw new IOException(Lang.T("Две ORCA","Two ORCA devices"));found=j;}}
 finally{Marshal.FreeHGlobal(buf);}
 if(found<0)throw new IOException(Lang.T("Нет ORCA OUT","No ORCA OUT"));
 Check(midiOutOpen(out tx,found,IntPtr.Zero,IntPtr.Zero,0),"ORCA OUT");}

 // Wire format (hex bytes, positions counted from zero):
 //     read     F0 00 20 6B 7F 42 01 00 pp aa    F7   (11 bytes)
 //     write    F0 00 20 6B 7F 42 02 00 pp aa vv F7   (12 bytes)
 //     reply    F0 00 20 6B 7F 42 02 00 pp aa vv F7   (12 bytes)
 // Bytes 1..5 are the observed fixed prefix. Byte 6 selects read (01)
 // or data (02). Keep byte 7 at 00. pp = parameter, aa = field-specific
 // address, vv = value. A negative val is an internal read sentinel and
 // is omitted from the wire. Zero is a valid write. No checksum is added.
 //
 // Example: R2, config address 01, counter address 0B.
 //     read CC      F0 00 20 6B 7F 42 01 00 03 01 F7
 //     CC 74 reply  F0 00 20 6B 7F 42 02 00 03 01 4A F7
 //     read count   F0 00 20 6B 7F 42 01 00 00 0B F7
 //     count 36     F0 00 20 6B 7F 42 02 00 00 0B 24 F7
 //     center R2    F0 00 20 6B 7F 42 02 00 00 0B 40 F7
 //
 // The guard below restricts writes to field 00 on R1..R8, values 0..127.
 // This path sends no preset-save, firmware or pad-lighting commands.
 // The encoder field meanings must not be extrapolated to pad addresses.
 static void PacketO(int i,int param,int val){
 if(val>=0&&(param!=0||val>127||i<0||i>7))throw new InvalidOperationException();
 var bytes=new List<byte>{240,0,32,107,127,66,(byte)(val<0?1:2),0,(byte)param,(byte)Address(i,param)};
 if(val>=0)bytes.Add((byte)val);bytes.Add(247);
 var p=Header(bytes.Count);
 Marshal.Copy(bytes.ToArray(),0,Marshal.ReadIntPtr(p),bytes.Count);
 Check(midiOutPrepareHeader(tx,p,sz),"Prepare OUT");
 try{Check(midiOutLongMsg(tx,p,sz),"SysEx OUT");
 // MHDR_DONE (bit 0 of dwFlags) concerns host transmission only.
 // Poll up to 150 times, then attempt to unprepare. The 18 ms spacing
 // paces requests. Only a separate Query checks the device value.
 for(int n=0;n<150&&(Marshal.ReadInt32(p,IntPtr.Size*2+8)&1)==0;n++)Thread.Sleep(2);
 }finally{if(midiOutUnprepareHeader(tx,p,sz)==0)Free(p);}
 Thread.Sleep(18);}

 // Address table for the running values only. See the two rows above.
 static readonly int[] counters={48,11,2,13,1,12,9,14};
 static int Address(int i,int field){return field==0?counters[i]:addr[i];}

 // Drain all completed buffers and keep the last matching data frame.
 // dwBytesRecorded is at sizeof(pointer) + 4. We expect one complete
 // 12-byte reply per buffer. Split frames and concatenated replies are
 // ignored. Recycle buffers even when the prefix, field or ID differs.
 static int Take(int id,int field){
 int result=-1;IntPtr p;
 while(rx.TryDequeue(out p)){
 if(!buffers.ContainsKey(p))continue;
 if(Marshal.ReadInt32(p,IntPtr.Size+4)==12){
 var b=new byte[12];Marshal.Copy(buffers[p],b,0,12);
 if(b[0]==240&&b[1]==0&&b[2]==32&&b[3]==107&&b[4]==127&&b[5]==66&&b[6]==2&&b[7]==0&&b[8]==field&&b[9]==id&&b[11]==247)result=b[10];}
 Marshal.WriteInt32(p,IntPtr.Size+4,0);Check(midiInAddBuffer(handle,p,sz),"ORCA RX");
 }return result;}

 // Only one query is outstanding on the listener thread. Drain old
 // frames using impossible byte values before sending. signal wakes
 // the reader but does not identify a reply. Match both pp and aa.
 // The 190 ms window starts after PacketO returns. There is no sequence
 // number here, so a late reply with the same pair is indistinguishable.
 static int Query(int i,int field){
 Take(-1,-1);PacketO(i,field,-1);long end=mono.ElapsedMilliseconds+190;
 do{int v=Take(Address(i,field),field);if(v>=0)return v;signal.WaitOne(12);}while(mono.ElapsedMilliseconds<end);
 throw new IOException(Lang.T("Нет ответа ","No response ")+Id(i));}

 // Baseline runs on the input consumer. Hardware runs on the MIDI
 // listener. Coalesce requests per knob so the MA worker never blocks
 // on SysEx. A wakeup is a hint to inspect all eight request slots.
 static readonly AutoResetEvent centerWake=new AutoResetEvent(false);
 static bool[] waiting=new bool[8];
 static int[] request=new int[8];

 // Request another center near either rail (<=20 or >=108). Re-arm
 // only in 27..100 to avoid repeated writes while CCs are in flight.
 // For a jump >24 from a rail to within 16 of center, substitute 64
 // as the previous sample. Example: 110 -> 65 means +1, not -45.
 // Other large jumps return -1 so Event skips that relative step.
 // These thresholds are heuristics, not part of the wire protocol.
 static int Baseline(int i,int old,int v){
 if(v>26&&v<101)waiting[i]=false;
 if(!waiting[i]&&ready>=0&&(ready&(1<<i))!=0&&(v<=20||v>=108)){
 waiting[i]=true;Interlocked.Exchange(ref request[i],1);centerWake.Set();}
 if(old>=0&&Math.Abs(v-old)>24){
 if((old<=26||old>=101)&&Math.Abs(v-64)<=16)return 64;
 return -1;}
 return old;}

 // Read back after writing. The user can keep turning during the
 // round trip, so accept 64 +/- 20 here. Restoration is stricter.
 static void Center(int i){
 Interlocked.Exchange(ref request[i],0);
 PacketO(i,0,64);
 int actual=Query(i,0);
 if(Math.Abs(actual-64)>20)throw new IOException(Lang.T("Сбой центра ","Centering failed ")+Id(i));
 TraceMidi("CENTER "+Id(i)+" "+actual);}

 // Validate the observed preset fingerprint BEFORE touching a counter:
 // 03 = expected MIDI CC, 01 = 1, 06 = 0. The latter two comparisons
 // are compatibility checks, not a general mode decoder. Recheck knobs
 // leaving relative mode as well, since those require a restore.
 // This runs in TEST too. TEST suppresses MA show commands but the
 // hardware still needs headroom to report continued rotation.
 static void Configure(int mask){
 ready=-1;health=Lang.T("Сверка","Checking");
 if(mask!=0&&tx==IntPtr.Zero)OpenTx();
 for(int i=0;i<8;i++){
 int bit=1<<i;
 if(((mask|changed)&bit)==0)continue;
 if(Query(i,3)!=cc[i]||Query(i,1)!=1||Query(i,6)!=0)throw new IOException(Lang.T("Проверь пресет ","Check preset ")+Id(i));
 if((mask&bit)!=0){
 if(initial[i]<0)initial[i]=Query(i,0);
 // Mark before sending: a timeout can follow a successful write.
 changed|=bit;Center(i);}
 else ReturnValue(i);
 }
 configured=mask;ready=mask;health=mask==0?"":"Auto 64";}

 // On failure, suppress further centering for this mask instead of
 // writing repeatedly to a device in an unknown state. A mask change
 // or reopening the port after Restore triggers another configuration.
 static void Hardware(){
 int mask=Mask(mapO);
 try{
 if(configured!=mask)Configure(mask);
 else Take(-1,-1);
 if(ready<0)return;
 for(int i=0;i<8;i++)if((mask&(1<<i))!=0&&Volatile.Read(ref request[i])!=0)Center(i);
 }catch(Exception e){health=e.Message;TraceMidi("ORCA "+health);configured=mask;ready=-1;}}

 // Forget the saved value only after an exact matching readback.
 static void ReturnValue(int i){
 PacketO(i,0,initial[i]);if(Query(i,0)!=initial[i])throw new IOException(Lang.T("Возврат ","Restore ")+Id(i));
 changed&=~(1<<i);initial[i]=-1;}

 // Best effort while the input port can still receive replies. Skip
 // writes if the preset no longer matches. The logged outstanding value
 // is a bit mask, not a count. State is discarded after closing TX.
 // Unplugging USB or terminating the process can prevent restoration.
 static void Restore(){
 ready=-1;
 for(int i=0;i<8;i++)if((changed&(1<<i))!=0&&tx!=IntPtr.Zero){
 try{if(Query(i,3)==cc[i]&&Query(i,1)==1&&Query(i,6)==0)ReturnValue(i);}catch(Exception e){TraceMidi("Restore "+Id(i)+" "+e.Message);}}
 TraceMidi("ORCA restore outstanding "+changed);
 if(tx!=IntPtr.Zero){midiOutClose(tx);tx=IntPtr.Zero;}
 configured=-1;changed=0;initial=Enumerable.Repeat(-1,8).ToArray();}
 }
}

