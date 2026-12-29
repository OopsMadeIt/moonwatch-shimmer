using System;
using System.Windows;
using System.Windows.Media;
using System.Globalization;
namespace AntigravityBootAnimation {
 public sealed partial class WarmKittyView {
    // Every word gets a measured onset and a short flowing reveal, encoded in the glyph mask.
    sealed class CueLine {
        readonly DrawingGroup letters=new DrawingGroup();
        public float[] Timing;
        public CueLine(int kind,string txt,Typeface face,double size,double spacing,double[] onset,double fade,double end){
            double begin=onset[0],span=onset[onset.Length-1]-begin;
            if(onset.Length!=txt.Length)throw new ArgumentException("onset count");
            Func<string,FormattedText> run=t=>new FormattedText(t,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,size,Brushes.White,1.0);
            Rect edge=run(txt).BuildGeometry(new Point()).Bounds;
            double mid=edge.X+(edge.Width+spacing*(txt.Length-1))*.5;
            using(var dc=letters.Open()){
              for(int i=0;i<txt.Length;i++){
                if(txt[i]==' ')continue;
                var fmt=run(txt.Substring(i,1));
                double x=run(txt.Substring(0,i+1)).WidthIncludingTrailingWhitespace-fmt.WidthIncludingTrailingWhitespace+i*spacing-mid;
                var path=fmt.BuildGeometry(new Point(x,-edge.Y-edge.Height*.5));
                byte t=(byte)Math.Round(255*Math.Max(0,Math.Min(1,(onset[i]-begin)/span)));
                var brush=new LinearGradientBrush(Color.FromRgb(t,0,0),Color.FromRgb(t,255,0),90);
                dc.DrawGeometry(brush,null,path);
              }
            }
            letters.Freeze();
            double hw=letters.Bounds.Width*.5;
            if(hw>259||hw<10||span<.04||begin+span+.25>=fade)throw new ArgumentException("caption metrics "+txt);
            Timing=new float[]{(float)begin,(float)span,(float)fade,(float)end,(float)(hw+(kind==0?23:25)),kind};
        }
        public void Draw(DrawingContext d){d.DrawDrawing(letters);}
    }
    public static string Language="en";
    [ThreadStatic] static CueLine[] verses;
    static CueLine Verse(int i){
        if(verses==null)verses=MakeLines();
        return verses[i];
    }
    internal static float[] Clock(int n){return Verse(n).Timing;}
    internal static int AtFrame(int id){
        // Each transition is within a transparent interval.
        return id<Math.Ceiling(Clock(0)[3]*60.0)?0:id<Math.Ceiling(Clock(1)[3]*60.0)?1:2;
    }
    static CueLine Line(int kind,string chunks,double[] times,double fade,double end){
        string[] words=chunks.Split('|');
        string text=String.Concat(words);
        var onset=new double[text.Length];int pos=0;
        if(times.Length!=words.Length*2)throw new ArgumentException("word clock");
        for(int n=0;n<words.Length;n++){
            for(int j=0;j<words[n].Length;j++)
                onset[pos++]=times[2*n]+(times[2*n+1]-times[2*n])*j/Math.Max(1,words[n].Length-1);
        }
        bool latin=Language=="en",status=kind==0;
        string name=latin?(status?"Segoe UI":"Georgia"):(Language=="zh"?"Microsoft YaHei UI":Language=="ja"?"Yu Gothic Medium":"Malgun Gothic");
        var face=new Typeface(new FontFamily(name),latin&&!status?FontStyles.Italic:FontStyles.Normal,status?FontWeights.SemiBold:FontWeights.Normal,FontStretches.Normal);
        return new CueLine(kind,text,face,status?(latin?18.6:20.5):(latin?27.7:25.8),status?(latin?5.25:3.2):(latin?.56:1.12),onset,fade,end);
    }
    static CueLine[] MakeLines(){
        switch(Language){
        case "zh":return new[]{
          Line(0,"已上线",new double[]{5.97,6.42},6.93,7.29),
          Line(1,"欢迎回来，|主人。",new double[]{7.34,8.13,8.79,9.12},9.59,9.88),
          Line(2,"今天，|我们|一起|做点|什么呢？",new double[]{9.93,10.36,10.70,10.89,11.05,11.23,11.39,11.58,11.73,12.11},14.01,14.49)};
        case "ja":return new[]{
          Line(0,"起動",new double[]{6.38,6.58},7.04,7.42),
          Line(1,"おかえりなさい、|マスター。",new double[]{7.47,8.31,8.58,9.08},9.55,9.86),
          Line(2,"今日は|何を|作り|ましょうか？",new double[]{9.91,10.23,10.36,10.55,10.74,10.91,11.02,11.60},14.01,14.49)};
        case "ko":return new[]{
          Line(0,"가동 완료",new double[]{5.95,6.54},7.23,7.65),
          Line(1,"어서 오세요, |마스터.",new double[]{7.71,8.59,9.03,9.53},10.17,10.60),
          Line(2,"오늘은 |뭘 |만들어 |볼까요?",new double[]{10.66,11.10,11.19,11.34,11.45,11.84,11.96,12.41},14.01,14.49)};
        default:return new[]{
          Line(0,"ONLINE",new double[]{5.91,6.36},6.87,7.26),
          Line(1,"Welcome |back, |Master.",new double[]{7.31,7.63,7.66,7.95,8.09,8.48},8.88,9.14),
          Line(2,"So, |what |are |we |building |today?",new double[]{9.19,9.59,9.80,9.97,10.01,10.09,10.12,10.21,10.26,10.55,10.63,10.98},14.01,14.49)};
        }
    }
 }
}