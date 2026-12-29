#version 300 es
precision highp float;
uniform highp sampler2D art;
in vec2 sourcePoint;
in vec2 lighting;
out vec4 color;
const vec2 size=vec2(1456.,816.);
vec3 tap(vec2 c){return texture(art,c/size).rgb;}
vec3 reconstruct(vec2 p){
    // Separable four-tap Catmull-Rom. Central taps use bilinear texture filtering.
    vec2 m=floor(p-.5)+.5;
    vec2 f=p-m;
    vec2 w0=f*(-.5+f*(1.-.5*f));
    vec2 w1=1.+f*f*(-2.5+1.5*f);
    vec2 w2=f*(.5+f*(2.-1.5*f));
    vec2 w3=f*f*(-.5+.5*f);
    vec2 mid=w1+w2;
    vec2 center=m+w2/mid;
    vec2 lo=m-1.,hi=m+2.;
    vec3 a=tap(lo)*w0.x + tap(vec2(center.x,lo.y))*mid.x + tap(vec2(hi.x,lo.y))*w3.x;
    vec3 b=tap(vec2(lo.x,center.y))*w0.x + tap(center)*mid.x + tap(vec2(hi.x,center.y))*w3.x;
    vec3 c=tap(vec2(lo.x,hi.y))*w0.x + tap(vec2(center.x,hi.y))*mid.x + tap(hi)*w3.x;
    return clamp(a*w0.y+b*mid.y+c*w3.y,0.,1.);
}
uniform float phase;
uniform highp sampler2D cues;
float sq(float x){return x*x;}
float bell(float x){return exp(-x*x);}
float fog(vec2 p){return exp(-dot(p,p));}
float hash(vec2 p){vec3 a=fract(p.xyx*vec3(.123,.107,.131));a+=dot(a,a.zyx+34.51);return fract((a.x+a.y)*a.z);}
const vec3 ice=vec3(.70,.824,1.);
const vec3 pearl=vec3(.889,.932,1.);
float spark(vec2 v,float scale){
    v/=scale;
    vec2 w=abs(v);
    return .29*fog(v/15.)+.25*fog(v/4.)+.80*fog(v/1.65)
         +.49*exp(-w.x/11.-w.y*(1.35+.28*w.x))+.67*exp(-w.y/17.-w.x*(1.1+.28*w.y));
}
// A cell owns one point. Its halo must reach zero with zero slope at the
// boundary before the fragment switches to the neighbouring point's seed.
float softCell(vec2 uv){
    vec2 fade=smoothstep(vec2(.32),vec2(.5),abs(fract(uv)-.5));
    return (1.-fade.x)*(1.-fade.y);
}
float stars(vec2 p,float t,float cell,float key){
    vec2 q=(p+vec2(t*3.,t*7.5)+key)/cell;
    vec2 z=floor(q);
    float s=hash(z);
    vec2 v=(fract(q)-.16-.68*vec2(hash(z+14.),hash(z+27.)))*cell;
    v+=vec2(3.8*cos(t+s*57.),3.*sin(t*.8+s*29.));
    float k=.5+.5*sin(7.*s+t*(1.25+2.*s)+key);
    float a=(.58*fog(v/(.55+.65*s))+.13*fog(v/3.6));
    return a*(.14+.86*k*k)*smoothstep(.14,.67,s)*softCell(q);
}
uniform highp sampler2D coil;
uniform highp sampler2D trainMap;
uniform highp sampler2D desktop;
uniform highp sampler2D lettering;
uniform float elapsedSec;
uniform float speechSec;
uniform vec2 cueStart, cueFade, cueStyle;
const vec3 opal=vec3(.84,.915,1.);
const vec3 silk=vec3(.65,.80,1.);
float lancet(vec2 v,float rad,float tilt){
    float s=sin(tilt),c=cos(tilt);
    vec2 p=mat2(c,-s,s,c)*v/rad;
    vec2 b=abs(p);
    vec2 q=abs(vec2(p.x-p.y,p.x+p.y))*.70710678;
    float longray=exp(-b.x*(1.22+.18*b.y)-b.y*.122)+exp(-b.y*(1.4+.23*b.x)-b.x*.173);
    float shortRay=exp(-q.x*1.7-q.y*.35)+exp(-q.y*1.7-q.x*.35);
    return .83*longray+.33*shortRay+.66*fog(p*.46)+.29*fog(p*.12)+.09*fog(p*.038);
}
float flare(vec2 p,vec2 aim,float t,float k,float duration,float sz,float twist){
    float a=bell((t-k)/duration);
    if(a<.001)return 0.;
    vec2 v=p-aim;
    return a*lancet(v,sz*(.55+.45*a),twist+(t-k)*.75);
}
float timing(vec4 z){return dot(z.rg,vec2(256.,1.))*8./257.;}
vec3 threadlight(highp sampler2D map,vec2 p,float T,float ratio){
    vec4 z=texture(map,p/size);
    float delta=T-timing(z);
    if(z.a<.002||delta<-.28||delta>1.35)return vec3(0.);
    float r=z.b*42.;
    float power=z.a*smoothstep(-.044,.052,delta);
    float point=bell(delta/.014);
    float mantle=bell(delta/.073);
    float edge=bell(r/1.12)*bell((delta-.08)/.168)*.66;
    float bow=.24*bell(r/4.7)*bell((delta-.06)/.19)+.135*bell(r/15.6)*bell((delta-.065)/.28);
    float flick=pow(.5+.5*cos(timing(z)*34.+T*3.7),2.);
    vec3 stroke=opal*power*(edge*(.63+.64*flick)+bow);
    stroke+=silk*z.a*(.37*mantle*bell(r/9.)+.15*mantle*bell(r/21.6)+point*bell(r/3.7));
    // The dust is clipped to the moving silk trail. Each glint blooms and recedes only once.
    for(int layer=0;layer<2;layer++){
        float cell=layer==0?13.:23.;
        vec2 coord=p+vec2(T*2.65,T*10.7)+float(layer)*104.6;
        vec2 cellId=floor(coord/cell);
        float chance=hash(cellId+54.);
        vec2 o=cell*(fract(coord/cell)-.18-.64*vec2(hash(cellId+17.),hash(cellId+28.)));
        vec4 track=texture(map,(p-o)/size);
        float t0=T-timing(track);
        float dist=track.b*42.;
        float hot=bell((t0-.024-.64*chance)/(.092+.135*chance))*track.a;
        float gl=bell(dist/(layer==0?12.5:23.8))*hot;
        float ray=layer==0?fog(o/(.62+chance*.64))+.12*fog(o/3.4):.76*lancet(o,.38+.19*chance,chance*.46-.25);
        stroke+=pearl*gl*ray*1.27*softCell(coord/cell);
    }
    return ratio*stroke;
}
vec3 enchanten(vec2 p,float T,float l,float line,float bloom,float down,float train){
    vec3 fx=vec3(0.);
    if(T>=1.96&&T<6.99){
        fx+=threadlight(coil,p,T,mix(.89,.24,smoothstep(3.14,3.71,T)));
        fx+=threadlight(trainMap,p,T,.32);
    }
    // Off-axis glints at painted intersections and the headdress.
    float f=flare(p,vec2(1191.,188.),T,2.14,.19,1.61,.17)
       +flare(p,vec2(1107.,178.),T,2.55,.135,.83,-.16)
       +flare(p,vec2(1190.,248.),T,2.81,.141,1.12,-.24)
       +flare(p,vec2(1123.,333.),T,3.04,.158,1.04,.09)
       +flare(p,vec2(1284.,391.),T,3.23,.161,1.41,.18)
       +flare(p,vec2(1117.,426.),T,3.34,.15,1.36,-.15)
       +flare(p,vec2(1236.,477.),T,3.61,.168,1.68,.15)
       +flare(p,vec2(1012.,468.),T,3.74,.133,1.05,-.20)
       +flare(p,vec2(950.,587.),T,3.97,.16,1.49,-.1)
       +flare(p,vec2(1161.,542.),T,4.16,.17,1.27,.22)
       +flare(p,vec2(1117.,208.),T,4.28,.16,1.21,-.18)
       +flare(p,vec2(773.,692.),T,4.26,.15,.98,.13)
       +flare(p,vec2(538.,651.),T,4.43,.16,1.58,.13)
       +flare(p,vec2(1251.,395.),T,4.73,.166,1.04,-.17)
       +flare(p,vec2(956.,751.),T,4.62,.175,1.4,.21)
       +flare(p,vec2(232.,670.),T,4.87,.139,1.46,.14)
       +flare(p,vec2(1142.,667.),T,4.99,.184,1.1,-.17)
       +flare(p,vec2(74.,744.),T,5.23,.174,1.15,-.1)
       +flare(p,vec2(603.,746.),T,5.38,.156,1.22,.18)
       +flare(p,vec2(1289.,437.),T,5.76,.145,.83,.16)
       +flare(p,vec2(293.,753.),T,5.91,.205,1.19,-.18)
       +flare(p,vec2(949.,586.),T,6.21,.22,.88,-.11)
       +flare(p,vec2(1191.,188.),T,6.78,.204,1.00,.08)
       +flare(p,vec2(1159.,490.),T,7.35,.225,.87,-.27)
       +flare(p,vec2(1124.,432.),T,7.98,.23,.76,.12)
       +flare(p,vec2(538.,653.),T,8.27,.238,.82,-.03);
    fx+=opal*f*.97*(1.-.87*smoothstep(562.,637.,p.y)*smoothstep(3.64,4.03,T)*(1.-smoothstep(5.77,6.22,T)));
    // Specular wave runs through actual fibres twice with a small trailing shimmer.
    float transit=3.84+down*1.11+train*1.10+.065*sin(p.x*.039+p.y*.048)+.17*sin(p.y*.011);
    float streak=bell((T-transit)/.136)+.42*bell((T-transit-.29)/.083);
    float shade=smoothstep(490.,565.,p.y)+fog((p-vec2(1184.,314.))/vec2(108.,165.));
    fx+=silk*streak*shade*(.22*line+.083*bloom+.105*l);
    float flash=bell((T-5.18)/1.18);
    vec2 dustCell=floor(p/18.);
    float v=hash(dustCell+5.3);
    vec2 star=(dustCell+.18+vec2(hash(dustCell+9.6),hash(dustCell+21.))*.64)*18.;
    vec2 disp=p-star;
    float bright=tap(star).g;
    float hit=bell((T-transit-v*.93)/.127)*smoothstep(.065,.42,bright)*flash;
    fx+=pearl*hit*shade*(.74*lancet(disp,.36+.41*v,.41*v-.16))*softCell(p/18.);
    // Directional silver bounce as the outer strands catch moonlight after the dress settles.
    float under=bell((T-6.92)/1.46);
    vec2 lock=p-vec2(1219.,322.);
    float strand=fog((lock-vec2(.366*lock.y,0.))/vec2(39.,147.));
    float h=lock.y+.61*lock.x-143.*(T-6.71);
    float fletch=bell(h/23.)+.43*bell((h+47.)/11.);
    float fan=smoothstep(484.,640.,p.y)*smoothstep(75.,360.,p.x);
    float sweep=bell((p.x+.89*p.y-1790.+486.*(T-6.04))/66.);
    float painted=.37*l+.56*line+.17*bloom;
    fx+=opal*under*painted*(.81*strand*fletch+.36*fan*sweep);
    fx+=pearl*(flare(p,vec2(1206.,276.),T,6.34,.149,.94,-.22)+
        flare(p,vec2(1261.,372.),T,7.22,.179,1.19,.22)+
        flare(p,vec2(972.,734.),T,6.41,.15,1.04,.14)+
        flare(p,vec2(759.,693.),T,6.91,.216,.88,.17)+
        flare(p,vec2(180.,666.),T,7.96,.24,.84,-.11));
    return 1.-exp(-fx*1.37);
}
// @moonlight

