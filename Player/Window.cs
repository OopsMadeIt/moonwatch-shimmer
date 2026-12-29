using System;
using System.Windows.Forms;
using System.Drawing;
using System.Runtime.InteropServices;
namespace Silvernight{
sealed class FrameWindow:Form {
 [DllImport("SilkStage.dll")]static extern IntPtr StageNew(IntPtr hwnd);
 [DllImport("SilkStage.dll")]static extern int StagePaint(IntPtr stage,byte[] frame,int day,double t,int refresh);
 [DllImport("SilkStage.dll")]static extern void StageFree(IntPtr stage);
 [DllImport("dwmapi.dll")]static extern int DwmSetWindowAttribute(IntPtr h,int key,ref int value,int size);
 [DllImport("user32.dll")]static extern bool SetLayeredWindowAttributes(IntPtr h,uint color,byte alpha,uint flags);
 readonly bool follow;
 bool square;
 byte alpha=255;
 internal byte Alpha{get{return alpha;}}
 protected override CreateParams CreateParams {
  get{var cp=base.CreateParams;if(follow)cp.ExStyle|=0x80000;return cp;}
 }
 internal void Fade(byte value){
  if(!follow||value==alpha)return;
  if(SetLayeredWindowAttributes(Handle,0,value,2))alpha=value;
  else {Opacity=value/255.0;alpha=value;}
 }
 internal void SquareCorners(bool flat){
  square=flat;
  if(!IsHandleCreated)return;
  int corners=flat?1:2;
  DwmSetWindowAttribute(Handle,33,ref corners,4);
 }
 internal void Follow(Rectangle r){
  if(Bounds==r)return;
  Bounds=r;
  if(current!=null)Update();
 }
 IntPtr stage;
 byte[] current;
 bool light;
 double time;
 public FrameWindow(bool day,bool launch){
  light=day;follow=launch;AutoScaleMode=AutoScaleMode.None;
  Text="月泊星河  ·  微闪 17.9  ·  开屏";
  SetStyle(ControlStyles.AllPaintingInWmPaint|ControlStyles.Opaque|ControlStyles.UserPaint|ControlStyles.ResizeRedraw,true);
  BackColor=day?Color.FromArgb(247,249,253):Color.Black;
  FormBorderStyle=FormBorderStyle.None;
  StartPosition=FormStartPosition.Manual;
  Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
  if(launch){
   Bounds=FramePlacement.Initial(out square);
  }else{
   var area=Screen.FromPoint(Cursor.Position).WorkingArea;
   double k=Math.Min(1.50,Math.Min(area.Width*.86/1456,area.Height*.86/816));
   int w=(int)Math.Round(1456*k),h=(int)Math.Round(816*k);
   Bounds=new Rectangle(area.Left+(area.Width-w)/2,area.Top+(area.Height-h)/2,w,h);
  }
  MinimumSize=new Size(275,175);ShowInTaskbar=!launch;KeyPreview=true;
 }
 protected override void OnHandleCreated(EventArgs e){
  base.OnHandleCreated(e);
  if(follow){
   int off=1;
   DwmSetWindowAttribute(Handle,3,ref off,4);
   SquareCorners(square);
   if(!SetLayeredWindowAttributes(Handle,0,alpha,2))throw new System.ComponentModel.Win32Exception();
  }
  stage=StageNew(Handle);
  if(stage==IntPtr.Zero)throw new InvalidOperationException("Cannot create stage");
 }
 protected override void OnHandleDestroyed(EventArgs e){
  if(stage!=IntPtr.Zero){StageFree(stage);stage=IntPtr.Zero;}
  base.OnHandleDestroyed(e);
 }
 public void Display(byte[] buffer,double t){
  current=buffer;time=t;Draw(1);
 }
 void Draw(int refresh){
  if(stage==IntPtr.Zero||current==null)return;
  int code=StagePaint(stage,current,light?1:0,time,refresh);
  if(code<0)Marshal.ThrowExceptionForHR(code);
 }
 protected override void OnPaint(PaintEventArgs e){Draw(0);}
 internal bool InBackground;
 protected override void WndProc(ref Message m){
  // The user's first click on a background splash brings it forward without skipping it.
  if(m.Msg==0x21&&follow&&InBackground){m.Result=new IntPtr(2);return;}
  if(m.Msg==0x84){
   if(follow){m.Result=new IntPtr(1);return;}
   var pt=PointToClient(new Point(unchecked((short)(m.LParam.ToInt64()&65535)),unchecked((short)((m.LParam.ToInt64()>>16)&65535))));
   int ew=pt.X<8?1:pt.X>=ClientSize.Width-8?2:0;
   int ns=pt.Y<8?-1:pt.Y>=ClientSize.Height-8?1:0;
   m.Result=(IntPtr)(ns<0?12+ew:ns>0?15+ew:ew>0?9+ew:pt.Y<37&&pt.X<ClientSize.Width-128?2:1);return;
  }
  base.WndProc(ref m);
 }
}
}
