using System;
using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace AntigravityBootAnimation {
    public sealed partial class WarmKittyView {
        // A single rising fold with a thin penumbra and one suspended star.
        // Same paths in the screen title and in the transparent icon study.
        static readonly Geometry Sail=Geometry.Parse(
            "M 10,221 C 47,183 53,113 77,55 C 99,1 149,-2 175,50 C 199,97 205,176 245,218 C 253,227 249,237 238,235 C 194,227 174,129 129,129 C 86,129 65,225 18,238 C 7,241 2,231 10,221 Z");
        static readonly Geometry Bevel=Geometry.Parse(
            "M 14,229 C 65,192 76,86 119,72 C 150,61 169,91 184,124 C 157,86 133,89 115,104 C 83,130 62,213 14,229 Z");
        static readonly Geometry Rim=Geometry.Parse(
            "M 84,64 C 117,-4 159,21 179,68 C 195,105 207,187 239,220 C 196,185 192,110 172,68 C 148,17 112,22 84,64 Z");
        static readonly Geometry Moon=Geometry.Parse(
            "M 66,217 C 89,186 105,147 131,147 C 155,147 173,188 181,204 C 167,183 150,164 130,164 C 106,164 90,194 66,217 Z");
        public static void Emblem(DrawingContext d,int n,bool icon,double phase,double glint){
            bool tiny=n<=24;
            var dark=Art.B("263B59");
            var edge=new Pen(dark,icon?(tiny?17:n<=48?10:6):1.2){LineJoin=PenLineJoin.Round};
            var band=new LinearGradientBrush{StartPoint=new Point(.20,.18),EndPoint=new Point(.82,.89)};
            band.GradientStops.Add(new GradientStop(Art.C("FFF6DD"),0));
            band.GradientStops.Add(new GradientStop(Art.C("EFF8FF"),.2));
            band.GradientStops.Add(new GradientStop(Art.C(icon?"AACCF4":"ABCFF9"),.46));
            band.GradientStops.Add(new GradientStop(Art.C(icon?"7C9AD8":"9CB9EB"),.69));
            band.GradientStops.Add(new GradientStop(Art.C("E1F6FF"),1));
            d.PushOpacity(Smooth(phase/.74));
            d.DrawGeometry(band,edge,Sail);
            if(!tiny){
                d.DrawGeometry(Art.B("6D5477B3"),null,Bevel);
                d.DrawGeometry(Art.B("F9FEFF"),null,Rim);
            }
            if(n>=40){
                d.DrawGeometry(Art.B("D6E8FF"),icon?new Pen(dark,n<=64?4:2):null,Moon);
            }
            if(!icon){
                // A moving reflection travels up the fold with the incoming thread.
                var sheen=new LinearGradientBrush{StartPoint=new Point(0,.24),EndPoint=new Point(1,.68)};
                sheen.GradientStops.Add(new GradientStop(Art.C("00FFFFFF"),phase*1.65-.56));
                sheen.GradientStops.Add(new GradientStop(Art.C("FFFFFFFF"),phase*1.65-.34));
                sheen.GradientStops.Add(new GradientStop(Art.C("00FFFFFF"),phase*1.65-.12));
                d.DrawGeometry(sheen,null,Sail);
            }
            d.PushOpacity(Smooth((phase-.36)/.59));
            d.PushTransform(new TranslateTransform(128,n<40?185:204));
            double r=tiny?43:n<40?37:30+4*glint;
            d.PushTransform(new ScaleTransform(r,r));
            d.DrawGeometry(Art.B("FFF2D1"),icon?new Pen(dark,(tiny?12:n<48?8:4)/r){LineJoin=PenLineJoin.Round}:null,diamond);
            d.Pop();d.Pop();d.Pop();d.Pop();
        }
        static void PaintEmblem(DrawingContext d,double time,double shine){
            double progress=Smooth((time-5.085)/.87);
            double k=(58+6*(1-progress))/256;
            d.PushTransform(new TranslateTransform(0,-87+7*(1-progress)));
            d.PushTransform(new ScaleTransform(k,k));
            d.PushTransform(new TranslateTransform(-128,-128));
            Emblem(d,58,false,progress,shine);
            d.Pop();d.Pop();d.Pop();
        }
        internal static void PaintLettering(DrawingContext d,double time){
            var cfg=new Config();
            const double RevealAt=9.2;
            const double k=1920d/1456;
            d.PushTransform(new TranslateTransform(-44,(1080-k*816)*.5-156));d.PushTransform(new ScaleTransform(k,k));
            double crest=Smooth((time-5.00)/.32);
            double rule=Ease(Unit((time-5.04)/1.25));
            double word=Smooth((time-5.17)/1.38);
            double vanish=Smooth((time-RevealAt+.06)/.43);
            double extent=Math.Min(1.24,cfg.introScale);
            if(crest>0&&vanish<1){
                d.PushTransform(new TranslateTransform(434,314));
                d.PushTransform(new ScaleTransform(extent,extent));
                d.PushOpacity(1-vanish);
                double spark=Bell((time-5.18)/.24)+.45*Bell((time-6.61)/.29);
                d.PushOpacity(crest);
                d.DrawEllipse(Art.Halo("1D475F91"),null,new Point(0,-7),362,176);
                d.DrawEllipse(Art.Halo("39788AB5"),null,new Point(0,-78),127,23);
                for(int sign=-1;sign<=1;sign+=2){
                    var line=new LinearGradientBrush(Art.C("AAC8D5E6"),Art.C("00BFCFE4"),
                        new Point(sign>0?0:1,.5),new Point(sign>0?1:0,.5));
                    d.DrawLine(new Pen(line,.98),new Point(42*sign,-82),new Point((43+134*rule)*sign,-82));
                    Spark(d,(42+124*rule)*sign,-82,2.7,.46*Math.Sin(rule*Math.PI),true);
                }
                Spark(d,0,-78,9.9+spark*3.55,(.83+spark*.14)*(1-Smooth((time-5.18)/.35)),true);
                PaintEmblem(d,time,spark);
                d.Pop();
                d.PushOpacity(1-Smooth((time-RevealAt+.12)/.47));
                double sweep=Smooth((time-5.24)/1.43);
                double beam=Bell((time-5.92)/.38);
                var center=new Point(680*sweep-341,6);
                d.PushOpacity(beam);
                d.DrawEllipse(Art.Halo("34537BB7"),null,center,100,116);
                d.DrawEllipse(Art.Halo("39ABCBFC"),null,center,87,1.55);
                d.Pop();
                Illuminate(d,SilverText("Antigravity","Georgia",86),word,6*(1-word),false);
                d.Pop();
                double phrase=Smooth((time-6.51)/.92),answer=Smooth((time-7.67)/.65);
                if(phrase>0){
                    d.PushOpacity(1-Smooth((time-RevealAt+.19)/.48));
                    if(cfg.showWelcomeSubtitle){
                        DrawSilverGreeting(d,time);
                    }
                    else if(cfg.showBrandTagline)Illuminate(d,SilverText("moonlight","Georgia",19),phrase,80,true);
                    d.Pop();
                }
                d.Pop();d.Pop();d.Pop();
            }

            d.Pop();d.Pop();
        }
    }
}