const vec3 dawn=vec3(1.,.781,.552);
const vec3 airglow=vec3(.394,.674,1.);
float vapor(vec2 p){
    vec2 i=floor(p),u=fract(p);
    u=u*u*(3.-2.*u);
    return mix(mix(hash(i),hash(i+vec2(1.,0.)),u.x),
               mix(hash(i+vec2(0.,1.)),hash(i+1.),u.x),u.y);
}
// Veils of moonlight. The brightest thread rises through a much broader
// translucent fold; its tail lags and changes curvature as the wind turns.
const vec3 ivory=vec3(1.,.902,.754);
const vec3 periwinkle=vec3(.576,.587,.94);
float veilNoise(vec2 p){
    mat2 turn=mat2(.82,-.57,.57,.82);
    float a=vapor(p);
    p=turn*p*2.13+vec2(7.,44.);
    a+=.44*vapor(p);p=turn*p*2.21;
    return (a+.19*vapor(p))*.6135;
}
float flightY(float u){
    float v=1.-u;
    return 403.*v*v*v+3.*523.*v*v*u+3.*40.*u*u*v+31.*u*u*u;
}
float sailCurve(float u,float t){
    float v=clamp(u,0.,1.);
    return 31.+.79*(flightY(v)-31.)+12.*sin(6.4*v-2.8*t)*sin(3.14159*v);
}
vec3 veilOfNight(vec2 p,float T){
    if(T<=0.||T>=6.36)return vec3(0.);
    float open=pulse(.018,.49,3.5,6.36,T);
    vec2 q=p-vec2(878.,303.);
    float shroud=fog(q/vec2(538.,369.));
    vec2 wind=vec2(p.x+29.*T,p.y-7.*T-.28*p.x);
    float tone=veilNoise(wind*vec2(.0029,.0061)+vec2(5.,4.));
    float haze=veilNoise(wind*vec2(.0022,.0056)+vec2(11.-.044*T,7.*tone));
    float field=smoothstep(.19,.79,.62*haze+.38*tone);
    float depth=bell((p.y-395.+.34*(p.x-720.)-90.*tone)/204.);
    vec3 night=mix(vec3(.105,.13,.247),vec3(.203,.137,.244),tone);
    vec3 sky=night*(.068+.61*field*depth)*shroud;
    sky+=frost*.038*field*bell((q.y+134.+93.*sin(q.x*.006+T*.5))/172.)*shroud;
    sky+=driftField(p,T*.6,83.,71.,.6)*(.47+field)*shroud;
    sky+=mix(lilac,ivory,field)*stars(p,T*.31,27.,753.)*.44*field*depth;
    sky+=ice*.036*bell((p.y-759.+42.*tone)/36.)*bell((p.x-1000.)/413.)*smoothstep(.67,2.,T);
    return sky*open;
}
// A narrow travelling highlight, with one fine secondary strand that
// catches the light only as the silk twists. Width integrates over one
// physical pixel so subpixel motion cannot turn into binary on/off steps.
float silkLine(float d,float radius,float pixel){
    float aa=max(.62*pixel,.18);
    return smoothstep(-aa,aa,radius-d)-smoothstep(-aa,aa,-radius-d);
}
vec3 firstSilk(vec2 p,float T,float px){
    if(T<=.01||T>=2.6)return vec3(0.);
    float h=clamp(T/1.18,0.,1.);
    float progress=.084+.916*(.64*h+.36*h*h*(3.-2.*h));
    const float x0=426.,span=778.;
    float u=(p.x-x0)/span;
    float fall=progress-u;
    float life=pulse(.018,.38,1.15,1.55,T);
    vec2 tip=vec2(x0+span*progress,sailCurve(progress,T));
    vec3 accent=mix(pearl,ivory,.41+.18*sin(T*7.));
    vec2 q=p-tip;
    float glint=.45+bell((T-.703)/.103)*.54;
    vec3 light=accent*life*glint*(lancet(q,.86,-.25+T*.68)+.081*fog(q/15.));
    light+=ice*life*.049*fog(q/vec2(32.,15.));
    if(u<-.012||u>1.028||fall<-.045||fall>.71)return light;
    float w=clamp(u,0.,1.);
    float root=smoothstep(.012,.16,w)*(1.-smoothstep(.982,1.008,w));
    float age=smoothstep(0.,.26,fall);
    float tail=pulse(.025,.24,1.075,1.59,T)*root*bell(fall/.242)*smoothstep(-.008,.014,fall);
    float slope=(sailCurve(w+.002,T)-sailCurve(w-.002,T))/(.004*span);
    float d=(p.y-sailCurve(w,T))*inversesqrt(1.+slope*slope);
    float curl=sin(7.67*w-2.15*T+.51);
    float drift=sin(3.2*w+2.21*T);
    float spread=(3.1+12.8*age)*smoothstep(.0,.092,fall);
    float twist=d-spread*curl;
    float bend=d+spread*(.59*drift+.18);
    float glow=.16+.84*sq(.5+.5*cos(26.*w-4.6*T+.42*drift));
    float catchLight=.20+.80*sq(.5+.5*sin(19.*w-2.8*T));
    float taper=1.-.63*smoothstep(.06,.39,fall);
    float core=silkLine(d,.37*taper,px);
    float tint=.72+.28*bell((T-.705)/.18);
    float silky=core*(.42+.42*glow)*tint+.055*bell(d/1.53)+.012*bell(d/5.9);
    float partner=(.23+.36*catchLight)*silkLine(twist,.255*taper,px);
    float returnLight=.19*silkLine(bend,.23*taper,px)*glow;
    float caught=smoothstep(.018,.11,fall);
    light+=tail*(mix(ice,pearl,.76)*silky+lilac*caught*(partner+returnLight));
    light+=root*age*life*bell(fall/.238)*bell(d/13.)*
        (.34*ivory*stars(p+vec2(-T*14.,T*7.),T*.68,18.,379.)+.61*driftField(p,.74*T,27.,107.,.28));
    return light;
}
// Silver motes close radially around the pin, with a brief inward twist.
// No regular dotted rows or travelling bars pass across the figure.
vec3 fallingStars(vec2 p,float T){
    if(T<1.05||T>4.85)return vec3(0.);
    vec2 q=p-vec2(1191.,188.);
    float r=length(q);
    float focus=pulse(1.05,1.62,2.18,2.86,T);
    float pull=smoothstep(1.21,2.24,T);
    float theta=.74*pull+.00083*r;
    vec2 v=mat2(cos(theta),-sin(theta),sin(theta),cos(theta))*q;
    float mag=1.+pull*.87;
    float under=1.-smoothstep(64.,291.,r);
    float hollow=smoothstep(.25,1.33,length((p-vec2(1117.,244.))/vec2(36.,38.)));
    vec3 pinch=driftField(v*mag,T*.46,41.,804.,.48)+.48*driftField(v*mag,T*.63,26.,67.,.27);
    vec3 c=pinch*focus*under*hollow;
    float light=bell((r-232.+pull*232.)/53.);
    c+=pinch*focus*light*1.26*hollow;
    float y=177.+193.*(T-2.12);
    vec2 d=p-vec2(1154.+.23*(p.y-188.),y);
    float ripple=bell(d.y/127.)*bell(d.x/112.)*pulse(2.07,2.51,3.63,4.82,T);
    c+=ripple*hollow*(.87*driftField(p+vec2(8.*T,-22.*T),T*.7,26.,81.,.42)+
               .39*ivory*stars(p,T*1.4,15.,941.));
    return c;
}
// Thin translucent glazes along existing material-space filaments.
vec3 brushwork(vec2 p,float T,float l,float env,float line,float arrival,float at,float ink){
    if(T<2.02||T>5.45)return vec3(0.);
    float t=T-arrival-.49;
    float interior=T-at;
    float uneven=.054*sin(p.x*.051+p.y*.017)+.037*cos(p.y*.068);
    float wash=smoothstep(-.22,.21,t+uneven)*(1.-smoothstep(.22,.79,t));
    float edge=bell((interior+uneven-.06)/.17)*ink;
    float fabric=(.63*l+.24*line+.29*env);
    return (pearl*wash*.27+mix(lilac,ivory,.45)*edge*.37)*fabric;
}

