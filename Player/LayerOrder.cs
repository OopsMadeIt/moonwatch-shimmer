using System;
using System.IO;
using System.Runtime.InteropServices;
using System.Threading;
using System.Diagnostics;
using System.Windows.Threading;
namespace Silvernight {
public sealed partial class Once {
 const string AwayName=@"Local\Moonwatch_Shimmer179_Background";
 EventWaitHandle awaySignal;
 bool behind;
 int leaves,returns;
 long awayStart,totalAway;
 IntPtr lastOther,lastTarget;
 double nextOrder;
 const uint KeepBoundsAndFocus=0x0001|0x0002|0x0010|0x0200;
 [DllImport("user32.dll")]static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,uint command);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int ExtendedStyle(IntPtr h,int index);
 [DllImport("user32.dll")]static extern bool SetForegroundWindow(IntPtr h);
 [DllImport("user32.dll")]static extern bool ShowWindowAsync(IntPtr h,int code);
 [DllImport("user32.dll")]static extern bool IsWindowEnabled(IntPtr h);
 static int WakeExisting(){
  // Only an explicit user launch can restore an existing window. Never open a second login flow.
  try{
   using(var e=EventWaitHandle.OpenExisting(AwayName)){
    if(!e.WaitOne(0)||!Running()||existingId<=0)return 3;
    using(var p=Process.GetProcessById(existingId)){
     if(!SameApp(p))return 3;
     IntPtr h=p.MainWindowHandle;
     if(h!=IntPtr.Zero){
      if(!IsWindowEnabled(h))return 3;
      if(IsIconic(h))ShowWindowAsync(h,9);
      if(SetForegroundWindow(h))return 0;
     }
     // A normal repeat launch can be routed by the host itself if Windows declines foreground transfer.
     using(var tmp=Process.Start(new ProcessStartInfo(Host){UseShellExecute=false,WorkingDirectory=System.IO.Path.GetDirectoryName(Host)})){}
     return 0;
    }
   }
  }catch(WaitHandleCannotBeOpenedException){return 3;}
   catch(UnauthorizedAccessException){return 3;}catch(ArgumentException){return 3;}
   catch(InvalidOperationException){return 3;}catch(System.ComponentModel.Win32Exception){return 3;}catch(IOException){return 3;}
 }
 void Signal(bool value){
  try{
   if(value){
    if(awaySignal==null)awaySignal=new EventWaitHandle(false,EventResetMode.ManualReset,AwayName);
    awaySignal.Set();
   }else if(awaySignal!=null){awaySignal.Reset();awaySignal.Dispose();awaySignal=null;}
  }catch(UnauthorizedAccessException){}catch(IOException){}catch(WaitHandleCannotBeOpenedException){}
 }
 void Note(string phase){
  if(!diagnostic)return;
  events.Add(String.Join(",",phase,Stopwatch.GetTimestamp(),clock.ElapsedTicks,previous,rendered,submitted));
 }
 long AwayTicks(){return totalAway+(behind?Math.Max(0,clock.ElapsedTicks-awayStart):0);}
 void PlaceBehind(IntPtr fg, double now){
  // Move only our own window. Never activate, restyle or move the host or the other app.
  if(fg==IntPtr.Zero||fg==window.Handle)return;
  if(now<nextOrder&&fg==lastOther)return;
  nextOrder=now+.12;
  IntPtr host=handoff==null?IntPtr.Zero:handoff.VisibleTarget();
  if(host==fg)return;
  IntPtr anchor=host==IntPtr.Zero?fg:GetWindow(host,3); // GW_HWNDPREV
  if(anchor==window.Handle){lastTarget=host;lastOther=fg;return;}
  if(anchor==IntPtr.Zero)anchor=fg;
  if(host==IntPtr.Zero&&lastTarget==host&&lastOther==fg)return;
  // Following an always-on-top window directly can promote our own window.
  if(anchor!=window.Handle&&(ExtendedStyle(anchor,-20)&8)==0)
   SetWindowPos(window.Handle,anchor,0,0,0,0,KeepBoundsAndFocus);
  lastOther=fg;lastTarget=host;
 }
 double verifyAt;
 void AboveHost(double now){
  if(now<verifyAt)return;
  verifyAt=now+.05;
  if((ExtendedStyle(window.Handle,-20)&8)!=0)return;
  IntPtr fg=GetForegroundWindow();
  if(fg==IntPtr.Zero||handoff==null||!handoff.IsForegroundTarget(fg)||!IsWindowEnabled(fg))return;
  // The foreground handoff can temporarily reject a Z-order change. Verify against the HWND.
  if(GetForegroundWindow()!=fg)return;
  bool ok=SetWindowPos(window.Handle,new IntPtr(-1),0,0,0,0,KeepBoundsAndFocus);
  if(diagnostic)Note(ok?"raise":"denied");
 }
 void OrderPlayback(double now){
  if(!behind){
   if(!SwitchedAway()){AboveHost(now);return;}
   behind=true;window.InBackground=true;awayStart=clock.ElapsedTicks;
   leaves++;Note("background");Signal(true);
   SetWindowPos(window.Handle,new IntPtr(-2),0,0,0,0,KeepBoundsAndFocus);lastOther=IntPtr.Zero;nextOrder=0;
  }
  IntPtr h=GetForegroundWindow();
  if(h==IntPtr.Zero)return;
  if(h==window.Handle||(handoff!=null&&handoff.IsForegroundTarget(h)&&IsWindowEnabled(h))){
   if(GetForegroundWindow()!=h)return;
   totalAway+=clock.ElapsedTicks-awayStart;
   behind=false;window.InBackground=false;Signal(false);focus.HostVisible();
   returns++;Note("foreground");verifyAt=0;AboveHost(now);
  }else PlaceBehind(h,now);
 }
}
}
