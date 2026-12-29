// Deterministic light carried by the seams. All positions are in the painting's
// material coordinates. The vertex pass moves the needlework with the fabric.
#pragma once
#include <array>
#include <cmath>
#include <cstdint>
#include <vector>

class Silk {
    struct Arc {
        float first,last;
        Pt a,b,c,d;
        Pt at(float u) const {
            float v=1-u;
            return {v*v*v*a.x+3*v*v*u*b.x+3*v*u*u*c.x+u*u*u*d.x,
                    v*v*v*a.y+3*v*v*u*b.y+3*v*u*u*c.y+u*u*u*d.y};
        }
    };
    // The first curl rolls under the hand. The return stroke splits at the
    // pleats, then the near stream runs to the far end of the long train.
    static constexpr Arc arcs[]={
        {3.18f,3.55f,{1055,436},{1043,395},{1153,384},{1166,466}},
        {3.55f,3.94f,{1166,466},{1177,534},{1366,520},{1300,592}},
        {3.94f,4.41f,{1300,592},{1231,667},{979,602},{914,703}},
        {4.41f,4.81f,{914,703},{849,797},{659,598},{539,650}},
        {4.81f,5.18f,{539,650},{416,703},{449,788},{287,706}},
        {5.18f,5.64f,{287,706},{122,626},{93,615},{34,727}},
        {3.63f,4.15f,{1194,489},{1069,568},{1195,654},{1078,728}},
        {3.82f,4.48f,{1267,532},{1220,631},{1417,735},{1205,736}},
        {4.15f,4.77f,{1078,728},{996,783},{855,719},{751,732}},
        {4.48f,5.11f,{1205,736},{1007,715},{1144,813},{905,767}},
        {4.76f,5.49f,{758,734},{647,751},{480,798},{342,746}}
    };
    static float unit(float v){return std::clamp(v,0.f,1.f);}
    static float smooth(float t){t=unit(t);return t*t*(3-2*t);}
    static float bell(float x){return std::exp(-x*x);}
    static float noise(uint32_t i){
        i^=i>>16;i*=0x7feb352dU;i^=i>>15;i*=0x846ca68bU;i^=i>>16;
        return float(i>>8)*(1.f/16777216.f);
    }
    struct Grain {
        Pt at;
        float born,life,vx,vy,radius,angle,peak,energy;
        bool faceted;
    };
    std::vector<Grain> grains;
    using Pixel=std::array<unsigned char,4>;
    int width,height;
    std::vector<Pixel> field;