uniform highp sampler2D edges;
uniform vec2 screenSize;
uniform vec2 typeOrigin;
vec4 readEdge(int index){return texelFetch(edges,ivec2(index&1023,index>>10),0);}
float materialInk(vec2 p,float T,float pixel){
    if(T<2.||T>10.32||p.x<977.||p.y<155.||p.x>1365.||p.y>530.)return 0.;
    ivec2 cell=ivec2(p*.125);
    vec2 header=readEdge(cell.y*182+cell.x).xy;
    float hi=0.;
    for(int i=0;i<int(header.y);i++){
        int n=int(header.x)+i*2;
        vec4 line=readEdge(n),info=readEdge(n+1);
        vec2 ab=line.zw-line.xy;
        float u=clamp(dot(p-line.xy,ab)/max(dot(ab,ab),.000001),0.,1.);
        float d=length(p-line.xy-u*ab);
        float radius=mix(info.x,info.y,u);
        float a=.57*pixel;
        float alpha=smoothstep(-a,a,radius-d)-smoothstep(-a,a,-radius-d);
        float on=smoothstep(info.w-.07,info.w+.23,T);
        hi=max(hi,info.z*alpha*on);
    }
    return hi*(1.-smoothstep(8.91,10.32,T));
}
vec3 painted(vec2 p,float pixel){
    vec3 c=reconstruct(p);
    if(pixel>1.12){
        vec2 d=vec2(.245*pixel,.245*pixel);
        vec3 aa=.25*(tap(p+d)+tap(p-d)+tap(p+vec2(d.x,-d.y))+tap(p+vec2(-d.x,d.y)));
        return mix(c,aa,smoothstep(1.12,1.85,pixel));
    }
    vec2 d=vec2(1.09,0.);
    vec3 low=.25*(tap(p+d)+tap(p-d)+tap(p+d.yx)+tap(p-d.yx));
    vec3 hi=c-low;
    float support=smoothstep(.021,.29,c.g+.3*low.g);
    float slope=smoothstep(.013,.15,abs(hi.g));
    float amt=(.32+.31*slope)*support*(1.-smoothstep(8.86,10.57,elapsedSec));
    return clamp(c+clamp(hi*amt,vec3(-.079),vec3(.134)),0.,1.);
}
// The crest has its own moving paths. No resampling of glyph coverage.
float glimmer(vec2 q,float span){
    vec2 p=abs(q)/span;
    return .145*fog(p/2.6)+.326*fog(p/.94)+.76*(1.-smoothstep(.75,1.06,sqrt(p.x)+sqrt(p.y)))+
           .38*fog(p/vec2(3.5,.091));
}
// Moonlit tide. Scenewide units are design pixels, 1456 x 816. Time is
// absolute (60 frames/sec); velocities and the flight endpoint stay frame invariant.
const vec2 shore=vec2(398.,786.);
const float strike=4.065;
const float halfTurn=3.14159265359;

