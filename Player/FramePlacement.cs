using System;
using System.IO;
using System.Drawing;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Runtime.InteropServices;
using System.Windows.Forms;
namespace Silvernight {
[DataContract]
internal sealed class SavedBounds {
 [DataMember(Name="x")]public double? X{get;set;}
 [DataMember(Name="y")]public double? Y{get;set;}
 [DataMember(Name="width")]public double? W{get;set;}
 [DataMember(Name="height")]public double? H{get;set;}
 [DataMember(Name="isMaximized")]public bool Max{get;set;}
 [DataMember(Name="isFullScreen")]public bool Full{get;set;}
}
internal struct DisplayArea {
 internal Rectangle Pixels,Work,DipWork;
 internal double Scale;
 internal bool Primary;
 internal DisplayArea(Rectangle bounds,Rectangle work,double scale,Point dipOrigin,bool primary){
  Pixels=bounds;Work=work;Scale=scale;Primary=primary;
  DipWork=new Rectangle(dipOrigin.X+FramePlacement.Round((work.X-bounds.X)/scale),dipOrigin.Y+FramePlacement.Round((work.Y-bounds.Y)/scale),
   FramePlacement.Round(work.Width/scale),FramePlacement.Round(work.Height/scale));
 }
 internal Rectangle ToPhysical(Rectangle dip){
  return new Rectangle(Work.X+FramePlacement.Round((dip.X-DipWork.X)*Scale),Work.Y+FramePlacement.Round((dip.Y-DipWork.Y)*Scale),
   FramePlacement.Round(dip.Width*Scale),FramePlacement.Round(dip.Height*Scale));
 }
}
// Match Antigravity's windowState.js in logical coordinates. WinForms is per-monitor V2.
internal static class FramePlacement {
 [DllImport("user32.dll")]static extern IntPtr MonitorFromPoint(Point pt,uint flags);
 [DllImport("Shcore.dll")]static extern int GetDpiForMonitor(IntPtr monitor,int type,out uint x,out uint y);
 internal static int Round(double n){return (int)Math.Floor(n+.5);}
 static bool Number(double? n){return n.HasValue&&Math.Abs(n.Value)<1000000;}
 static int Dimension(double? n,int min,int fallback){return Number(n)&&n.Value>=min?Round(n.Value):fallback;}
 static int Clamp(int n,int lo,int hi){return Math.Max(lo,Math.Min(n,hi));}
 static int Limit(int n,int min,int available){return available>=min?Math.Min(n,available):n;}
 internal static Rectangle Resolve(SavedBounds state,DisplayArea[] displays){
  int width=Dimension(state.W,500,1400),height=Dimension(state.H,400,900);
  bool placed=Number(state.X)&&Number(state.Y);
  var r=new Rectangle(placed?Round(state.X.Value):0,placed?Round(state.Y.Value):0,width,height);
  int pick=0;long best=0;
  for(int i=0;i<displays.Length;i++){
   if(displays[i].Primary&&best==0)pick=i;
   if(!placed)continue;
   var overlap=Rectangle.Intersect(r,displays[i].DipWork);
   long area=(long)overlap.Width*overlap.Height;
   if(overlap.Width>=64&&overlap.Height>=64&&area>best){best=area;pick=i;}
  }
  DisplayArea d=displays[pick];
  if(state.Full)return d.Pixels;
  if(state.Max)return d.Work;
  Rectangle a=d.DipWork;
  int w=Limit(width,500,a.Width),h=Limit(height,400,a.Height);
  if(best==0)return d.ToPhysical(new Rectangle(a.X+Round((a.Width-w)*.5),a.Y+Round((a.Height-h)*.5),w,h));
  return d.ToPhysical(new Rectangle(Clamp(r.X,a.Left+64-w,a.Right-64),Clamp(r.Y,a.Top,a.Bottom-64),w,h));
 }
 static double ScaleOf(Rectangle b){
  try {
   uint x,y;
   if(GetDpiForMonitor(MonitorFromPoint(new Point(b.Left+b.Width/2,b.Top+b.Height/2),2),0,out x,out y)==0&&x>=72&&x<=768)return x/96.0;
  }catch(DllNotFoundException){}catch(EntryPointNotFoundException){}
  return 1;
 }
 internal static DisplayArea[] Displays(){
  var screens=Screen.AllScreens;
  var a=new DisplayArea[screens.Length];
  double main=ScaleOf(Screen.PrimaryScreen.Bounds);
  for(int i=0;i<a.Length;i++){
   var s=screens[i];var b=s.Bounds;var scale=ScaleOf(b);
   // Negative origins extend out from the near edge of the secondary display.
   var origin=new Point(b.Left<0?Round(b.Right/main)-Round(b.Width/scale):Round(b.Left/main),
    b.Top<0?Round(b.Bottom/main)-Round(b.Height/scale):Round(b.Top/main));
   a[i]=new DisplayArea(b,s.WorkingArea,scale,origin,s.Primary);
  }
  return a;
 }
 internal static Rectangle Initial(out bool square){
  SavedBounds state=new SavedBounds();square=state.Max||state.Full;
  return Resolve(state,Displays());
 }
}
}
