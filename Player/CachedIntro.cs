using System;
using System.IO;
using System.Runtime.InteropServices;
namespace Silvernight {
sealed class CachedIntro:IDisposable {
 [DllImport("SilkCache.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern IntPtr Open176(string file,string patch,int key);
 [DllImport("SilkCache.dll")]static extern IntPtr Read176(IntPtr stream,int frame);
 [DllImport("SilkCache.dll")]static extern void Close176(IntPtr stream);
 IntPtr stream,ready;
 int at=-1;
 readonly bool day;
 VectorIntro live;
 internal static int decoded;
 internal static string route="none";
 public CachedIntro(bool light){
  day=light;
  string folder=AppDomain.CurrentDomain.BaseDirectory;
  string language=AntigravityBootAnimation.WarmKittyView.Language;
  int key=Array.IndexOf(new[]{"en","zh","ja","ko"},language);
  string prefix=Path.Combine(folder,day?"paper-":"media-");
  string file=prefix+"en.slc",patch=prefix+language+".slc";
  if(key>=0&&File.Exists(file)&&File.Exists(patch)){
   try{stream=Open176(file,patch,key+(day?4:0));}
   catch(DllNotFoundException){}catch(BadImageFormatException){}catch(EntryPointNotFoundException){}
  }
  if(stream==IntPtr.Zero)Fallback("original");else route="cache";
 }
 void Fallback(string name){
  route=name;
  if(stream!=IntPtr.Zero){Close176(stream);stream=IntPtr.Zero;}
  live=new VectorIntro(day);
 }
 internal void Prepare(int slot){
  if(stream==IntPtr.Zero||slot==at||slot>=972)return;
  ready=Read176(stream,slot);
  if(ready==IntPtr.Zero){Fallback("recovered");return;}
  at=slot;
 }
 public IntPtr Draw(int w,int h,int id){
  if(w!=1456||h!=816)throw new ArgumentOutOfRangeException("viewport");
  Prepare(id);
  if(live!=null)return live.Draw(w,h,id);
  decoded++;return ready;
 }
 public void Dispose(){
  if(stream!=IntPtr.Zero){Close176(stream);stream=IntPtr.Zero;}
  if(live!=null)live.Dispose();
 }
}
}