float seedT(float i){return fract(52.982*fract(i*.06711056+.2127));}
float capillary(float d,float r){
    return bell(d/r)+.18*bell(d/(3.8*r));
}
// The penumbra remains stationary. A few luminous filaments travel *in* the
// existing crescent, following its changing thickness down to the inner horn.
vec3 laceMoon(vec3 ink,vec2 p,float T){
    if(T<1.43||T>6.26||p.x<1190.||p.y>506.)return ink;
    vec2 d=p-vec2(1161.4,286.7);
    float a=atan(d.y,d.x);
    float r=length(d);
    float u=dot(normalize(d+vec2(.0001)),vec2(4.35,23.1));
    float inner=sqrt(237.6*237.6-551.+u*u)-u;
    float width=259.-inner;
    float curtain=pulse(-1.24,-.74,.736,.954,a)*pulse(1.43,2.26,5.31,6.26,T);
    curtain*=smoothstep(4.,14.,width)*smoothstep(inner,inner+2.4,r)*(1.-smoothstep(257.,259.5,r));
    if(curtain<.0001)return ink;
    float turn=(T-1.91)*.725-1.19;
    float glow=bell((a-turn)/.46)+.64*bell((a-turn+1.33)/.60);
    float phi=a*5.95-2.78*T;
    float inkLine=0.;
    float shade=0.;
    for(int i=0;i<5;i++){
        float f=float(i);
        float loc=.47+.224*sin(phi+.41*f)+.091*sin(1.86*phi+T+.19*f)+.042*(f-2.);
        float rad=inner+width*loc;
        float h=(r-rad);
        float shine=.43+.57*sq(cos(3.3*a-1.54*T+f*.46));
        inkLine+=capillary(h,.68)*shine;
        shade+=bell((h-1.9)/2.9);
    }
    float crestline=bell((a-turn)/.071);
    float flarePoint=inner+width*(.47+.224*sin(phi+.82)+.091*sin(1.86*phi+T+.38));
    vec3 light=pearl*(.12*inkLine+.032*glow)+silver*.55*crestline*capillary(r-flarePoint,1.23);
    return ink+curtain*(light*(.54+.67*glow)-.032*shade*ice);
}

// A single running light. The line has a horizontal tangent on both sides
// of the waterline. Time derivatives match at the join, with no launch impulse.
vec2 sweepPos(float u, bool after){
    float z=1.-u;
    vec2 a=after?shore:vec2(779.,698.);
    vec2 b=after?vec2(205.,786.):vec2(555.,595.);
    vec2 c=after?vec2(118.,407.):vec2(503.,786.);
    vec2 d=after?vec2(434.,236.):shore;
    return a*(z*z*z)+b*(3.*u*z*z)+c*(3.*u*u*z)+d*(u*u*u);
}
vec2 tangentT(float u,bool after){
    float z=1.-u;
    vec2 b=after?vec2(-193.,0.):vec2(-224.,-103.);
    vec2 c=after?vec2(-87.,-379.):vec2(-52.,191.);
    vec2 d=after?vec2(316.,-171.):vec2(-105.,0.);
    return 3.*(z*z*b+2.*u*z*c+u*u*d);
}
float paramT(vec2 p,bool after){
    float u=clamp(after?.05+(.92*(786.-p.y)/550.):(779.-p.x)/381.,0.,1.);
    for(int j=0;j<5;j++){
        vec2 dd=p-sweepPos(u,after);
        vec2 tangent=tangentT(u,after);
        u=clamp(u+dot(tangent,dd)/max(1.,dot(tangent,tangent)),0.,1.);
    }
    return u;
}
float currentU(float T){
    float s=clamp((T-3.535)/.53,0.,1.);
    float t=clamp((T-strike)/1.025,0.,1.);
    // Incoming speed at shore = 315*.68/.53. Match it in x and ease to rest.
    const float slope=315.*.68*1.025/(.53*579.);
    return s*(1.32-.32*s)-1.+t*(slope+t*((3.-2.*slope)+(slope-2.)*t));
}
vec3 strand(vec2 p,float T,float head,bool after){
    if(after&&(T<strike||p.y<158.||p.x>567.||p.x<87.))return vec3(0.);
    if(!after&&(p.x<344.||p.x>859.||p.y<552.||T>4.87))return vec3(0.);
    float u=paramT(p,after);
    vec2 delta=p-sweepPos(u,after);
    vec2 dir=normalize(tangentT(u,after));
    float d=dot(delta,vec2(dir.y,-dir.x));
    float over=dot(delta,dir);
    float s=u-(after?0.:1.);
    float lag=head-s;
    float tail=bell(lag/(after?.422:.617));
    float write=smoothstep(-.003,.025,lag);
    float hide=1.-smoothstep(.3,2.,abs(over));
    float draw=hide*tail*write*pulse(3.53,3.75,5.025,5.68,T);
    if(!after)draw*=smoothstep(.01,.27,u)*(1.-smoothstep(4.23,4.78,T));
    if(draw<.0001)return vec3(0.);
    float phase=sin(halfTurn*u);
    float curl=phase*sin(5.12*u-.89*T+.46);
    float lagging=smoothstep(.0,.41,lag);
    float span=curl*lagging*(after?23.:15.);
    float ridge=capillary(d,.83);
    float fil=capillary(d-span,.77)*.28+capillary(d+.54*span,.75)*.23;
    float grain=.85+.15*sin(31.*u-5.4*T);
    float lit=after?smoothstep(.12,.64,u):.0;
    vec3 dye=mix(ice,silver,.41+.58*lit);
    vec3 line=dye*((.42+.27*lit)*ridge+.073*bell(d/6.1)+.018*bell(d/16.));
    line+=frost*(fil*phase*grain+.043*bell((d-.24*span)/6.)*phase);
    // A few tiny motes loosen from the fine thread and dissolve in place.
    line+=driftField(p,T*.41,21.,321.,.41)*bell(d/27.)*(.39+.52*lit);
    return line*draw;
}
vec3 inkLight(vec2 p,float T){
    if(T<3.535||T>5.70||p.y<123.||p.x>905.)return vec3(0.);
    float h=currentU(T);
    // Fine light gathers along the seam. No bead or fixed star at the leading edge.
    return .54*(strand(p,T,h,true)+strand(p,T,h,false));
}

