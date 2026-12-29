using System;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Collections.Generic;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Controls;
using Microsoft.Win32;
[assembly:AssemblyProduct("Moonwatch Shimmer • Offline Setup")]
[assembly:AssemblyVersion("17.9.0.0")]
[assembly:AssemblyFileVersion("17.9.0.0")]
internal sealed class OfflineSetup {
 const string SourceName="Moonwatch-17.9-Source.zip";
 static readonly string Home=AppDomain.CurrentDomain.BaseDirectory;
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern bool CreateDirectory(string name,IntPtr sa);
 [DllImport("kernel32.dll")]static extern bool SetDefaultDllDirectories(uint flags);
 sealed class Item {
   public string kind,hash,name;public long size;
 }
 readonly Dictionary<string,Item> items=new Dictionary<string,Item>(StringComparer.OrdinalIgnoreCase);
 string folder;bool created;
 volatile bool stop,installing;
 readonly bool dry;
 readonly Action<int,string> notify;
 public OfflineSetup(bool dryRun,Action<int,string> progress){dry=dryRun;notify=progress;}
 public void Cancel(){if(!installing)stop=true;}
 public bool Installing{get{return installing;}}
 void Step(int value,string detail){
   if(stop)throw new OperationCanceledException();
   notify(value,detail);
 }
 static Stream Resource(string n){return typeof(OfflineSetup).Assembly.GetManifestResourceStream(n);}
 string Local(string name){return Path.Combine(folder,name);}
 static bool Reparse(string name){return (File.GetAttributes(name)&FileAttributes.ReparsePoint)!=0;}
 void CheckParent(string name){
   var child=Path.GetDirectoryName(name);
   if(Reparse(folder)||(child!=folder&&Reparse(child)))throw new InvalidDataException();
 }
 void Check(string name){
   var item=items[name];var path=Local(name);CheckParent(path);
   if(!File.Exists(path)||Reparse(path)||new FileInfo(path).Length!=item.size)throw new InvalidDataException(name);
   using(var s=File.OpenRead(path))using(var h=SHA256.Create()){
     var actual=BitConverter.ToString(h.ComputeHash(s)).Replace("-","").ToLowerInvariant();
     if(actual!=item.hash)throw new InvalidDataException(name);
   }
 }
 void Init(){
   using(var rd=new StreamReader(Resource("layout"))){
     while(!rd.EndOfStream){
       var a=rd.ReadLine().Split(' ');
       if(a.Length!=4)throw new InvalidDataException();
       string path=a[3];
       if(path.Contains("..")||path.Contains(":")||path.Contains("\\")||Path.IsPathRooted(path))throw new InvalidDataException();
       var parts=path.Split('/');
       if(parts.Length>2||(parts.Length==2&&parts[0]!="media"&&parts[0]!="paper"&&parts[0]!="Audio"))throw new InvalidDataException();
       items.Add(path,new Item{kind=a[0],size=long.Parse(a[1]),hash=a[2],name=path});
     }
   }
   if(items.Count!=38)throw new InvalidDataException();
   string parent=dry?Home:Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
   if(dry&&(File.Exists(Path.Combine(Home,"Verified"))||Directory.Exists(Path.Combine(Home,"Verified"))))throw new IOException();
   if(!dry){
      using(var key=Registry.CurrentUser.OpenSubKey(@"Software\MoonwatchShimmer179\Files")){
        if(key!=null)throw new InvalidOperationException("installed");
      }
      if(Directory.Exists(Path.Combine(parent,"Programs","Moonwatch-Shimmer-17.9")))throw new InvalidOperationException("installed");
   }
   if(new DriveInfo(Path.GetPathRoot(parent)).AvailableFreeSpace<(dry?1100L:2048L)*1048576L)throw new InvalidOperationException("space");
   folder=Path.Combine(parent,"Moonwatch-"+Guid.NewGuid().ToString("N"));
   if(!CreateDirectory(folder,IntPtr.Zero))throw new IOException();
   created=true;
   foreach(string n in new[]{"media","paper","Audio"})Directory.CreateDirectory(Local(n));
 }
 void Unpack(ZipArchive zip,string kind){
   foreach(Item i in items.Values){
      if(i.kind!=kind)continue;
      var entry=zip.GetEntry(kind=="B"||i.name=="Readme.txt"?i.name:"Assets/"+i.name);
      if(entry==null||entry.Length!=i.size)throw new InvalidDataException();
      string dst=Local(i.name);CheckParent(dst);
      using(var s=entry.Open())using(var f=new FileStream(dst,FileMode.CreateNew,FileAccess.Write,FileShare.None)){s.CopyTo(f);}
      Check(i.name);
   }
 }
 void Generate(string args,int part,string desc){
   var psi=new ProcessStartInfo(Local("Render.exe"),args){WorkingDirectory=folder,UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true};
   using(var process=Process.Start(psi)){
     try{
       var reader=Task.Run(delegate{
          string s;int n;
          while((s=process.StandardOutput.ReadLine())!=null){
             if(part>=0&&int.TryParse(s,out n)&&n>=1&&n<=972)
                notify(100+(part*972+n)*820/(972*8),desc+"   ·   "+n+" / 972 帧");
          }
       });
       var watch=Stopwatch.StartNew();
       while(!process.WaitForExit(100)){
          if(stop)throw new OperationCanceledException();
          if(watch.Elapsed.TotalMinutes>15)throw new TimeoutException();
          if(part<0)notify(Math.Min(92,22+(int)watch.Elapsed.TotalSeconds*4),desc+"   ·   "+(int)watch.Elapsed.TotalSeconds+" 秒");
       }
       reader.Wait();
       if(process.ExitCode!=0)throw new InvalidDataException(args);
     }finally{if(!process.HasExited){process.Kill();process.WaitForExit();}}
   }
 }
 void RemoveKnown(string name){
   string path=Local(name);
   try{if(File.Exists(path)){CheckParent(path);if(!Reparse(path))File.Delete(path);}}catch{}
 }
 void Clear(){
   if(!created||folder==null||!Directory.Exists(folder)||Reparse(folder))return;
   foreach(Item item in items.Values)RemoveKnown(item.name);
   foreach(var n in new[]{"media-179.bin","paper-179.bin"})RemoveKnown(n);
   foreach(string n in new[]{"media","paper","Audio"})try{if(!Reparse(Local(n)))Directory.Delete(Local(n),false);}catch{}
   try{Directory.Delete(folder,false);}catch{}
 }
 public int Run(){
   try{
     Step(8,"正在检查空间与文件");Init();
     using(var blob=Resource("offline"))using(var z=new ZipArchive(blob,ZipArchiveMode.Read))Unpack(z,"B");
     using(var input=File.OpenRead(Local(SourceName)))using(var z=new ZipArchive(input,ZipArchiveMode.Read))Unpack(z,"S");
     Step(22,"准备画面与光效");
     Generate("--geometry",-1,"正在生成银丝轨迹");
     Check("guide.bin");Check("silk.bin");
     int ix=0;
     string[] labels={"英语","普通话","日语","韩语"};
     foreach(var lang in new[]{"en","zh","ja","ko"}){
       foreach(var theme in new[]{"media","paper"}){
         string desc=(theme=="media"?"深色":"浅色")+" · "+labels[ix/2]+"  ("+(ix+1)+"/8)";
         Step(100+ix*820/8,desc);
         Generate(theme+" "+lang,ix,desc);
         Check(theme+"-"+lang+".slc");
         ix++;
       }
     }
     Step(926,"正在复核全部文件");
     foreach(var n in new[]{"media-179.bin","paper-179.bin","Render.exe","Encoder.dll"})RemoveKnown(n);
     foreach(var i in items.Values)if(i.name!="Render.exe"&&i.name!="Encoder.dll")Check(i.name);
     if(dry){
        Directory.Move(folder,Path.Combine(Home,"Verified"));
        created=false;return 0;
     }
     Step(960,"正在由 Windows 安装到当前账户");
     installing=true;
     if(stop)throw new OperationCanceledException();
     var psi=new ProcessStartInfo(Path.Combine(Environment.SystemDirectory,"msiexec.exe"),"/i \""+Local("Install.msi")+"\" /qb /norestart"){WorkingDirectory=folder,UseShellExecute=false};
     using(var process=Process.Start(psi)){
        process.WaitForExit();
        if(process.ExitCode==1602)return 2;
        if(process.ExitCode!=0&&process.ExitCode!=3010)return 6;
        return process.ExitCode==3010?8:0;
     }
   }catch(OperationCanceledException){return 2;}
    catch(InvalidOperationException e){return e.Message=="space"?3:e.Message=="installed"?4:5;}
    catch(InvalidDataException){return 5;}
    catch(Exception){return 7;}
   finally{try{Clear();}catch{}}
 }
 [STAThread]public static int Main(string[] args){
   if(!SetDefaultDllDirectories(0xA00))return 7;
   if(args.Length==1&&args[0]=="--prepare-only")return new OfflineSetup(true,(v,s)=>{}).Run();
   if(args.Length!=0)return 9;
   bool first;
   using(var guard=new Mutex(true,@"Local\MoonwatchShimmer179_Setup",out first)){
     if(!first)return 4;
     var ui=new SetupWindow();ui.ShowDialog();return ui.Result;
   }
 }
}
internal sealed class SetupWindow:Window {
 readonly TextBlock headline,copy,phase,counter;
 readonly ProgressBar progress;
 readonly Button primary;
 readonly Button secondary;
 bool busy,finished;
 OfflineSetup job;
 public int Result=2;
 static SolidColorBrush Ink(string hex){return new SolidColorBrush((Color)ColorConverter.ConvertFromString("#"+hex));}
 static TextBlock Text(string s,int size,string color){return new TextBlock{Text=s,FontSize=size,Foreground=Ink(color),TextWrapping=TextWrapping.Wrap};}
 public SetupWindow(){
    Title="月泊星河 · 微闪 17.9";Width=568;SizeToContent=SizeToContent.Height;
    WindowStartupLocation=WindowStartupLocation.CenterScreen;ResizeMode=ResizeMode.CanMinimize;
    FontFamily=new FontFamily("Microsoft YaHei UI");Background=Ink("F7F8FC");
    var box=new StackPanel{Margin=new Thickness(34,27,34,29)};Content=box;
    var tag=Text("MOONWATCH     /     SHIMMER      17.9",12,"6059A8");tag.FontWeight=FontWeights.SemiBold;box.Children.Add(tag);
    headline=Text("月泊星河 · 微闪",27,"20233F");headline.FontWeight=FontWeights.SemiBold;headline.Margin=new Thickness(0,8,0,11);box.Children.Add(headline);
    copy=Text("将在这台电脑上离线生成全部无损画面，核对通过后安装。首次准备通常需要几分钟。请预留 2 GB 空间。\n\n只为当前账户添加独立入口，保留已有的反重力快捷方式。安装后可在开始菜单的「设置与试播」中选择语言与主题。",14,"4A5268");
    copy.LineHeight=23;copy.MinHeight=116;box.Children.Add(copy);
    var line=new Grid{Margin=new Thickness(0,14,0,7)};box.Children.Add(line);
    phase=Text("双主题   ·   四语配音   ·   60 帧 / 秒   ·   含源码",13,"535B75");line.Children.Add(phase);
    counter=Text("",13,"574B9B");counter.HorizontalAlignment=HorizontalAlignment.Right;line.Children.Add(counter);
    progress=new ProgressBar{Height=6,Maximum=1000,Background=Ink("E3E6F0"),Foreground=Ink("6355BE"),BorderThickness=new Thickness(0)};
    box.Children.Add(progress);
    var row=new StackPanel{Orientation=Orientation.Horizontal,HorizontalAlignment=HorizontalAlignment.Right,Margin=new Thickness(0,26,0,0)};box.Children.Add(row);
    secondary=new Button{Content="取消",MinWidth=85,Height=36,Background=Brushes.White,BorderBrush=Ink("D2D6E0"),Foreground=Ink("41465C"),FontSize=14};
    primary=new Button{Content="开始安装",IsDefault=true,MinWidth=126,Height=36,Margin=new Thickness(12,0,0,0),Foreground=Brushes.White,Background=Ink("5B51AA"),BorderBrush=Ink("5B51AA"),FontSize=14};
    row.Children.Add(secondary);row.Children.Add(primary);
    secondary.Click+=(s,e)=>CancelOrExit();primary.Click+=(s,e)=>{if(finished)Close();else Start();};
    Closing+=(s,e)=>{if(busy){e.Cancel=true;CancelOrExit();}};
    PreviewKeyDown+=(s,e)=>{if(e.Key==System.Windows.Input.Key.Escape)CancelOrExit();};
 }
 void CancelOrExit(){
    if(!busy){Close();return;}
    if(!job.Installing){secondary.IsEnabled=false;job.Cancel();phase.Text="正在取消…";}
 }
 void Paint(int value,string label){
    Dispatcher.BeginInvoke(new Action(()=>{
      if(!busy)return;
      progress.Value=value;counter.Text=(value/10).ToString()+"%";phase.Text=label;
      if(value>=960)secondary.IsEnabled=false;
    }));
 }
 async void Start(){
    if(busy)return;
    job=new OfflineSetup(false,Paint);
    busy=true;primary.IsEnabled=false;primary.Content="正在安装";
    headline.Text="正在准备开屏动画";
    Result=await Task.Run(()=>job.Run());
    busy=false;finished=true;primary.Content="关闭";primary.IsEnabled=true;secondary.Visibility=Visibility.Collapsed;
    if(Result==0||Result==8){
       headline.Text="安装完成";phase.Text="已核对全部 7,776 帧的无损缓存";counter.Text="100%";progress.Value=1000;
       copy.Text="从桌面的「月泊星河 · 微闪」启动，或到开始菜单选择「仅播放动画」。\n\n安装目录内附有源码 ZIP。卸载前请将修改过的源码另存。"+(Result==8?"\nWindows 提示需要重启。":"");
    }else{
       headline.Text=Result==2?"已取消安装":"未能安装";counter.Text="";
       phase.Text="状态码  "+Result;
       copy.Text=Result==2?"安装已取消。":Result==3?"磁盘空间不足，请预留至少 2 GB。":
          Result==4?"检测到已有的独立版微闪。请保留当前版本，或在 Windows 的应用设置中卸载该独立版后再安装。":
          Result==5?"本机无法生成与定版完全一致的缓存。可能与显卡、驱动、字体或文件完整性有关。没有安装不同的画面，请使用带预制缓存的完整 MSI。":
          Result==6?"Windows 安装程序未完成。请检查是否有其他安装正在进行，或使用完整 MSI。":
          "文件准备失败。请确认账户可写入本地目录，并核对安装包的 SHA-256。";
    }
 }
}
