using System;
using System.IO;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
namespace AntigravityBootAnimation {
    sealed class Config {public double introScale=1;public bool showWelcomeSubtitle=true,showBrandTagline=true;}
    static class Art {
        public static Color C(string hex){return (Color)ColorConverter.ConvertFromString("#"+hex);}
        public static SolidColorBrush B(string hex){var b=new SolidColorBrush(C(hex));b.Freeze();return b;}
        public static void Label(DrawingContext d,string value,double x,double y,double size,string color,bool center=false,string font="Microsoft YaHei UI"){
            var t=new FormattedText(value,CultureInfo.InvariantCulture,FlowDirection.LeftToRight,new Typeface(font),size,B(color),1.0);
            d.DrawText(t,new Point(center?x-t.Width/2:x,y));
        }
        public static RadialGradientBrush Halo(string col,double x=.5,double y=.5,double rx=.5,double ry=.5){
            Color c=C(col);
            return new RadialGradientBrush(c,Color.FromArgb(0,c.R,c.G,c.B)){
                Center=new Point(x,y),GradientOrigin=new Point(x,y),RadiusX=rx,RadiusY=ry};
        }
    }
    public sealed partial class WarmKittyView {
        static double Unit(double n){return Math.Max(0,Math.Min(1,n));}
        static double Smooth(double n){n=Unit(n);return n*n*(3-2*n);}
        static double Ease(double x){
            double a=0,b=1;
            for(int i=0;i<15;i++){
                double t=(a+b)*.5,u=1-t;
                if(3*u*u*t*.22+3*u*t*t*.36+t*t*t<x)a=t;else b=t;
            }
            return 1-Math.Pow(1-a,3);
        }
        static double Bell(double x){return Math.Exp(-x*x);}
        static readonly Geometry diamond=Geometry.Parse("M0,-1 C.09,-.29 .29,-.09 .9,0 C.29,.09 .09,.29 0,1 C-.09,.29 -.29,.09 -.9,0 C-.29,-.09 -.09,-.29 0,-1 Z");
        static readonly Dictionary<string,Geometry> labels=new Dictionary<string,Geometry>();
        static void Spark(DrawingContext d,double x,double y,double rad,double light,bool silver){
            if(light<=.002)return;
            d.PushOpacity(Unit(light));
            var spot=new Point(x,y);
            d.DrawEllipse(Art.Halo(silver?"52B7C5DB":"5BFF968D"),null,spot,rad*3.1,rad*3.1);
            d.DrawEllipse(Art.Halo(silver?"8BD9E0EB":"9AFFB591"),null,spot,rad*1.45,rad*1.45);
            d.DrawEllipse(Art.Halo(silver?"86EDF0FC":"92FFE1D1"),null,spot,rad*3.5,rad*.064);
            d.PushTransform(new TranslateTransform(x,y));d.PushTransform(new ScaleTransform(rad,rad));
            d.DrawGeometry(Art.B(silver?"F3F5FA":"FFF4EC"),null,diamond);
            d.Pop();d.Pop();d.Pop();
        }
        static Geometry SilverText(string text,string font,double scale){
            string key="lunar"+font+scale+text;
            Geometry g;
            if(!labels.TryGetValue(key,out g)){
                var fmt=new FormattedText(text,System.Globalization.CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    new Typeface(new FontFamily(font),FontStyles.Normal,FontWeights.Normal,FontStretches.Normal),scale,Brushes.White,1);
                g=fmt.BuildGeometry(new Point(0,0));g.Freeze();labels[key]=g;
            }
            return g;
        }
        static void Illuminate(DrawingContext d,Geometry shape,double progress,double y,bool caption){
            if(progress<=0)return;
            var ink=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
            double head=progress*1.58-.25;
            for(int i=0;i<=52;i++){
                double x=i/52.0;
                double v=Smooth((head-x+.23)/.48);
                double glint=Bell((head-x-.195)/.091);
                double l=(caption?194:219)-Math.Abs(x-.48)*9+glint*(caption?36:46);
                var color=Color.FromArgb((byte)(255*v),(byte)Math.Min(255,l),(byte)Math.Min(255,l+10),(byte)Math.Min(255,l+24));
                ink.GradientStops.Add(new GradientStop(color,x));
            }
            Rect bounds=shape.Bounds;
            d.PushTransform(new TranslateTransform(-bounds.X-bounds.Width*.5,y-bounds.Y-bounds.Height*.5));
            if(!caption && progress<.93){
                // A hairline catches the moving light just ahead of the filled glyphs.
                var silver=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
                for(int i=0;i<=60;i++){
                    double x=i/60.0;
                    double amount=Bell((x-head-.175)/.11)*Smooth(progress/.22);
                    silver.GradientStops.Add(new GradientStop(Color.FromArgb((byte)(167*amount),181,208,244),x));
                }
                d.DrawGeometry(null,new Pen(silver,.94){LineJoin=PenLineJoin.Round},shape);
            }
            d.DrawGeometry(ink,null,shape);d.Pop();
        }
    }
}