// No vertical impulse, no flying particles. Broadening ripples stay on the
// plane; only the highlights move across the existing folds.
vec3 quietWater(vec2 p,float t){
    vec2 q=p-shore;
    if(t<-.57||t>2.11||q.y< -126.||p.x>1310.)return vec3(0.);
    float x=q.x,y=q.y;
    float a=abs(x);
    float dt=max(t,0.);
    float wave=.82*sin(.065*x-2.47*t)+.39*sin(.164*x+3.91*t)+.23*cos(.205*x-t);
    float water=pulse(-.57,-.072,.68,1.72,t);
    float edge=bell(x/244.);
    float localGlow=bell(x/77.);
    float skim=bell((t-.025)/.24);
    float grain=.55+.29*sin(.049*x+2.23*t)+.16*cos(.226*x+1.13*t);
    float reflection=bell((y-wave)/1.01)+.185*bell((y-wave)/3.69)+.065*bell(y/14.);
    vec3 line=ice*water*(edge*.152*grain+.34*localGlow*skim)*reflection;
    float room=pulse(-.7,.5,19.,30.,y);
    float under=bell((x+6.*cos(.94*y-2.*t))/(21.+.86*max(0.,y)));
    float striae=.5+.5*cos(1.71*y+1.3*t-.26*wave);
    line+=pearl*room*water*under*grain*(.042+.48*sq(striae));
    line+=pearl*skim*(.12*fog(q/vec2(81.,6.6))+.051*fog(q/vec2(113.,22.)));
    if(t<=0.)return line;
    for(int i=0;i<3;i++){
        float k=float(i);
        float age=max(0.,dt-.13*k);
        float radius=492.*age/(1.+.74*age);
        float fade=pulse(.0,.124,.25,1.32,age)/(1.+.53*k);
        float h=y-.58*wave+.78*sin(.038*x+1.77*k-2.31*t)+.024*radius;
        float d=(length(vec2(x,h*9.8))-radius)*(.103+.18*smoothstep(.82,.993,a/(radius+1.)));
        float glint=.34+.66*sq(cos(.020*x+.78*k+.43*h-2.59*t));
        line+=mix(ice,silver,.23+.47*glint)*fade*glint*(.51*capillary(d,.84)+.069*bell(d/4.2));
    }
    // A low bank of pearl reflections, fading irregularly into the train.
    float pass=dt-.00131*a;
    float amount=pulse(.034,.383,.704,1.57,pass)*(1.-smoothstep(.85,2.1,t));
    float window=pulse(2.,96.,829.,1189.,p.x);
    if(amount*window<.001)return line;
    float swell=bell((pass-.465)/.51);
    for(int j=0;j<7;j++){
        float n=float(j);
        float z=n/6.;
        float phase=.0164*x-2.43*t+1.895*z+.28*sin(.021*x+1.08*t);
        float crest=sin(phase)+.42*sin(1.53*phase-z*1.791+.933);
        float h=-3.-z*(31.+12.*swell)+(.54+.62*z)*(13.+6.*swell)*crest+wave*1.12;
        float u=(x+(17.+z*7.)*t+8.*sin(.018*x-t+.4*n))/(4.81+seedT(n+1.937)*2.7);
        float k=hash(vec2(floor(u),n)+.214);
        float r=hash(vec2(floor(u),n)+5.7);
        float d=y-h+.88*(r-.5);
        float thickness=.69+.54*k;
        float roundness=bell((fract(u)-.5-.35*(r-.5))*5.7/thickness);
        float facing=.48+.52*sq(sin(.015*x-2.83*t+5.32*z));
        float mask=1.-smoothstep(.35,.5,abs(fract(u)-.5));
        float dots=roundness*mask*bell(d/thickness)*(.15+.775*k);
        float haze=.081*capillary(d,.76)+.025*bell(d/3.64);
        line+=mix(frost,silver,facing*.79)*window*amount*facing*(.18*dots+.64*haze);
    }
    return line;
}
vec3 tideScene(vec3 original,vec2 p,float T){
    vec3 c=laceMoon(original,p,T);
    if(T<=3.39||T>=6.23)return c;
    vec3 l=inkLight(p,T);
    vec3 w=quietWater(p,T-strike)*pulse(1.,42.,1340.,1444.,p.x)*(1.-smoothstep(803.,815.9,p.y));
    return c+w*(1.-.86*min(c,vec3(1.)))+l*(1.-.34*min(c,vec3(1.)));
}

// Decorative hairlines follow the tips' recoil and settle into a quiet bow.
vec3 crestAir(vec2 c,float t,float px){
    float s=c.x<0.?-1.:1.;
    float x=abs(c.x);
    float u=(x-39.)/134.;
    float g=clamp(u,0.,1.);
    float d=c.y+82.;
    float chase=smoothstep(5.26,6.17,t);
    float breath=bell((t-5.71)/.32);
    float bow=sin(g*3.141593)*(2.9+(14.+7.*s)*breath);
    float y=d+bow;
    float end=smoothstep(.0,.086,g)*(1.-smoothstep(.56,1.,g));
    float wake=smoothstep(-.009,.13,chase-u);
    float line=bell(y/max(.48,px*.62))*(.76-.35*g);
    float curl=bell((y-.67*bow*breath-2.*sin(3.141593*g))/max(.52,px*.61));
    vec3 c1=mix(ice,ivory,g)*end*wake*(line+curl*(.24+.16*breath));
    float tip=sin(3.14159*chase);
    vec2 v=vec2(x-39.-134.*chase,d+sin(3.141593*chase)*(2.9+(14.+7.*s)*breath));
    c1+=pearl*tip*glimmer(v,2.93);
    c1+=ivory*bell((t-5.52)/.24)*stars(c+vec2(0.,24.*t),t*.56,13.,259.)*end*bell(y/19.);
    float w=pulse(5.15,5.37,5.76,6.15,t);
    float fogging=fog((c-vec2(0.,-96.))/vec2(78.,26.));
    float up=t-5.39;
    vec2 dust=c+vec2(-s*14.,35.)*up;
    c1+=w*fogging*(.088*lilac+.53*driftField(dust,t*.71,14.,197.,.14)+.8*ivory*stars(dust,t*.41,7.,27.));
    return c1*smoothstep(5.26,5.48,t);
}