    // Red is the pinpoint, green a warm diffraction fringe, blue a cool tail,
    // alpha the bank of soft light that raises the underlying drawing.
    void stamp(Pt p,float r,float energy,int channel,float angle=0,float stretch=1){
        if(energy<.004f)return;
        const float radius=r*stretch*2.35f;
        int left=std::max(0,int(p.x-radius)),right=std::min(width-1,int(p.x+radius));
        int top=std::max(0,int(p.y-radius)),bottom=std::min(height-1,int(p.y+radius));
        float c=std::cos(angle)/r,s=std::sin(angle)/r;
        for(int y=top;y<=bottom;y++)for(int x=left;x<=right;x++){
            float dx=x+.5f-p.x,dy=y+.5f-p.y;
            float u=(dx*c+dy*s)/stretch,v=dy*c-dx*s,q=u*u+v*v;
            if(q>5.5f)continue;
            auto &k=field[y*width+x][channel];
            k+=int((255-k)*unit(energy*std::exp(-q))+.5f);
        }
    }
    // A few accents split into sparks. Flight is evaluated analytically, so
    // scrubbing and a continuous render produce identical positions.
    void blossom(float t,Pt center,float radius,unsigned id){
        if(t<-.19f||t>.88f)return;
        float apex=bell(t/.084f);
        glint(center,2.85f*radius,.88f*apex,.22f+1.3f*t);
        stamp(center,27*radius,.31f*apex,1);
        for(unsigned n=0;n<32;n++){
            unsigned seed=id*209+n*5;
            float age=t-.085f*noise(seed);
            if(age<0)continue;
            float a=6.2831853f*(n+noise(seed+1))/32.f;
            float u=age/(.47f+.31f*noise(seed+2));
            float energy=smooth(u/.16f)*(1-smooth((u-.24f)/.76f));
            float d=radius*(76+141*noise(seed+3))*age/(1+1.15f*age);
            Pt p={center.x+std::cos(a+.55f*age)*d-42*age*age,
                  center.y+(.71f*std::sin(a+.55f*age)-.67f)*d+89*age*age};
            if(n%7==1)glint(p,1.31f*radius,energy*bell((u-.34f)/.23f),a+.81f*u);
            else stamp(p,.86f+noise(seed+4)*.39f,.78f*energy,0);
            stamp(p,3.2f,.14f*energy,2);
        }
    }
    void glint(Pt p,float radius,float e,float angle){
        stamp(p,radius*5.4f,.22f*e,1);
        stamp(p,radius*2.55f,.42f*e,2);
        stamp(p,radius,1.8f*e,0);
        // Tapered crossed rays, unequal axes, with two shorter secondary facets.
        for(int i=0;i<4;i++){
            float main=i<2?1.f:.33f;
            float a=angle+1.57079633f*(i%2)+(i<2?0.f:.78539816f);
            float length=(i%2?8.f:5.6f)*main;
            stamp(p,.76f,.56f*e*main,0,a,1+length*radius);
            stamp(p,1.25f,.27f*e*main,1,a,1+length*radius*.35f);
        }
    }
public:
    Silk(int w,int h):width(w),height(h),field(w*h){
        // Emit along arc length, not once per video frame. Each point has a
        // fixed birth time, launch, turning facet and landing time.
        unsigned seq=0;
        for(auto &arc:arcs){
            float carry=0;
            bool main=&arc<arcs+6;
            Pt prev=arc.a;
            for(int i=1;i<=256;i++){
                float u=i/256.f;
                Pt p=arc.at(u);
                carry+=std::hypot(p.x-prev.x,p.y-prev.y);
                prev=p;
                if(carry<(main?2.08f:3.72f))continue;
                carry=0;
                unsigned k=(++seq)*19;
                float r=noise(k),f=noise(k+1),speed=noise(k+2);
                bool cut=noise(k+3)>(main?.905f:.93f);
                float spread=main?1.f:.57f;
                float birth=arc.first+(arc.last-arc.first)*u;
                float life=.39f+.62f*noise(k+4);
                grains.push_back({p,birth,life,(r-.56f)*147.f*spread,(-26.f-157.f*speed)*spread,
                    cut?1.07f+f*1.16f:.54f+.84f*f,r-.5f,.16f+.48f*noise(k+5),
                    (.46f+.54f*noise(k+6))*(main?1.f:.72f),cut});
            }
        }
    }
    const void *frame(float t){
        std::fill(field.begin(),field.end(),Pixel{});
        for(auto &arc:arcs){
            bool main=&arc<arcs+6;
            if(t<arc.first||t>arc.last+.63f)continue;
            float d=arc.last-arc.first;
            for(int i=0;i<320;i++){
                float u=i/320.f,birth=arc.first+u*d,age=t-birth;
                if(age<0||age>.63f)continue;
                Pt p=arc.at(u);
                float strength=(main?1.f:.58f)*smooth((birth-3.18f)/.13f)*
                    (1-smooth((birth-5.34f)/.30f))*smooth(age/.032f);
                float wave=std::sin(13*birth-6*age);
                float near=bell(age/.19f)*strength;
                stamp(p,1.05f,.49f*near,0);
                stamp(p,3.4f,.064f*near,2);
                if(i%5==0)stamp(p,24.f,.12f*bell((age-.13f)/.26f)*strength,3);
                p.y-=wave*(3+47*age);
                p.x+=7*std::cos(15*birth);
                stamp(p,.89f,.24f*strength*bell((age-.11f)/.18f),2);
            }
            if(main&&t>=arc.first&&t<arc.last){
                glint(arc.at((t-arc.first)/d),2.55f,smooth((t-3.18f)/.12f)*(1-smooth((t-5.33f)/.3f)),.43f*t);
            }
        }
        blossom(t-3.29f,{1055,436},.81f,1);
        blossom(t-4.16f,{1136,634},1.24f,2);
        blossom(t-4.83f,{518,655},1.18f,3);
        for(auto &g:grains){
            float age=t-g.born,u=age/g.life;
            if(u<0||u>1)continue;
            float wind=age*(1-.31f*u);
            Pt p={g.at.x+g.vx*wind+17*age*std::sin(8*age+g.angle*9),
                  g.at.y+g.vy*wind+115*age*age};
            float flare=bell((u-g.peak)/.123f);
            float energy=g.energy*smooth(u/.09f)*(1-smooth((u-.42f)/.58f));
            if(g.faceted)glint(p,g.radius*(.54f+.65f*flare),energy*(.18f+flare),g.angle+u*1.17f);
            else{
                stamp(p,g.radius,energy*(.32f+flare),0);
                stamp(p,g.radius*3.1f,energy*(.075f+.14f*flare),g.angle>0?2:1);
            }
        }
        return field.data();
    }
};
