using System;
using System.IO;
using System.Threading;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Windows;
using System.Windows.Input;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using System.Management;

[assembly:System.Reflection.AssemblyProduct("Moonwatch Shimmer 17.9")]
[assembly:System.Reflection.AssemblyFileVersion("17.9.0.0")]
[assembly:System.Reflection.AssemblyVersion("17.9.0.0")]

namespace Silvernight {
public sealed partial class Once : Application {
 const int W=1456,H=816;
 const double Length=16.2;
 static readonly string Base=AppDomain.CurrentDomain.BaseDirectory;
 [DllImport("kernel32.dll",SetLastError=true)]static extern bool SetDefaultDllDirectories(uint flags);
 static readonly string Host=System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","antigravity","Antigravity.exe");
 readonly GreetingAudio voice=new GreetingAudio();
 readonly Stopwatch clock=new Stopwatch();
 readonly object swap=new object();
 readonly AutoResetEvent ready=new AutoResetEvent(false);
 byte[] back=new byte[W*H*4],front=new byte[W*H*4];
 int pending=-1,submitted,previous=-1,largest,queued,rendered;
 [DllImport("kernel32.dll",CharSet=CharSet.Unicode)] static extern IntPtr CreateWaitableTimerEx(IntPtr security,string name,uint flags,uint access);
 [DllImport("kernel32.dll")] static extern bool SetWaitableTimer(IntPtr timer,ref long due,int cycle,IntPtr cb,IntPtr state,bool resume);
 sealed class Pace : IDisposable {
  readonly EventWaitHandle pulse;
  public Pace(){
   var timer=CreateWaitableTimerEx(IntPtr.Zero,null,2,0x100002);
   if(timer==IntPtr.Zero)return;
   pulse=new EventWaitHandle(false,EventResetMode.AutoReset);
   pulse.SafeWaitHandle=new Microsoft.Win32.SafeHandles.SafeWaitHandle(timer,true);
  }
  public void Delay(double seconds){
   long due=-(long)Math.Max(1500,seconds*10000000-2200);
   if(pulse!=null&&SetWaitableTimer(pulse.SafeWaitHandle.DangerousGetHandle(),ref due,0,IntPtr.Zero,IntPtr.Zero,false))
    pulse.WaitOne(30);
   else Thread.Sleep(1);
  }
  public void Dispose(){if(pulse!=null)pulse.Dispose();}
 }
 FrameWindow window;
 Handoff handoff;
 double fadeAt=-1,skipAt=-1,fadeDuration;
 double lastTick=-1;
 Thread worker;
 volatile bool stop;
 volatile bool running;
 bool day,muted,started,requested,launch;
 int exit;
 static int existingId;
 static bool SameApp(Process p){
  return !p.HasExited&&String.Equals(p.MainModule.FileName,Host,StringComparison.OrdinalIgnoreCase);
 }
 // Electron's renderer/GPU and Node tools can use the very same executable.
 // A real main process can also have no visible window while parked in the tray.
 static bool Running(){
  existingId=0;
  var all=Process.GetProcessesByName("Antigravity");
  try{
   if(all.Length==0)return false;
   bool candidate=false;
   foreach(var p in all){
    try{if(SameApp(p)){candidate=true;break;}}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
   }
   if(!candidate)return false;
   // Ask the local provider for host IDs only. It filters tool/renderer arguments in place.
   const string query="SELECT ProcessId FROM Win32_Process WHERE Name='Antigravity.exe' AND CommandLine IS NOT NULL"+
       " AND NOT (CommandLine LIKE '%--type=%' OR CommandLine LIKE '%--type %' OR CommandLine LIKE '%--import%'"+
       " OR CommandLine LIKE '%--require%' OR CommandLine LIKE '%--eval%' OR CommandLine LIKE '%--inspect-brk%')";
   using(var search=new ManagementObjectSearcher(query))
   using(var rows=search.Get()){
    foreach(ManagementObject row in rows)using(row){
     int id=Convert.ToInt32(row["ProcessId"]);
     foreach(var p in all)if(p.Id==id){
      try{if(SameApp(p)){existingId=id;return true;}}catch(InvalidOperationException){}catch(System.ComponentModel.Win32Exception){}
     }
    }
    return false;
   }
  }catch(ManagementException){return true;}catch(UnauthorizedAccessException){return true;}
   catch(COMException){return true;}
  finally{foreach(var p in all)p.Dispose();}
 }
 [DllImport("user32.dll")]static extern IntPtr GetForegroundWindow();
 [DllImport("user32.dll")]static extern uint GetWindowThreadProcessId(IntPtr hwnd,out uint pid);
 FocusGate focus;
 bool SwitchedAway(){
  uint pid;IntPtr frontWindow=GetForegroundWindow();
  if(focus.Ignore(frontWindow,window.Handle))return false;
  GetWindowThreadProcessId(frontWindow,out pid);
  if(handoff!=null&&handoff.Belongs(pid)){focus.HostVisible();return false;}
  try{using(var p=Process.GetProcessById((int)pid)){if(!SameApp(p))return true;focus.HostVisible();return false;}}
  catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
  catch(System.ComponentModel.Win32Exception){return true;}
 }
 void OpenHost(){
  if(!launch||requested)return;
  requested=true;
  var host=Process.Start(new ProcessStartInfo(Host){UseShellExecute=false,WorkingDirectory=System.IO.Path.GetDirectoryName(Host)});
  if(host==null)throw new InvalidOperationException("Host did not start");
  if(started&&!stop&&launch&&handoff==null)handoff=new Handoff(host);else host.Dispose();
 }
 bool TrackExisting(){
  if(existingId<=0)return false;
  Process p=null;
  try{
   p=Process.GetProcessById(existingId);
   if(!SameApp(p))return false;
   handoff=new Handoff(p);p=null;return true;
  }catch(ArgumentException){return false;}catch(InvalidOperationException){return false;}
   catch(System.ComponentModel.Win32Exception){return false;}
  finally{if(p!=null)p.Dispose();}
 }
 [STAThread] public static int Main(string[] args){
  if(!SetDefaultDllDirectories(0xA00))return 15;
  if(args.Length==1&&args[0]=="--settings")return Preferences.ShowOptions();
  var pref=Preferences.Load();
  bool? force=null;bool quiet=pref.Quiet,trace=false,open=args.Length==0&&File.Exists(Host),replay=false;
  string language=pref.Lang;
  foreach(string arg in args){
   if(arg=="--muted")quiet=true;
   else if(arg=="--preview")open=false;
   else if(arg.StartsWith("--lang=",StringComparison.Ordinal)&&Preferences.Valid(arg.Substring(7)))language=arg.Substring(7);
   else if(arg=="--light")force=true;
   else if(arg=="--dark")force=false;
   else if(arg=="--inspect")trace=true;
   else if(arg=="--launch")open=true;
    else if(arg=="--replay"){open=true;replay=true;}
   else return 2;
  }
  if(trace&&!quiet)return 2;
  if(open&&(!File.Exists(Host)||trace||force.HasValue))return 2;
  bool first;
  using(var guard=new Mutex(true,@"Local\Moonwatch_Shimmer179_Once",out first)){
   if(!first)return open?WakeExisting():3;
   using(var running17=new Mutex(true,@"Local\Moonwatch_Shimmer179_Preview",out first)){
   if(!first)return 3;
   bool light=force??pref.Paper();
   AntigravityBootAnimation.WarmKittyView.Language=language;
   var app=new Once{ShutdownMode=ShutdownMode.OnExplicitShutdown,day=light,muted=quiet,launch=open};
   try {
    // The user's separate trial link can replay over an existing host. A
    // regular desktop/tray invocation always takes the fast path.
    if(open&&Running()&&(!replay||!app.TrackExisting())){app.OpenHost();return 0;}
    app.Probe(trace);
    app.Startup+=(s,e)=>app.Start();
    app.DispatcherUnhandledException+=(s,e)=>{e.Handled=true;app.Done(6);};
    app.Run();
   }catch{app.exit=5;}
   finally{
    app.stop=true;app.Signal(false);app.clock.Stop();app.ready.Set();app.voice.Stop();
    if(app.worker!=null)app.worker.Join(1500);
    if(open&&!app.requested)try{app.OpenHost();}catch{app.exit=7;}
     if(app.handoff!=null)app.handoff.Dispose();
    app.SaveTimes(trace,language);
   }
   return app.exit;
   }
  }
 }
 [DllImport("user32.dll")] static extern bool IsIconic(IntPtr handle);
 bool away;
 void SyncPlayback(){
  if(!started||stop||launch||!window.IsHandleCreated)return;
  // Windows may minimize without a matching Deactivate, or activate while still iconic.
  bool play=!away&&!IsIconic(window.Handle);
  if(play==running)return;
  if(!play){
   clock.Stop();running=false;
   if(!muted&&!voice.Pause())Done(8);
  }else{
   if(!muted&&!voice.Resume()){Done(8);return;}
   clock.Start();running=true;ready.Set();
  }
 }
 void Start(){
  window=new FrameWindow(day,launch);
  if(handoff!=null)handoff.BeforeShow(window);
  var handle=window.Handle;
  window.KeyDown+=(s,e)=>{if(e.KeyCode==System.Windows.Forms.Keys.Escape||e.KeyCode==System.Windows.Forms.Keys.Space||e.KeyCode==System.Windows.Forms.Keys.Enter)Skip();};
  window.MouseDown+=(s,e)=>{if(e.Button==System.Windows.Forms.MouseButtons.Left)Skip();};
  window.FormClosed+=(s,e)=>Done(0);
  window.Deactivate+=(s,e)=>{away=true;SyncPlayback();};
  window.Activated+=(s,e)=>{away=false;SyncPlayback();};
  window.Resize+=(s,e)=>SyncPlayback();
  worker=new Thread(Render){IsBackground=true};
  worker.SetApartmentState(ApartmentState.STA);worker.Start();
  var watchdog=new DispatcherTimer{Interval=TimeSpan.FromSeconds(12)};
  watchdog.Tick+=(s,e)=>{watchdog.Stop();if(!started)Done(9);};
  watchdog.Start();
 }
 void Render(){
  try{
   using(var pace=new Pace())
   using(var v=new CachedIntro(day)){
    int last=-1;
    while(!stop){
     if(last>=0&&!running){ready.WaitOne();continue;}
     double t=clock.Elapsed.TotalSeconds;
     int frame=Math.Min(971,(int)(t*60));
     if(frame<=last){pace.Delay((last+1)/60.0-t);continue;}
     var data=v.Draw(W,H,frame);
     if(stop)return;
     Marshal.Copy(data,back,0,back.Length);
     lock(swap){var buffer=front;front=back;back=buffer;pending=frame;}
     rendered++;
     if(last<0)Dispatcher.BeginInvoke(new Action(Show));
     else if(Interlocked.Exchange(ref queued,1)==0)Dispatcher.BeginInvoke(DispatcherPriority.Render,new Action(()=>{
      Interlocked.Exchange(ref queued,0);Present(null,EventArgs.Empty);
     }));
     last=frame;
     if(frame==971)break;
     if(!stop)v.Prepare(frame+1);
    }
   }
  }catch{if(!stop)Dispatcher.BeginInvoke(new Action(()=>Done(4)));}
 }
 void Blit(){
  lock(swap){
   if(pending<=previous)return;
   if(diagnostic)draws[pending]=Stopwatch.GetTimestamp();
   window.Display(front,clock.Elapsed.TotalSeconds);
   if(diagnostic)submits[pending]=Stopwatch.GetTimestamp();
   largest=Math.Max(largest,pending-previous);previous=pending;submitted++;
  }
 }
 void Show(){
  if(stop)return;
  focus=new FocusGate(GetForegroundWindow());
  Blit();window.Show();window.Activate();
  if(diagnostic)shownAt=Stopwatch.GetTimestamp();
  if(stop)return;
  started=true;
  if(!muted&&!voice.Start(System.IO.Path.Combine(Base,"Audio",AntigravityBootAnimation.WarmKittyView.Language+".wav"))){
   if(!launch){Done(8);return;}
   muted=true; // Losing an audio output must never prevent the IDE from opening.
  }
  if(diagnostic)voiceAt=Stopwatch.GetTimestamp();
  clock.Start();running=true;ready.Set();
  if(launch){
   window.TopMost=true;OpenHost();
  }
  var heartbeat=new DispatcherTimer{Interval=TimeSpan.FromMilliseconds(16)};
  heartbeat.Tick+=(s,e)=>{
   if(stop){heartbeat.Stop();return;}
   SyncPlayback();
   if(running)Transition(clock.Elapsed.TotalSeconds);
  };
  heartbeat.Start();
 }
 void Skip(){
  if(!launch||!started){Done(0);return;}
  if(skipAt>=0)return;
  skipAt=clock.Elapsed.TotalSeconds;
  voice.Stop();
 }
 void Present(object sender,EventArgs args){
  if(stop||!running)return;
  Blit();
  Transition(clock.Elapsed.TotalSeconds);
 }
 void Transition(double now){
  if(stop||now-lastTick<.004)return;
  lastTick=now;
  if(!launch){if(now>=Length)Done(0);return;}
  if(now>.08)OrderPlayback(now);
  bool skip=skipAt>=0;
  bool aligned=handoff!=null&&handoff.Match(window,now,skip||now>=9.9);
  // Wait for a stable destination. Never strand the splash if the host is slow
  // or fails to make a window. Keep stepping after the last vector frame.
  if(fadeAt<0){
   if(!skip&&now<Length-.65)return;
   if(!behind&&!aligned&&now<Math.Min(Length+1.65,skip?skipAt+.45:Double.MaxValue))return;
   fadeAt=now;fadeDuration=skip?.16:.65;
  }
  double progress=(now-fadeAt)/fadeDuration;
  window.Fade((byte)Math.Round(255*(1-Handoff.Ease(progress))));
  if(progress>=1){finishReason=skip?"skip":"complete";Handoff.DwmFlush();Done(0);}
 }
 void Done(int code){
  if(stop)return;
  stop=true;Signal(false);clock.Stop();ready.Set();exit=code;
  voice.Stop();
  if(window!=null&&!window.IsDisposed)window.Dispose();
  Shutdown(code);
 }
}
}