vec3 finishShot(vec2 p,vec3 base,vec3 stage,float t){
    if(t<4.92||t>=9.6)return stage;
    vec2 screen=gl_FragCoord.xy;
    vec2 uv=screen/screenSize;
    vec2 c=screen*1456./screenSize.x-vec2(434.,314.+.5*(screenSize.y*1456./screenSize.x-816.));
    if(abs(c.x)>398.||abs(c.y)>194.)return stage;
    ivec2 tx=ivec2(screen)-ivec2(typeOrigin);
    vec4 mask=vec4(0.);
    if(all(greaterThanEqual(tx,ivec2(0)))&&all(lessThan(tx,textureSize(lettering,0))))mask=texelFetch(lettering,tx,0).bgra;
    float retreat=smoothstep(8.76+.39*uv.x,9.14+.67*uv.x,t-.078*step(.45,uv.y));
    float fade=(1.-retreat)*(1.-smoothstep(9.14,9.57,t));
    float crest=smoothstep(4.93,5.34,t);
    float px=1456./screenSize.x;

    vec2 jewel=c-vec2(0.,-78.+8.21875*smoothstep(5.12,6.185,t));
    float sparkA=bell((t-5.265)/.12);
    vec3 ink=stage+crest*(ice*.034*fog(c/vec2(205.,104.))+
                         lilac*.081*fog((c+vec2(0.,82.))/vec2(81.,20.)));
    ink+=crestAir(c,t,px);
    ink+=ivory*(.57*sparkA+.43*bell((t-5.959)/.14))*(.34*glimmer(jewel,13.)+.11*fog(jewel/23.));
    float word=smoothstep(5.56,6.64,t);
    float head=word*1.58-.25;
    float x=c.x/429.+.5;
    float sweep=smoothstep(5.58,6.72,t);
    vec2 v=c-vec2(sweep*680.-341.,6.);
    float beam=bell((t-6.13)/.31);
    ink+=beam*ice*(.121*fog(v/vec2(68.,70.))+.19*fog(v/vec2(52.,1.04)));
    if(c.y< -50.){
        ink=ink*(1.-mask.a)+mask.rgb;
        ink+=ivory*sparkA*.49*glimmer(jewel,6.1);
    }else if(c.y<57.){
        float sheen=bell((head-x-.195)/.091);
        float level=(219.-abs(x-.48)*9.+sheen*46.)/255.;
        float glow=bell((x-head-.175)/.11)*smoothstep(0.,.22,word);
        float show=smoothstep(-.23,.25,head-x)*(1.-smoothstep(9.08,9.55,t));
        if(glow>.004&&abs(c.x)<224.&&abs(c.y)<48.){
            float lft=texelFetch(lettering,tx+ivec2(-1,0),0).a;
            float top=texelFetch(lettering,tx+ivec2(0,-1),0).a;
            float rgt=texelFetch(lettering,tx+ivec2(1,0),0).a;
            float bot=texelFetch(lettering,tx+ivec2(0,1),0).a;
            ink+=ice*.52*glow*max(abs(lft-rgt),abs(top-bot));
        }
        ink=mix(ink,vec3(level,level+.039,level+.094),mask.a*show);
    }else{
        vec2 q=c-vec2(0.,88.);
        float s=speechSec;
        bool stat=cueStyle.y<0.5;
        bool ask=cueStyle.y>1.5;
        float begin=cueStart.x;
        float span=cueStart.y;
        float last=begin+span+(stat?.18:.22);
        float visible=1.-smoothstep(cueFade.x,cueFade.y,s);
        float reach=cueStyle.x;
        float start=smoothstep(begin,begin+(stat?.4:.89),s);
        float flash=bell((s-last)/.30);
        float horizontal=bell((s-last+.08-q.x*.00164)/.125);
        // A restrained cool pulse for ONLINE, silver greeting and a warm pearl finish.
        vec3 tone=mix(ice,vec3(.99,.934,.877),.40*smoothstep(7.9,12.9,s));
        vec3 soft=tone*(.74*start+.16*flash)*(.084*fog(q/vec2(reach*.85,24.))+.106*fog(q/vec2(reach*.61,6.)));
        float side=q.x<0.?-1.:1.;
        float markStart=side<0.?begin:(last-.35);
        float show=smoothstep(markStart,markStart+.35,s);
        float ray=bell((s-markStart-.218)/.19);
        vec2 r=vec2(abs(q.x)-reach,q.y);
        float weight=stat?.57:1.;
        soft+=weight*show*pearl*((.64+.36*ray)*glimmer(r,4.3+2.35*ray)+.21*fog(r/vec2(10.,3.5)));
        float bow=r.y+.6-.00172*sq(r.x-9.);
        soft+=weight*show*tone*smoothstep(5.,6.,r.x)*(1.-smoothstep(6.,51.,r.x))*.63*bell(bow/max(.56,px*.55));
        soft+=weight*show*pearl*.61*fog((r-vec2(31.4,-1.9))/.92);
        soft+=tone*.113*horizontal*fog(q/vec2(131.,11.));
        vec3 letter=ink+soft;
        if(mask.a>0.){
            float onset=begin+span*mask.r/mask.a;
            float delta=(s-onset)/(stat?.218:.302);
            float z=mask.g/mask.a;
            float trace=bell((delta-.886)/.44);
            vec3 color=mix(vec3(.63,.706,.83),vec3(.949,.968,1.),smoothstep(.0,.30,z));
            color=mix(color,vec3(.71,.787,.92),smoothstep(.31,.79,z));
            color=mix(color,pearl,smoothstep(.79,1.,z));
            if(stat)color*=vec3(.86,.93,1.);
            if(ask)color=mix(color,vec3(.984,.954,.91),.29);
            letter=mix(letter,color+.19*trace+.126*horizontal,mask.a*smoothstep(0.,1.,delta));
        }
        ink=mix(ink,letter,visible);

    }
    return mix(stage,ink,fade);
}
// Silver pigment on a cool, luminous paper stock. Work in ink density, in
// unassociated linear design coordinates. Keep the moving crest separate.
vec3 porcelain(vec3 lit,vec2 uv,float t) {
    vec2 p=uv*vec2(1456.,816.);
    vec3 raw=clamp(lit,0.,1.);
    float radiant=max(raw.g,.58*raw.b+.42*raw.r);
    float blue=clamp((raw.b-raw.r)*2.25,0.,1.);
    float high=smoothstep(.56,1.,radiant);
    float word=1.-smoothstep(681.,887.,p.x);
    float ring=smoothstep(850.,1075.,p.x)*(1.-smoothstep(484.,751.,p.y));
    float rim=1.-smoothstep(2.,12.,abs(length(p-vec2(1161.,286.))-248.));
    float veil=exp(-dot((p-vec2(1092.,380.))/vec2(375.,381.),(p-vec2(1092.,380.))/vec2(375.,381.)));
    float top=sin(uv.y*3.14159265);
    vec3 paper=mix(vec3(.969,.977,.993),vec3(.865,.911,.973),.14*top+.36*veil);
    paper+=vec3(.014,.010,.003)*exp(-dot((p-vec2(425.,388.))/vec2(300.,270.),(p-vec2(425.,388.))/vec2(300.,270.)));
    vec3 ink=mix(vec3(.155,.244,.388),vec3(.275,.475,.73),blue*.78);
    float copy=word*smoothstep(4.92,5.43,t)*(1.-smoothstep(9.,9.55,t));
    ink=mix(ink,vec3(.121,.204,.335),copy*(.49+.51*high));
    float sweep=exp(-pow(abs(p.x-(94.+750.*smoothstep(5.65,6.89,t)))/48.,2.));
    ink+=copy*high*sweep*vec3(.22,.28,.29);
    float density=pow(smoothstep(.003,1.005,radiant),.59);
    float crescent=ring*(1.-smoothstep(212.,240.,abs(length(p-vec2(1161.,286.))-248.)*8.));
    ink=mix(ink,vec3(.282,.493,.767),crescent*(.43+.26*high));
    vec3 c=mix(paper,ink,density);
    // The leading travelling light still glints against the silver-blue moon.
    float glint=exp(-abs(length(p-vec2(1161.,286.))-253.)*.50);
    c+=vec3(.16,.18,.19)*high*glint*ring;
    c+=vec3(.022,.023,.026)*rim*high;
    return clamp(c,0.,1.);
}
vec4 directPixel(vec3 c,vec2 uv,float t){
    vec3 paint=porcelain(c,uv,t);
    if(t<=9.2)return vec4(paint.bgr,1.);
    float q=clamp((t-9.2)/1.4,0.,1.);
    float k=max(smoothstep(.52,.758,uv.x),.44*smoothstep(.71,.915,uv.y)*smoothstep(.07,.52,uv.x));
    float gain=.338*k*smoothstep(.045,.129,uv.y)*smoothstep(.0,.044,1.-uv.y);
    float cover=smoothstep(-.23,.23,curtainDistance(uv,q));
    float a=clamp(max(c.r,max(c.g,c.b)),0.,1.)*gain;
    float cool=clamp((c.b-c.r)*.38,0.,.16);
    vec3 dye=vec3(.223-cool,.289,.418+cool);
    return vec4(mix(dye*a,paint,cover).bgr,mix(a,1.,cover));
}

