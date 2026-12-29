using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Runtime.InteropServices;
using AntigravityBootAnimation;
namespace Silvernight {
sealed class VectorIntro : IDisposable {
    [DllImport("Shimmer.dll",CharSet=CharSet.Unicode,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]
    static extern IntPtr VectorOpen(string media,int bake);
    [DllImport("Shimmer.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern void VectorClose(IntPtr v);
    [DllImport("Shimmer.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern IntPtr VectorInfo();
    [DllImport("Shimmer.dll",CallingConvention=CallingConvention.Cdecl)]
    static extern int VectorFrame(IntPtr v,int w,int h,int id,IntPtr dst,int bytes,IntPtr glyph,int x,int y,int a,int b,[In] float[] line);
    public static string Info {get{return Marshal.PtrToStringAnsi(VectorInfo());}}
    IntPtr v,frame,type;
    int width,height,bytes,x,y,a,b,slot=-1;
    RenderTargetBitmap target;
    readonly DrawingVisual paths=new DrawingVisual();
    public VectorIntro(bool day){
        v=VectorOpen(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,day?"paper":"media"),0);
        if(v==IntPtr.Zero)throw new InvalidOperationException(Info);
    }
    int subtitle=-1;
    void Lettering(int cue=0){
        subtitle=cue;
        target.Clear();
        double k=width/1456.0;
        using(var d=paths.RenderOpen()){
            d.PushTransform(new TranslateTransform(-x,(height-816*k)*.5-y));
            d.PushTransform(new ScaleTransform(k,k));
            WarmKittyView.TransferPaths(d,cue);
            d.Pop();d.Pop();
        }
        target.Render(paths);
        target.CopyPixels(new Int32Rect(0,0,a,b),type,4*a*b,a*4);
    }
    RenderTargetBitmap crest;
    readonly DrawingVisual stitch=new DrawingVisual();
    int left,top,cw,ch;
    bool animated;
    void StampCrest(int id){
        double k=width/1456.0;
        crest.Clear();
        using(var d=stitch.RenderOpen()){
            d.PushTransform(new TranslateTransform(-left,(height-816*k)*.5-top));
            d.PushTransform(new ScaleTransform(k,k));
            WarmKittyView.BloomCrest(d,id/60.0);
            d.Pop();d.Pop();
        }
        crest.Render(stitch);
        int at=(top-y)*a+left-x;
        crest.CopyPixels(new Int32Rect(0,0,cw,ch),IntPtr.Add(type,4*at),4*(a*b-at),4*a);
    }
    void Resize(int w,int h){
        if(w<1||h<1||w>12288||h>8192||(long)w*h>36000000)throw new ArgumentOutOfRangeException("viewport");
        slot=-1;
        ReleaseBuffers();
        bytes=checked(4*w*h);frame=Marshal.AllocHGlobal(bytes);
        width=w;height=h;
        double k=w/1456.0;
        x=(int)Math.Floor(62*k);y=(int)Math.Floor(127*k);
        a=(int)Math.Ceiling(810*k)-x;b=(int)Math.Ceiling(498*k)-y;
        type=Marshal.AllocHGlobal(4*a*b);
        target=new RenderTargetBitmap(a,b,96,96,PixelFormats.Pbgra32);
        left=(int)Math.Floor(330*k);top=(int)Math.Floor(153*k);
        cw=(int)Math.Ceiling(538*k)-left;ch=(int)Math.Ceiling(265*k)-top;
        crest=new RenderTargetBitmap(cw,ch,96,96,PixelFormats.Pbgra32);
        StampCrest(338); // Warm up vector tessellation before the opening clock.
        animated=false;
        Lettering();
    }
    public IntPtr Draw(int w,int h,int id){
        if(v==IntPtr.Zero)throw new ObjectDisposedException("VectorIntro");
        if(width!=w||height!=h)Resize(w,h);
        if(slot==id)return frame;
        bool moving=id>=295 && id<384;
        // Change the cached WPF coverage mask once per utterance, at zero opacity.
        int cue=WarmKittyView.AtFrame(id);
        bool changed=cue!=subtitle;
        bool lettering=slot<0 || moving || animated || changed;
        if(moving)StampCrest(id);
        else if(animated||changed)Lettering(cue);
        animated=moving;
        int status=VectorFrame(v,w,h,id,frame,bytes,lettering?type:IntPtr.Zero,x,y,a,b,WarmKittyView.Clock(cue));
        if(status!=0)throw new InvalidOperationException("frame "+id+" / "+Info);
        slot=id;return frame;
    }
    void ReleaseBuffers(){
        if(frame!=IntPtr.Zero){Marshal.FreeHGlobal(frame);frame=IntPtr.Zero;}
        if(type!=IntPtr.Zero){Marshal.FreeHGlobal(type);type=IntPtr.Zero;}
        target=null;crest=null;
    }
    public void Dispose(){
        ReleaseBuffers();
        if(v!=IntPtr.Zero){VectorClose(v);v=IntPtr.Zero;}
    }
}
}