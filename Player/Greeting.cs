using System;
using System.Windows;
using System.Windows.Media;

namespace AntigravityBootAnimation {
    public sealed partial class WarmKittyView {
        // Optical positions derived from the italic face, including kerning and punctuation.
        private static readonly string Salute="Welcome back, Master.";
        private static readonly double[] Onsets={6.535,6.592,6.635,6.684,6.732,6.775,6.811,0,7.018,7.073,7.133,7.184,7.253,0,7.690,7.761,7.823,7.886,7.955,8.024,8.091};
        sealed class SilverLine {
            public readonly Geometry[] bounds=new Geometry[Salute.Length];
            public readonly double[] centers=new double[Salute.Length];
            public readonly double star;
            public SilverLine(){
                var face=new Typeface(new FontFamily("Georgia"),FontStyles.Italic,FontWeights.Normal,FontStretches.Normal);
                Func<string,FormattedText> run=t=>new FormattedText(t,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,face,27.7,Brushes.White,1.0);
                const double spacing=.64;
                var full=run(Salute);
                var edge=full.BuildGeometry(new Point(0,0)).Bounds;
                double mid=edge.X+(edge.Width+spacing*(Salute.Length-1))*.5;
                star=mid+20.5;
                for(int i=0;i<Salute.Length;i++){
                    if(Salute[i]==' ')continue;
                    var fmt=run(Salute.Substring(i,1));
                    double dx=run(Salute.Substring(0,i+1)).WidthIncludingTrailingWhitespace-fmt.WidthIncludingTrailingWhitespace+i*spacing-mid;
                    var g=fmt.BuildGeometry(new Point(dx,-edge.Y-edge.Height*.5));
                    var b=g.Bounds;
                    centers[i]=b.X+b.Width*.5;
                    g.Freeze();
                    bounds[i]=g;
                }
            }
        }
        static readonly Lazy<SilverLine> Motto=new Lazy<SilverLine>(()=>new SilverLine());
        static readonly Geometry Bow=Geometry.Parse("M0,0 C13,-.4 28,-.22 46,5 Q23,.23 0,1.0 Z");
        static readonly Geometry Echo=Geometry.Parse("M0,0 Q12,2.2 24,-1.5 Q13,3.2 0,.6 Z");
        static void GleamingEdge(DrawingContext d,int side,double opacity,double flash,double stroke){
            if(opacity<=.001)return;
            d.PushOpacity(opacity);
            d.PushTransform(new ScaleTransform(side,1));
            d.PushTransform(new TranslateTransform(Motto.Value.star,.05));
            Spark(d,0,0,4.3+flash*2.35,.62+.36*flash,true);
            d.DrawEllipse(Art.Halo("5392B7F0"),null,new Point(.5,0),12.6,4.2);
            d.PushTransform(new TranslateTransform(6.0,-.5));
            var shine=new LinearGradientBrush(Art.C("C4D5E4FC"),Art.C("00B2C7F0"),0);
            d.PushTransform(new ScaleTransform(.14+.86*stroke,1));
            d.DrawGeometry(shine,null,Bow);
            d.PushTransform(new TranslateTransform(2.8,-.5));d.PushTransform(new ScaleTransform(1,-1));
            d.PushOpacity(.51);d.DrawGeometry(shine,null,Echo);d.Pop();
            d.Pop();d.Pop();
            d.DrawEllipse(Art.B("A4D4E6FF"),null,new Point(25.4,-1.4),.89,.89);
            d.Pop();d.Pop();d.Pop();d.Pop();d.Pop();
        }
        static void DrawSilverGreeting(DrawingContext d,double time){
            const double y=88.0;
            double left=Smooth((time-6.520)/.36),right=Smooth((time-8.037)/.35);
            d.PushTransform(new TranslateTransform(0,y));
            double sheen=Bell((time-8.365)/.30);
            double floatIn=Smooth((time-6.51)/.89);
            d.PushOpacity(.74*floatIn+.16*sheen);
            d.DrawEllipse(Art.Halo("23335790"),null,new Point(0,0),218,39);
            d.DrawEllipse(Art.Halo("1DA6CBFF"),null,new Point(0,1),178,10);
            d.Pop();
            GleamingEdge(d,-1,left,Bell((time-6.74)/.177),Smooth((time-6.56)/.54));
            GleamingEdge(d, 1,right,Bell((time-8.276)/.196),Smooth((time-8.05)/.51));
            var line=Motto.Value;
            for(int i=0;i<Salute.Length;i++){
                Geometry letter=line.bounds[i];
                if(letter==null)continue;
                double a=(time-Onsets[i])/.302;
                if(a<=0)continue;
                double show=Smooth(a),trace=Bell((a-.886)/.44);
                double x=line.centers[i];
                double glint=Bell((time-8.296-x*.00164)/.125);
                double lux=.54*trace+.35*glint;
                d.PushOpacity(show);
                d.PushTransform(new TranslateTransform(0,1.8*(1-show)));
                if(Char.IsLetter(Salute[i])){
                    d.PushOpacity(.25+.53*lux);
                    d.DrawEllipse(Art.Halo("437FA9E5"),null,new Point(x,1),18.5,20.6);
                    d.Pop();
                }
                double[] radii={6.1,3.1,1.52};
                for(int j=0;j<radii.Length;j++){
                    var color=Color.FromArgb((byte)((5+4*j)*(1+lux*2.4)),139,184,250);
                    var pen=new Pen(new SolidColorBrush(color),radii[j]);
                    pen.LineJoin=PenLineJoin.Round;
                    d.DrawGeometry(null,pen,letter);
                }
                var ink=new LinearGradientBrush{StartPoint=new Point(.22,0),EndPoint=new Point(.46,1)};
                ink.GradientStops.Add(new GradientStop(Art.C("A1B4D3"),0));
                ink.GradientStops.Add(new GradientStop(Art.C("F2F7FF"),.30));
                ink.GradientStops.Add(new GradientStop(Art.C("E1EAFB"),.51));
                ink.GradientStops.Add(new GradientStop(Art.C("B5C9EB"),.79));
                ink.GradientStops.Add(new GradientStop(Art.C("E2EDFF"),1));
                d.DrawGeometry(ink,null,letter);
                if(lux>.002){
                    d.PushOpacity(Unit(lux*1.34));
                    d.DrawGeometry(Brushes.White,new Pen(Art.B("9EE2F1FF"),.24){LineJoin=PenLineJoin.Round},letter);
                    d.Pop();
                }
                if(i==Salute.Length-1)Spark(d,x,7.5,2.45*trace,.72*trace,true);
                d.Pop();d.Pop();
            }
            d.Pop();
        }
    }
}