vec3 cinematic(vec2 p,vec3 artColor,float T){
    float t=T-.50;
    vec2 sp=gl_FragCoord.xy*size/screenSize;
    vec2 m=p-vec2(1161.4,286.7);
    float a=atan(m.y,m.x);
    float speed=smoothstep(1.114,2.355,T);
    float lead=mix(-1.466,2.90,speed);
    float away=smoothstep(.95,2.14,a);
    float end=smoothstep(2.18,2.76,a);
    float ro=259.7-away*11.8+end*5.8;
    float ri=237.6+away*23.7-end*2.5;
    float od=length(m)-ro;
    float inside=ri-length(p-vec2(1157.05,263.6));
    float sd=max(od,inside);
    float sector=smoothstep(-1.535,-1.32,a)*(1.-smoothstep(2.53,2.75,a));
    float wake=smoothstep(-.10,.29,lead-a);
    float trail=smoothstep(-.01,.8,lead-a);
    float tip=smoothstep(-.16,.045,lead-a)*bell((a-lead)/.21)*sector;
    float lightup=smoothstep(.95,1.23,T);
    float trace=sector*lightup*wake;
    vec2 star=sp-vec2(1191.4,188.);
    float focus=fog((sp-vec2(1176.,287.))/vec2(490.,389.));
    // Separate veils of sky light and silver dust. Keep the stage almost black.
    vec3 sky=vec3(.053,.079,.119)*focus*(.77+.23*sin(t*1.53+sp.y*.005));
    sky+=vec3(.036,.054,.093)*fog((sp-vec2(902.,731.))/vec2(886.,120.))*smoothstep(.1,1.46,t);
    sky+=ice*.038*bell((length(m)-259.)/81.)*sector*wake*lightup;
    float glitter=stars(sp,t,69.,945.)+.53*stars(sp,t*.67,40.,72.);
    float mist=focus+.44*fog((sp-vec2(631.,703.))/vec2(668.,128.));
    sky+=ice*glitter*mist*(.93-.58*smoothstep(1.55,4.1,t));
    float shimmer=789.+2.*sin(sp.x*.04+t*1.15)+sin(sp.x*.19-t*2.);
    float reflected=bell((sp.x-1190.+speed*98.)/237.)*bell((sp.y-shimmer)/2.7);
    sky+=ice*reflected*(.18+.11*cos(sp.x*.06+t*.87))*smoothstep(.68,1.66,t);
    sky*=smoothstep(.03,1.14,T)*(1.-.85*smoothstep(3.06,6.28,t));
    // The dark opening has depth before the first hairline can be seen.
    float embers=smoothstep(.0,.44,T)*(1.-smoothstep(1.25,3.42,T));
    sky+=ice*stars(sp,T*.74,105.,181.)*1.10*embers;
    sky+=ice*embers*.67*(spark(sp-vec2(1094.+T*4.5,139.-T*6.2),.43)*bell((T-.47)/.34)
        +spark(sp-vec2(723.+T*4.,515.-T*8.),.32)*bell((T-.82)/.46)
        +spark(sp-vec2(1290.-T*4.,358.-T*3.),.41)*bell((T-.65)/.23));
    sky+=ivory*(spark(sp-vec2(1204.,31.),.83)+.13*fog((sp-vec2(1204.,31.))/32.))*bell((T-1.179)/.16);
    sky+=veilOfNight(sp,T);
    sky+=firstSilk(sp,T,1456./screenSize.x);
    sky+=fallingStars(sp,T);
    float edge=bell(od/max(.78,.69*1456./screenSize.x));
    float sheen=bell((sd+.8)/3.3);
    float arc=(.74*edge+.117*sheen+.113*bell(sd/11.)+.075*bell(sd/32.))*trace;
    float body=(1.-smoothstep(-1.,1.3,sd))*sector*trail*lightup;
    vec3 moon=pearl*(arc+.83*tip*edge)+vec3(.58,.644,.76)*body*.81;
    moon+=ice*lightup*tip*(.31*bell(od/13.)+.17*bell(od/47.));
    moon+=pearl*.95*lightup*sector*spark(vec2(od,(a-lead)*ro),.85);
    moon+=lunarEdge(p,T,a,od,lead,sector);
    moon+=frost*.11*sector*wake*bell((inside+.18)/3.8)*bell((T-1.83)/.49);
    // Let the original moon replace this travelling rim where it is safe to do so.
    float isolated=(1.-smoothstep(.27,.84,a))+smoothstep(2.23,2.58,a);
    float pass=smoothstep(1.66,2.64,t)*isolated;
    float behind=smoothstep(2.47,3.42,t-.078*cos(a*5.));
    float replace=pass+(1.-pass)*behind;
    float seat=1.-smoothstep(997.,1015.,p.x)+smoothstep(1235.,1281.,p.x);
    float moonOnly=(1.-smoothstep(8.,41.,sd))*sector*max(isolated,seat);
    // Cues are attached to the moving fabric and use black gaps in the actual drawing.
    vec4 cue=texture(cues,p/size);
    float arrival=dot(cue.rg,vec2(256.,1.))*7./257.;
    // The shoulder, hand and hem move on different clocks, never on a global opacity.
    float leadIn=.16*smoothstep(204.,414.,p.y)+.19*smoothstep(450.,655.,p.y);
    float elapsed=t-arrival+leadIn;
    vec4 fil=texture(embroidery,p/size);
    float detailAt=dot(fil.rg,vec2(256.,1.))*7./257.;
    float l=artColor.g;
    float rim=cue.b*smoothstep(-.068,.118,elapsed);
    float gleam=(bell(elapsed/.105)+.33*bell((elapsed-.22)/.11))*cue.b*(1.-smoothstep(4.67,5.16,t));
    vec2 dx=vec2(2.25,0.);
    float env=.25*(tap(p+dx).g+tap(p-dx).g+tap(p+dx.yx).g+tap(p-dx.yx).g);
    float remote=.25*(tap(p+dx*3.).g+tap(p-dx*3.).g+tap(p+dx.yx*3.).g+tap(p-dx.yx*3.).g);
    float ridge=max(l-env,.41*(l-remote));
    float line=smoothstep(.031,.32,l*.37+max(0.,ridge));
    float core=smoothstep(.013,.34,ridge+.07*l);
    float bloom=(.34*env+.56*remote+.19*l)*cue.b;
    // Luminous ridges only, leaving gaps in hair and chiffon clear until the second pass.
    vec3 threads=mix(ice,pearl,core)*rim*(.18*l+.39*line+.78*core);
    threads+=ice*(gleam*(.88*line+.85*bloom+.048*cue.b)+.17*bloom*rim);
    threads+=ice*bell(elapsed/.31)*.12*bloom*(1.-smoothstep(4.75,5.48,t));
    float down=smoothstep(166.,705.,p.y);
    float train=1.-smoothstep(68.,1007.,p.x);
    float ripple=sin(.014*p.x+.017*p.y)*.064+sin(.037*p.y-.009*p.x)*.035;
    float settle=3.17+down*1.04+train*.71+ripple-.16*smoothstep(.09,.65,l)+.05*(1.-cue.a);
    float leading=smoothstep(detailAt-.09,detailAt+.43,T)*fil.a;
    // Close the folds behind the moving seam. The seat blooms first. The
    // train keeps its negative spaces until the light has travelled left.
    float needle=3.49+.00245*max(0.,p.y-456.)+.00107*max(0.,1061.-p.x);
    float cloth=pulse(32.,123.,1240.,1340.,p.x)*pulse(454.,541.,737.,793.,p.y);
    float woven=smoothstep(needle+.06+ripple,needle+.82+ripple,T);
    float baseFill=max(smoothstep(settle-.09,settle+.74,t),cloth*woven);
    float fill=max(baseFill,leading*(.41+.55*line));
    float silhouette=smoothstep(-.065,.32,elapsed)*cue.b;
    threads+=frost*silhouette*(.32*line+.13*l+.09*env);
    vec3 silvering=weaveLight(p,T,fil,line,core,l,env+remote);
    float relay=bell((t-settle-.29)/.25)*smoothstep(.08,.55,l);
    vec3 dancer=mix(threads,artColor,fill)+.19*relay*pearl;
    dancer+=silvering*(1.-.6*min(dancer,vec3(1.)));
    float hairglow=bell((p.y-209.+(p.x-1150.)*.46-(T-4.26)*315.)/42.)*
        smoothstep(1065.,1120.,p.x)*(1.-smoothstep(1278.,1340.,p.x))*bell((T-4.66)/.52);
    dancer+=ice*hairglow*(.38*line+.41*bloom);
    dancer+=ice*.075*hairglow*fog((p-vec2(1156.,265.))/vec2(99.,130.));
    // Occlude the lower rim behind the seated silhouette as the knee is inked.
    float veilSeat=pulse(993.,1024.,1223.,1255.,p.x)*smoothstep(420.,469.,p.y);
    float cover=veilSeat*(.68*smoothstep(1.04,2.04,T)+.32*smoothstep(2.88,3.64,T));
    vec3 c=max(dancer,mix(moon,artColor*moonOnly,replace)*(1.-cover));
    c+=vec3(.93,.97,1.)*sky*max(1.-c,vec3(0.));
    c+=brushwork(p,T,l,env,line,arrival,detailAt,fil.b)*(1.-min(c,vec3(1.)));
    c+=.87*relayToPin(p,T);
    c=tideScene(c,sp,T);
    c+=(1.-.57*pulse(3.74,4.12,5.68,6.22,T)*smoothstep(567.,630.,p.y))*spunLight(p,T,artColor,line)*(1.-.82*min(c,vec3(1.)));
    // Keep a shallow blue-violet penumbra behind the head, separate from the ink.
    float aura=pulse(1.94,3.35,7.84,9.66,T);
    c+=aura*(1.-min(c,vec3(1.)))*(
        vec3(.033,.052,.086)*fog((sp-vec2(1177.,283.))/vec2(229.,253.))
        +vec3(.027,.019,.044)*fog((sp-vec2(990.,570.))/vec2(331.,166.)));
    c+=aura*driftField(sp,T*.40,59.,77.,.75)*.52*fog((sp-vec2(1132.,377.))/vec2(294.,344.));
    // Light gathering along the hem produces a broken surface reflection.
    float pool=pulse(2.64,3.73,5.22,6.15,T);
    float y=788.-sp.y+1.14*sin(sp.x*.085+T*2.6)+.74*sin(sp.x*.023-T);
    float spread=bell((sp.x-1152.+157.*(T-1.46))/319.);
    float broken=.36+.64*sq(sin(sp.x*.042+T*2.+sin(sp.x*.153)));
    c+=(1.-.78*bell((sp.x-399.)/325.))*pool*spread*broken*frost*(.28*bell(y/1.06)+.092*bell(y/5.6)+.035*bell(y/22.));
    float flash=bell((t-1.65)/.225)+.63*bell((T-4.27)/.32)+.35*bell((T-6.69)/.32)+.18*bell((T-7.89)/.34);
    vec2 pin=p-vec2(1191.4,188.4);
    c+=ice*(spark(pin,1.48)+.13*fog(pin/54.))*flash;
    // The passing spark on the lower scallop hands off to the title.
    float dart=bell((t-5.15)/.65);
    c+=ice*dart*bell((p.x-854.+(t-4.50)*797.)/72.)*smoothstep(560.,725.,p.y)*line*.23;
    vec3 flares=enchanten(p,T,l,line,bloom,down,train);
    c+=.86*flares*(1.-.71*clamp(c,0.,1.));
    // Roll off only the highlights, preserving colour in the travelling glints.
    c=max(c,vec3(0.));
    c=min(c,vec3(.79))+.21*(1.-exp(-max(c-.79,vec3(0.))/.21));
    return mix(c,artColor,smoothstep(8.66,10.55,T));
}

