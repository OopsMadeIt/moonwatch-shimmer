using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Globalization;
namespace Silvernight {
public sealed partial class Once {
 long[] draws,submits;
 long shownAt,voiceAt;
 readonly System.Collections.Generic.List<string> events=new System.Collections.Generic.List<string>();
 bool diagnostic;
 string finishReason="closed";
 void Probe(bool inspect){
  diagnostic=inspect;
  if(diagnostic){draws=new long[972];submits=new long[972];}
 }
 void SaveTimes(bool inspect,string language){
  if(!diagnostic||!started)return;
  try{
   string dir=Path.Combine(Path.GetTempPath(),"Moonwatch-Shimmer-Checks");
   Directory.CreateDirectory(dir);
   string file=Process.GetCurrentProcess().Id+".csv";
   File.WriteAllLines(Path.Combine(dir,file+".events"),events);
   using(var f=new StreamWriter(Path.Combine(dir,file),false)){
    f.WriteLine("freq,show,audio,language,light,muted,route,cache,rendered,submitted,largest,exit,reason,claimed,backgrounds,foregrounds,backgroundTicks");
    f.WriteLine(String.Join(",",Stopwatch.Frequency,shownAt,voiceAt,language,day,muted,CachedIntro.route,CachedIntro.decoded,rendered,submitted,largest,exit,finishReason,focus!=null&&focus.Claimed,leaves,returns,AwayTicks()));
    f.WriteLine("id,begin,end");
    for(int i=0;i<972;i++)f.WriteLine(i+","+draws[i]+","+submits[i]);
   }
  }catch(Exception){}
 }
}
}
