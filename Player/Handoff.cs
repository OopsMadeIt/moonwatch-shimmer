using System;
using System.Drawing;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Silvernight {
// Read a visible, ownerless main window of the process we just launched. Only
// the splash is repositioned. Never write the host's state or window style.
internal sealed class Handoff : IDisposable {
 [StructLayout(LayoutKind.Sequential)]struct Rect {
  public int l,t,r,b;
  public Rectangle AsRectangle(){return Rectangle.FromLTRB(l,t,r,b);}
 }
 delegate bool Visitor(IntPtr h,IntPtr unused);
 [DllImport("user32.dll")]static extern bool EnumWindows(Visitor fn,IntPtr arg);
 [DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsIconic(IntPtr h);
 [DllImport("user32.dll")]static extern bool IsZoomed(IntPtr h);
 [DllImport("user32.dll")]static extern IntPtr GetWindow(IntPtr h,int cmd);
 [DllImport("user32.dll",EntryPoint="GetWindowLongW")]static extern int Style(IntPtr h,int index);
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr h,out uint pid);
 [DllImport("user32.dll")]static extern bool GetWindowRect(IntPtr h,out Rect r);
 [DllImport("dwmapi.dll")]static extern int DwmGetWindowAttribute(IntPtr h,int key,out Rect r,int size);
 [DllImport("dwmapi.dll",EntryPoint="DwmGetWindowAttribute")]static extern int DwmInt(IntPtr h,int key,out int v,int size);
 [DllImport("dwmapi.dll")]internal static extern int DwmFlush();
 readonly Process host;
 readonly int pid;
 IntPtr target;
 Rectangle observed,origin;
 bool square,animating,seen,latched;
 double due,changed,moveAt,moveSpan;
 internal bool Seen{get{return seen;}}
 internal Rectangle Observed{get{return observed;}}
 internal Handoff(Process process){host=process;pid=process.Id;}
 public void Dispose(){host.Dispose();}
 static bool GetFrame(IntPtr h,int id,out Rectangle box,out bool square){
  box=Rectangle.Empty;square=false;
  uint p;GetWindowThreadProcessId(h,out p);
  if(p!=(uint)id||!IsWindowVisible(h)||IsIconic(h)||GetWindow(h,4)!=IntPtr.Zero||(Style(h,-20)&0x80)!=0)return false;
  Rect raw;if(!GetWindowRect(h,out raw))return false;
  if(raw.r-raw.l<380||raw.b-raw.t<290)return false;
  int hidden;
  if(DwmInt(h,14,out hidden,4)==0&&hidden!=0)return false;
  Rectangle full=raw.AsRectangle();
  Rect visual;
  box=DwmGetWindowAttribute(h,9,out visual,16)==0&&visual.r>visual.l&&visual.b>visual.t?visual.AsRectangle():full;
  if(IsZoomed(h)){
   box=Screen.FromHandle(h).WorkingArea;square=true;
  }else if(box==Screen.FromHandle(h).Bounds)square=true;
  return box.Width>=380&&box.Height>=290;
 }
 bool Read(out Rectangle next,out bool squared){
  next=Rectangle.Empty;squared=false;
  if(host.HasExited)return false;
  if(target!=IntPtr.Zero&&GetFrame(target,pid,out next,out squared))return true;
  target=IntPtr.Zero;
  long largest=0;
  EnumWindows(delegate(IntPtr h,IntPtr arg){
   Rectangle box;bool flat;
   if(GetFrame(h,pid,out box,out flat)){
    long size=(long)box.Width*box.Height;
    if(size>largest){target=h;largest=size;}
   }
   return true;
  },IntPtr.Zero);
  return target!=IntPtr.Zero&&GetFrame(target,pid,out next,out squared);
 }
 internal bool Exited { get{try{return host.HasExited;}catch(InvalidOperationException){return true;}} }
 internal bool IsForegroundTarget(IntPtr h){
  if(h==IntPtr.Zero||Exited)return false;
  uint owner;GetWindowThreadProcessId(h,out owner);
  if(owner!=pid)return false;
  Rectangle screen;bool flat;
  return GetFrame(h,pid,out screen,out flat);
 }
 internal IntPtr VisibleTarget(){
  Rectangle rect;bool shape;
  return Read(out rect,out shape)?target:IntPtr.Zero;
 }
 internal bool Belongs(uint owner){return owner==pid;}
 internal void BeforeShow(FrameWindow window){
  Rectangle actual;bool flat;
  if(Read(out actual,out flat)){window.Follow(actual);window.SquareCorners(flat);}
 }
 internal static double Ease(double t){t=Math.Max(0,Math.Min(t,1));return t*t*t*(10+t*(6*t-15));}
 static int Blend(int a,int b,double q){return FramePlacement.Round(a+(b-a)*q);}
 internal static Rectangle Between(Rectangle a,Rectangle b,double q){
  return Rectangle.FromLTRB(Blend(a.Left,b.Left,q),Blend(a.Top,b.Top,q),Blend(a.Right,b.Right,q),Blend(a.Bottom,b.Bottom,q));
 }
 internal bool Match(FrameWindow window,double now,bool urgent){
  if(now>=due){
   due=now+(urgent?.016:seen?.075:.045);
   Rectangle next;bool flat;
   if(!Read(out next,out flat)){
    seen=false;latched=false;animating=false;
    return false;
   }
   if(!seen||next!=observed||flat!=square){
    observed=next;square=flat;changed=now;
    latched=false;animating=false;seen=true;
   }
  }
  // Electron briefly creates the restored rectangle before maximize. Ignore
  // that intermediate frame and never snap to an unconfirmed first sample.
  if(!seen||now-changed<(urgent?.050:.105))return false;
  if(!latched){
   latched=true;origin=window.Bounds;moveAt=now;
   animating=origin!=observed;
   var span=Math.Max(Math.Max(Math.Abs(origin.Left-observed.Left),Math.Abs(origin.Top-observed.Top)),
                     Math.Max(Math.Abs(origin.Right-observed.Right),Math.Abs(origin.Bottom-observed.Bottom)));
   moveSpan=Math.Min(.40,.14+span*.00040);
   window.SquareCorners(square);
  }
  if(animating){
   double t=(now-moveAt)/moveSpan;
   window.Follow(Between(origin,observed,Ease(t)));
   if(t<1)return false;
   animating=false;
  }
  if(window.Bounds!=observed){latched=false;return false;}
  return true;
 }
}
}
