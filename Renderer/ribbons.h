#include <array>
// Timed cubic splines in artwork space. R,G encode arrival, B distance and A transmission.
struct Spell {
    int w,h;
    std::vector<float> dist;
    std::vector<unsigned char> tex;
    Spell(int W,int H):w(W),h(H),dist(w*h,1e6),tex(w*h*4){}
    Pt last;
    double when=0,visibility=1;
    void start(double t,Pt p){last=p;when=t;}
    void arc(double finish,Pt b,Pt c,Pt d,float clear=1.f){
        Pt a=last;
        int n=int(std::max(120.,4.*(hypot(a.x-b.x,a.y-b.y)+hypot(b.x-c.x,b.y-c.y)+hypot(c.x-d.x,c.y-d.y))));
        for(int i=0;i<=n;i++){
            double u=i/double(n),v=1-u;
            auto bez=[&](float a,float b,float c,float d){return a*v*v*v+b*3*u*v*v+c*3*u*u*v+d*u*u*u;};
            double x=bez(a.x,b.x,c.x,d.x),y=bez(a.y,b.y,c.y,d.y);
            int k=int(65535.*((when*v+finish*u)/8.)+.5);
            for(int yy=std::max(0,int(y)-42);yy<std::min(h,int(y)+43);yy++)for(int xx=std::max(0,int(x)-42);xx<std::min(w,int(x)+43);xx++){
                float sx=xx+.5-x,sy=yy+.5-y,r=sx*sx+sy*sy;
                int idx=yy*w+xx;
                if(r>=dist[idx]||r>=42*42)continue;
                dist[idx]=r;
                tex[idx*4]=k>>8;tex[idx*4+1]=k&255;tex[idx*4+2]=int(sqrt(r)/42.*255.+.5);
                tex[idx*4+3]=int((clear*u+v*visibility)*255.+.5);
            }
        }
        last=d;when=finish;visibility=clear;
    }
};
static Spell wand(int w,int h){
    Spell l(w,h);
    l.start(2.10,{1191,188});
    l.arc(2.59,{1209,214},{1264,244},{1277,300},.93);
    l.arc(2.91,{1288,346},{1230,364},{1166,379},.12);
    l.arc(3.17,{1107,392},{1057,402},{1057,425},.96);
    l.arc(3.52,{1057,462},{1228,443},{1292,475});
    l.arc(3.78,{1368,513},{1297,554},{1191,585},.52);
    l.arc(4.14,{1048,625},{976,644},{958,674},.94);
    l.arc(4.53,{918,741},{1123,775},{1222,731},.74);
    l.arc(4.78,{1278,706},{1271,675},{1245,661},.05);
    return l;
}
static Spell train(int w,int h){
    Spell l(w,h);
    l.start(3.45,{1193,484});
    l.arc(3.84,{1087,493},{1032,610},{907,669});
    l.arc(4.13,{831,707},{756,706},{673,670},.93);
    l.arc(4.40,{603,639},{535,625},{497,671});
    l.arc(4.64,{455,727},{432,772},{348,718});
    l.arc(4.93,{279,672},{219,647},{159,668},.88);
    l.arc(5.29,{101,687},{81,778},{22,727});
    l.arc(5.60,{-14,694},{19,628},{61,645},.12);
    return l;
}