// A limited sequence of micro-reflections, with one recent group alive at a
// time. Change light, not the size of the grains. No emitter head or fill cloud.
const bool printLight=true;
vec3 moondust(vec3 base,vec2 p,float T){
    if(p.x>850.||p.y<158.||p.y>807.||T<=3.605||T>5.76)return base;
    vec3 dust=vec3(0.);
    float shine=0.;
    for(int j=0;j<53;j++){
        float i=float(j);
        float a=seedT(1.62*i+.137);
        float b=seedT(.827*i+2.55);
        float c=seedT(2.652*i+.61);
        float born=3.71+(i+.65*b)*.0255;
        float dt=T-born;
        if(dt<.0||dt>.52)continue;
        float u=currentU(born);
        bool after=u>=0.;
        float s=after?u:u+1.;
        vec2 center=sweepPos(s,after);
        vec2 dir=normalize(tangentT(s,after));
        vec2 normal=vec2(dir.y,-dir.x);
        float signT=mod(i,2.)*2.-1.;
        float spread=(5.+21.*c*c)*(.55+.61*smoothstep(.09,.48,u));
        float release=smoothstep(.0,.45,dt);
        vec2 at=center+signT*normal*(spread+release*(3.+11.*a))+dir*(4.*(a-.5)+dt*14.);
        vec2 d=p-at;
        if(dot(d,d)>179.)continue;
        float face=.42+.58*bell((dt-.113-.115*b)/(.044+.029*a));
        float flick=pulse(.0,.078,.217+.065*a,.402+.085*c,dt)*face;
        float size=.79+.71*b;
        vec2 v=vec2(d.x+.33*d.y,d.y-.33*d.x);
        float grain=1.7*exp(-sq(v.x/(1.1*size))-sq(v.y/(.89*size)))+.214*fog(v/(size*2.51));
        float lit=grain*flick*(.58+.42*a);
        vec3 tint=mix(vec3(.70,.844,1.),vec3(1.,.827,.581),smoothstep(.47,.967,c));
        dust+=tint*lit;
        shine+=lit;
    }
    float f=pulse(3.61,3.884,5.30,5.624,T)*pulse(169.,197.,787.,802.,p.y);
    if(printLight){
        float warm=smoothstep(-.05,.075,dust.r-dust.b);
        vec3 ink=mix(vec3(.095,.259,.579),vec3(.728,.399,.103),warm);
        return mix(base,ink,.89*(1.-exp(-2.15*shine*f)));
    }
    return base+(1.-base)*(1.-exp(-2.6*dust*f));
}

void main(){
    vec2 p=sourcePoint;
    float pixel=size.x/screenSize.x;
    vec3 c=painted(p,pixel);
    float amp=lighting.x;
    vec3 soft=c+amp*c*(1.-max(0.,amp)*c*.95);
    soft+=lighting.y*vec3(.81,.896,1.)*(1.-soft*.65);
    soft=quietLight(p,soft,phase,elapsedSec);
    vec3 clip=soft;
    if(elapsedSec<10.60)clip=cinematic(p,soft,elapsedSec);
    clip+=looseLocks(p,elapsedSec,phase)*(1.-min(clip,vec3(1.)));
    vec2 fixedPoint=gl_FragCoord.xy*size/screenSize;
    clip+=releaseThreads(fixedPoint,elapsedSec)*(1.-clip*.73);
    float stroke=materialInk(p,elapsedSec,pixel);
    clip+=stroke*(vec3(.89,.946,1.)-min(clip,vec3(.89,.946,1.)))*.84;
    color=directPixel(finishShot(p,soft,clip,elapsedSec),gl_FragCoord.xy/screenSize,elapsedSec);
    if(elapsedSec>3.555&&elapsedSec<5.816)color.rgb=moondust(color.bgr,fixedPoint,elapsedSec).bgr;
}
