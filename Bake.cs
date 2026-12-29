using System;
using System.Runtime.InteropServices;
using System.IO;
class PrepareCache {
 [DllImport("kernel32.dll")]static extern bool SetDefaultDllDirectories(uint flags);
 [DllImport("Shimmer.dll",CharSet=CharSet.Unicode,CallingConvention=CallingConvention.Cdecl,ExactSpelling=true)]static extern IntPtr VectorOpen(string dir,int make);
 [DllImport("Shimmer.dll",CallingConvention=CallingConvention.Cdecl)]static extern void VectorClose(IntPtr context);

 [DllImport("Encoder.dll")]static extern int CacheDiff(IntPtr pack,IntPtr root,IntPtr raw,int frame);
 [DllImport("Encoder.dll",CharSet=CharSet.Unicode,ExactSpelling=true)]static extern IntPtr CacheOpen(string file,int wr);
 [DllImport("Encoder.dll")] static extern int CachePut(IntPtr ctx, IntPtr p);
 [DllImport("Encoder.dll")] static extern void CacheClose(IntPtr ctx);
 [STAThread] static int Main(string[] args){
  if(!SetDefaultDllDirectories(0xA00))return 7;
  if(args.Length==1&&args[0]=="--geometry"){
   foreach(var key in new[]{"media","paper"}){
    var ptr=VectorOpen(Path.Combine(AppDomain.CurrentDomain.BaseDirectory,key),1);
    if(ptr==IntPtr.Zero)return 6;
    VectorClose(ptr);
   }
   return 0;
  }
  if(args.Length!=2||Array.IndexOf(new[]{"media","paper"},args[0])<0||Array.IndexOf(new[]{"en","zh","ja","ko"},args[1])<0)return 2;
  string file=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,args[0]+"-"+args[1]);
  try{
   string dir=Path.Combine(AppDomain.CurrentDomain.BaseDirectory,".");
   if(File.Exists(file+".slc"))return 4;
   bool english=args[1]=="en";
   var master=english?IntPtr.Zero:CacheOpen(Path.Combine(dir,args[0]+"-en.slc"),0);
   if(!english&&master==IntPtr.Zero)throw new Exception("missing original");
   var c=CacheOpen(file+".slc",1);
   if(c==IntPtr.Zero)throw new Exception("open");
   try{
    AntigravityBootAnimation.WarmKittyView.Language=args[1];
    using(var renderer=new Silvernight.VectorIntro(args[0]=="paper")){
     for(int i=0;i<972;i++){
      var ptr=renderer.Draw(1456,816,i);
      if((english?CachePut(c,ptr):CacheDiff(c,master,ptr,i))!=1)throw new Exception("pack "+i);
      if(i%12==0||i==971)Console.WriteLine(i+1);
     }
    }
   }finally{CacheClose(c);if(!english)CacheClose(master);}
   return 0;
  }catch(Exception){return 1;}
 }
}
