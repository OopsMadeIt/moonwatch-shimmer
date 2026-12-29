using System;
using System.Windows;
using System.Windows.Media;
namespace AntigravityBootAnimation {
    public sealed partial class WarmKittyView {
        // The two halves of the outer fold share the crown control point.
        // Work in design pixels relative to (434,227). Split the original
        // emblem's crown cubic at u=.5, then draw each growing silk wing.
        static Point MixP(Point a,Point b,double k){return a+(b-a)*k;}
        static Point Orig(double x,double y){return new Point((x-128)*58/256,(y-128)*58/256);}
        static Point[] Part(Point a,Point b,Point c,Point d,double u){
            Point ab=MixP(a,b,u),bc=MixP(b,c,u),cd=MixP(c,d,u);
            Point e=MixP(ab,bc,u),f=MixP(bc,cd,u);
            return new Point[]{a,ab,e,MixP(e,f,u)};
        }
        static Point[] Outline(int sign,bool inner){
            if(inner){
                return sign<0?new Point[]{Orig(129,129),Orig(86,129),Orig(65,225),Orig(18,238)}
                             :new Point[]{Orig(129,129),Orig(174,129),Orig(194,227),Orig(238,235)};
            }
            Point a=Orig(77,55),b=Orig(99,1),c=Orig(149,-2),d=Orig(175,50);
            Point[] half=sign<0?Part(a,b,c,d,.5):Part(d,c,b,a,.5);
            if(sign<0)return new Point[]{half[3],half[2],half[1],half[0],Orig(53,113),Orig(47,183),Orig(10,221)};
            return new Point[]{half[3],half[2],half[1],half[0],Orig(199,97),Orig(205,176),Orig(245,218)};
        }
        static Point[] Wing(int s,bool inner,double time,double u,double f){
            double age=time-5.0;
            // The tip keeps moving after the root has turned upward.
            double curl=Smooth((age-.28)/.54);
            double tip=Smooth((age-.35)/.69);
            double lift=Math.Sin(Math.PI*Smooth((age-.06)/.72));
            double span=(80+9*Math.Sin(7*age+s*.24))*(1-.2*tip);
            double dy=11-14*curl,thin=inner?1:0;
            Point v=new Point(0,dy+thin*(4+4*lift));
            Point n=new Point(s*span*.34,dy+1.5+thin*(2.1+2*lift));
            Point m=new Point(s*span*.74,-39+thin*(15+4*lift)+47*tip+5*s*lift);
            Point e=new Point(s*span,-28-22*lift+62*tip+7*s*lift);
            var wing=Part(v,n,m,e,u);
            if(inner && u<1)wing[3]=Part(new Point(0,dy),new Point(s*span*.34,dy+1.5),
                new Point(s*span*.74,-39+47*tip+5*s*lift),e,u)[3];
            var target=Outline(s,inner);
            if(inner){
                for(int j=0;j<4;j++)wing[j]=MixP(wing[j],target[j],f);
                return wing;
            }
            var left=Part(wing[0],wing[1],wing[2],wing[3],.32);
            var right=Part(wing[3],wing[2],wing[1],wing[0],.68);
            var full=new Point[]{left[0],left[1],left[2],left[3],right[2],right[1],right[0]};
            for(int i=0;i<7;i++)full[i]=MixP(full[i],target[i],f);
            return full;
        }
        static Geometry Cloth(Point[] l,Point[] r,Point[] li,Point[] ri,double k){
            var path=new StreamGeometry();
            using(var d=path.Open()){
                d.BeginFigure(l[6],true,true);
                d.BezierTo(l[5],l[4],l[3],true,true);
                d.BezierTo(l[2],l[1],l[0],true,true);
                d.BezierTo(r[1],r[2],r[3],true,true);
                d.BezierTo(r[4],r[5],r[6],true,true);
                d.BezierTo(r[6]+(Orig(253,227)-Orig(245,218))*k,ri[3]+(Orig(249,237)-Orig(238,235))*k,ri[3],true,true);
                d.BezierTo(ri[2],ri[1],ri[0],true,true);
                d.BezierTo(li[1],li[2],li[3],true,true);
                d.BezierTo(li[3]+(Orig(7,241)-Orig(18,238))*k,l[6]+(Orig(2,231)-Orig(10,221))*k,l[6],true,true);
            }
            path.Freeze();return path;
        }
        static void DrawWingEdge(DrawingContext dc,Point[] w,double light,double weight){
            var g=new StreamGeometry();
            using(var d=g.Open()){
                d.BeginFigure(w[0],false,false);
                d.BezierTo(w[1],w[2],w[3],true,true);
                d.BezierTo(w[4],w[5],w[6],true,true);
            }
            g.Freeze();
            dc.PushOpacity(Unit(light));
            dc.DrawGeometry(null,new Pen(Art.B("E7F4FF"),weight),g);
            dc.DrawEllipse(Art.B("FFF7EA"),null,w[6],weight*1.25,weight*1.25);
            dc.Pop();
        }
        internal static void BloomCrest(DrawingContext dc,double time){
            dc.PushTransform(new TranslateTransform(434,227));
            double fly=Smooth((time-4.985)/.397);
            double turn=Smooth((time-5.365)/.62);
            double fold=Smooth((time-5.45)/.635);
            double settle=Smooth((time-5.875)/.24);
            double shine=Bell((time-5.268)/.135);
            var l=Wing(-1,false,time,fly,turn);
            var r=Wing(1,false,time,fly,turn);
            var li=Wing(-1,true,time,fly,turn);
            var ri=Wing(1,true,time,fly,turn);
            if(fly>0){
                var ls=new Point[]{l[0],l[2],l[4],l[6]};
                var rs=new Point[]{r[0],r[2],r[4],r[6]};
                for(int i=0;i<4;i++){
                    double fullness=Smooth((time-5.01)/.295);
                    li[i]=MixP(ls[i],li[i],fullness);
                    ri[i]=MixP(rs[i],ri[i],fullness);
                }
                var sheet=Cloth(l,r,li,ri,turn);
                var light=new LinearGradientBrush{StartPoint=new Point(.20,.18),EndPoint=new Point(.82,.89)};
                light.GradientStops.Add(new GradientStop(Art.C("FFF6DD"),0));
                light.GradientStops.Add(new GradientStop(Art.C("EFF8FF"),.2));
                light.GradientStops.Add(new GradientStop(Art.C("ABCFF9"),.46));
                light.GradientStops.Add(new GradientStop(Art.C("9CB9EB"),.69));
                light.GradientStops.Add(new GradientStop(Art.C("E1F6FF"),1));
                dc.PushOpacity(.60+.40*turn);
                dc.DrawGeometry(light,new Pen(Art.B("263B59"),1.2*58/256),sheet);
                dc.Pop();
                var sheen=new LinearGradientBrush{StartPoint=new Point(0,.24),EndPoint=new Point(1,.68)};
                double travel=1.68*Smooth((time-5.48)/.92)-.34;
                sheen.GradientStops.Add(new GradientStop(Art.C("00FFFFFF"),travel-.22));
                sheen.GradientStops.Add(new GradientStop(Art.C("FFFFFFFF"),travel));
                sheen.GradientStops.Add(new GradientStop(Art.C("00FFFFFF"),travel+.22));
                dc.DrawGeometry(sheen,null,sheet);
                // A narrow warm reflection runs from the fold to both moving tips.
                if(time<5.98){
                    double highlightProgress=Smooth((time-5.09)/.73);
                    var pearl=new LinearGradientBrush{StartPoint=new Point(0,.5),EndPoint=new Point(1,.5)};
                    for(int side=-1;side<=1;side+=2){
                        double x=.5+side*.59*highlightProgress;
                        pearl.GradientStops.Add(new GradientStop(Art.C("00FFF1CC"),x-.113));
                        pearl.GradientStops.Add(new GradientStop(Art.C("D9FFFAE9"),x));
                        pearl.GradientStops.Add(new GradientStop(Art.C("00FFF1CC"),x+.113));
                    }
                    dc.DrawGeometry(pearl,null,sheet);
                }
                dc.PushTransform(new ScaleTransform(58d/256,58d/256));
                dc.PushTransform(new TranslateTransform(-128,-128));
                if(turn>.83){
                    dc.PushOpacity(settle);
                    dc.DrawGeometry(Art.B("6D5477B3"),null,Bevel);
                    dc.DrawGeometry(Art.B("F9FEFF"),null,Rim);
                    dc.Pop();
                }
                double moonGrow=Smooth((time-5.705)/.449);
                if(moonGrow>0){
                    dc.PushTransform(new ScaleTransform(moonGrow,.3+.7*moonGrow,128,206));
                    dc.DrawGeometry(Art.B("D6E8FF"),null,Moon);
                    dc.Pop();
                }
                dc.Pop();dc.Pop();
                DrawWingEdge(dc,l,1.0-settle,1.03-.36*turn);
                DrawWingEdge(dc,r,1.0-settle,1.03-.36*turn);
                // A finer strand runs ahead and then recoils into the shoulder.
                if(time<5.96){
                    double ahead=Smooth((time-4.92)/.39);
                    for(int s=-1;s<=1;s+=2){
                        var tip=Wing(s,false,time-.045,ahead,fold);
                        for(int i=0;i<7;i++)tip[i].Y-=Math.Sin(i*.69)*8*(1.0-fold);
                        DrawWingEdge(dc,tip,.70*(1-Smooth((time-5.48)/.44)),.68);
                    }
                }
            }
            double born=Smooth((time-4.966)/.214),land=Smooth((time-5.12)/1.065);
            // Seat the light inside the mark in a single continuous movement.
            double scale=born*(6.796875+shine*1.24+1.37*Bell((time-5.95)/.093));
            if(scale>.02){
                dc.PushTransform(new TranslateTransform(0,9+8.21875*land));
                dc.PushTransform(new RotateTransform(90*(1.0-Smooth((time-5.06)/.921))));
                dc.PushTransform(new ScaleTransform(scale,scale));
                double shadow=Bell((time-5.665)/.119);
                dc.PushOpacity(.57*shadow);
                dc.DrawEllipse(Art.Halo("ED2E334F"),null,new Point(0,0),1.8,1.8);
                dc.Pop();
                dc.DrawGeometry(Art.B("FFF2D1"),null,diamond);
                dc.Pop();dc.Pop();dc.Pop();
            }
            dc.Pop();
        }
    }
}