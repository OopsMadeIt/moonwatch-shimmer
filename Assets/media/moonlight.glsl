// All coordinates are in the original artwork's 1456 x 816 space.
// The local flow map is sampled on the fabric, the sky in fixed screen space.
uniform highp sampler2D embroidery;
uniform highp sampler2D jewels;
const vec3 frost=vec3(.63,.793,1.);
const vec3 lilac=vec3(.87,.80,1.);
const vec3 silver=vec3(.96,.983,1.);
const float tau=6.28318530718;

float pulse(float a,float b,float c,float d,float t){
    return smoothstep(a,b,t)*(1.-smoothstep(c,d,t));
}
// Drifting points have stable identities. Position wraps in phase, never in UV.
vec3 driftField(vec2 p,float t,float cell,float seed,float depth){
    vec2 grid=floor((p+seed)/cell);
    float rnd=hash(grid+seed);
    vec2 center=(grid+.24+.52*vec2(hash(grid+4.8),hash(grid+51.7)))*cell-seed;
    vec2 q=p-center+depth*vec2(6.2*cos(t+6.3*rnd),7.8*sin(t*2.+12.*rnd));
    float glow=pow(.5+.5*cos(2.*t+31.*rnd),4.);
    float r=.45+.73*rnd;
    float mote=(.68*fog(q/r)+.15*fog(q/(4.*r)))*(.22+.86*glow);
    if(rnd>.91)mote+=.45*glow*lancet(q,.39+.25*depth,.18*rnd);
    return mix(frost,lilac,rnd*.58)*mote*smoothstep(.35,.78,rnd)*softCell((p+seed)/cell);
}
vec3 lunarEdge(vec2 p,float T,float a,float d,float head,float sector){
    float diff=head-a;
    float heat=pulse(1.09,1.25,2.05,2.54,T)*sector;
    float trail=smoothstep(-.09,.22,diff)*bell((diff-.26)/1.76);
    float luminance=.6*bell((d-1.4)/2.3)+.18*bell(d/11.)+.155*bell(d/47.);
    vec3 edge=silver*luminance*bell(diff/.49);
    vec2 polar=vec2(d,260.*diff);
    edge+=.91*lancet(polar,1.74,head*.23)*silver;
    float micro=.76+.24*sin(4.*a+T);
    edge+=trail*micro*driftField(p,T*.85,36.,127.,.38)*bell((d-15.)/22.)*1.5;
    // Oblique beams stay behind the crescent. Their width increases away from the rim.
    float fans=.3+.46*sq(sin(4.7*a-.86*T))+.20*sq(cos(11.*a+T));
    edge+=frost*bell((d+47.)/88.)*trail*fans*.115;
    return heat*edge;
}
// A brief return stroke connects the moon and the four-point head ornament.
vec3 relayToPin(vec2 p,float T){
    float u=(p.x-1191.)/206.;
    float d=length((p-vec2(1191.,188.))/vec2(210.,140.));
    float y=188.-166.*u+241.*u*u;
    float x=1.-smoothstep(1.46,2.13,T);
    float path=(p.y-y)*inversesqrt(1.+sq((482.*u-166.)/206.));
    float wake=pulse(1.45,1.68,1.99,2.31,T)*pulse(-.01,.04,.91,1.04,u);
    vec2 aim=vec2(1191.+206.*x,188.-166.*x+241.*x*x);
    float feather=smoothstep(-.01,.08,u-x)*bell((u-x)/.61);
    vec3 c=frost*feather*wake*(.49*bell(path/.81)+.16*bell(path/5.9));
    c+=pulse(1.50,1.64,2.11,2.32,T)*silver*(.83*lancet(p-aim,1.22,.2)+.16*fog((p-aim)/18.));
    c+=frost*bell((T-2.14)/.36)*(.12*bell(d/.48)+.036*bell(d/.86));
    return c;
}
// Independent timings for the raised silver line, inner embroidery and soft fabric.
// Multiplication by painted ridges preserves the negative space between strands.
vec3 weaveLight(vec2 p,float T,vec4 track,float line,float core,float l,float nearLight){
    float at=dot(track.rg,vec2(256.,1.))*7./257.;
    float delta=T-at;
    float weight=track.b;
    float rib=.16*l+.61*line+.62*core;
    float thread=bell(delta/.096)+.33*bell((delta-.205)/.069);
    float pool=bell((delta-.15)/.34);
    float shine=(.8+.2*cos(54.*at+T*2.))*thread;
    float pin=bell((p.y-224.)/57.)*bell((p.x-1156.)/45.);
    vec3 light=mix(frost,silver,core)*weight*shine*(.21*l+.77*rib+.11*nearLight);
    light+=mix(lilac,frost,.55)*pool*weight*(.28*rib+.16*nearLight);
    light+=weight*smoothstep(-.022,.16,delta)*(1.-smoothstep(.29,1.13,delta))*silver*(.18*line+.10*l);
    light+=silver*pin*bell((T-3.04)/.31)*core*.38;
    return light;
}
// Let the wave uncover light already present in the chiffon, then scatter it
// into short-lived, freely moving facets. Keep the wrist and face legible.
vec3 spunLight(vec2 p,float T,vec3 painted,float line){
    if(T<3.17||T>=6.69||p.y<300.)return vec3(0.);
    vec4 a=texture(jewels,p/size);
    float skirt=smoothstep(385.,488.,p.y);
    float guard=smoothstep(300.,401.,p.y)*(1.-smoothstep(777.,810.,p.y));
    vec3 nacre=vec3(1.,.893,.796);
    vec3 needle=mix(silver,nacre,.43+.28*sin(T*4.1+p.x*.019));
    vec3 light=needle*a.r*1.34+mix(lilac,nacre,.64)*a.g*.85+frost*a.b*.85;
    // A translucent edge remains briefly after the leading point has moved on.
    float t=3.61+.00255*max(p.y-447.,0.)+.00103*max(1038.-p.x,0.);
    float fan=sin(p.x*.026+p.y*.019)+.39*sin(p.x*.046-p.y*.023);
    float age=T-t-.092*fan;
    float beam=bell(age/.148)+.56*bell((age-.31)/.111);
    float fleck=.43+.57*pow(.5+.5*cos(p.x*.21+p.y*.131-4.*T),6.);
    float fabric=smoothstep(.017,.41,painted.g);
    float rim=(.44*line+.24*fabric)*beam*fleck;
    light+=skirt*(a.a*(.12*frost+.28*lilac*fabric)+rim*mix(lilac,needle,.45+.22*fan));
    return guard*(.64+.36*skirt)*light;
}

// Long strands fan out above the painted mass. Both ends are tapered, with
// their roots in material space. The outermost tip lags behind the shoulder.
vec3 looseLocks(vec2 p,float T,float t){
    if(T<2.37||p.y<202.||p.y>462.||p.x<1150.||p.x>1395.)return vec3(0.);
    float u=(p.y-202.)/260.;
    float gather=smoothstep(.015,.23,u)*(1.-smoothstep(.76,.98,u));
    float draw=smoothstep(2.39+u*.91,2.87+u*.95,T);
    float live=smoothstep(7.95,10.8,T);
    float windLift=bell((T-3.18-.64*u)/.71);
    float trail=sin(2.*t-3.46*u+.5)+.29*sin(3.*t-4.5*u-.46);
    float turn=sin(9.71*u-2.*t+.31)+.37*sin(13.*u-3.*t);
    float outer=1173.+u*133.+gather*(5.+9.*trail+windLift*15.+6.1*turn);
    // The two main sweeps separate as the air reaches the middle of the
    // lock, then gather again above the seat. Leave the roots attached.
    float settled=smoothstep(8.68,11.15,T);
    float bend=2.*t+.28-3.08*u+.19*sin(t-.73);
    float arc=sin(bend)+.17*sin(2.*bend-.78);
    outer+=settled*gather*(8.4+10.7*arc);
    float lock=outer+gather*(11.*sin(6.52*u+1.3)+8.*sin(2.*t-5.7*u-.51));
    // A few strands can briefly overrun the hair mass, then slacken.
    float rest=smoothstep(9.25,11.12,T);
    float lightAir=sin(2.*t-4.03*u+.31)+.43*sin(3.*t-5.31*u)+.21*sin(t-.65);
    float freeEdge=1173.+u*133.+gather*(12.8+2.63*lightAir+1.36*turn);
    outer=mix(outer,freeEdge,rest);
    lock=mix(lock,freeEdge+gather*(10.7*sin(6.52*u+1.3)+2.7*sin(2.*t-5.7*u-.51)),rest);
    float x=p.x-lock;
    float curl=sin(8.2*u-2.*t)*gather*(1.-.61*rest);
    float tip=bell((u-.68)/.222);
    float d1=x+6.4*curl+tip*12.;
    float d2=p.x-outer-3.5*curl+gather*(13.-(7.-4.3*rest)*sin(3.*t-5.23*u));
    float d3=p.x-outer-gather*(6.+(10.2-6.8*rest)*sin(5.07*u-t+.3)+(4.7-2.7*rest)*sin(14.*u-2.*t));
    float filament=p.x-outer+gather*(15.+(6.7-4.1*rest)*cos(11.*u-2.*t-.9));
    // Subpixel cores are backed by a broader faint scattering lobe.
    float fil=.55*bell(x/.84)+.36*bell(d1/.84)+.33*bell(d2/1.1)+.19*bell(d3/.85);
    fil+=.24*bell(filament/.97)*tip;
    float glow=.085*bell(x/3.8)+.064*bell(d1/3.5)+.026*bell(d3/4.);
    float shine=pow(.5+.5*sin(3.*t-6.1*u+.56),5.);
    float travel=bell((T-2.95-u*.96)/.17);
    float veil=.071*bell((p.x-outer+6.)/(6.+10.*gather))*(.37+.63*shine);
    vec3 threads=mix(frost,silver,shine)*((fil+glow)*(.56+.36*windLift+.58*shine+.62*travel+.34*live)+veil);
    // Ribbon of reflected moonlight. A narrow silver edge resolves at full
    // size and its softer, coloured underside survives a small native canvas.
    float flight=.5+.5*cos(2.*t-5.24*u-.2+.23*sin(t-.7));
    float shineBand=flight*flight*flight;
    float edge=d3-gather*(7.+6.7*sin(bend-.76));
    float ribbon=x+gather*(4.8+3.4*sin(bend-.51));
    float taper=pulse(.08,.32,.72,.95,u);
    float silkEdge=.37*bell(edge/1.21)+.125*bell((edge+1.6)/4.1);
    float fold=.23*bell(ribbon/2.45)+.133*bell((ribbon-2.)/6.7);
    fold+=.14*bell((d1+2.6)/2.2)+.096*bell((d2-3.)/4.7);
    vec3 glaze=mix(frost,lilac,.27+.22*arc)*fold*(.59+.89*shineBand);
    glaze+=mix(frost,silver,flight)*silkEdge*(.54+.63*flight);
    return draw*gather*(threads+settled*taper*glaze);
}

vec3 quietLight(vec2 p,vec3 base,float phaseAngle,float T){
    float live=smoothstep(8.32,10.40,T);
    if(live==0.)return base;
    vec2 pin=p-vec2(1191.,188.);
    vec2 chain=p-vec2(1264.,593.);
    vec2 gem=p-vec2(1133.,681.);
    float lift=pow(.5+.5*cos(phaseAngle*2.-.88),9.);
    float fall=pow(.5+.5*cos(phaseAngle*2.-3.74),10.);
    float wave=pow(.5+.5*cos(phaseAngle*2.+.014*p.x-.021*p.y+.76),8.);
    float drape=pulse(856.,935.,1280.,1352.,p.x)*pulse(498.,553.,756.,788.,p.y);
    float lock=fog((p-vec2(1210.+.31*(p.y-310.),322.))/vec2(46.,117.));
    float flick=pow(.5+.5*cos(3.*phaseAngle-.029*p.y+.009*p.x),6.);
    float rim=bell((length(p-vec2(1162.,282.))-251.)/21.)*smoothstep(1220.,1320.,p.x);
    float collar=fog((p-vec2(1155.,303.))/vec2(39.,29.));
    float tide=.5+.5*sin(phaseAngle*2.+2.24+.13*sin(phaseAngle+.34));
    float rest=smoothstep(9.25,11.12,T);
    tide=mix(tide,.5+.11*sin(2.*phaseAngle+.42*sin(phaseAngle)),rest);
    vec3 light=base*(.35*wave*drape+.48*lock*flick+.106*rim*fall+.41*tide*collar);
    light+=frost*collar*tide*.066;
    light+=silver*(.59*lift*lancet(pin,1.13,.16)+.50*fall*lancet(chain,.9,-.09)
         +.35*lancet(gem,.74,.26)*pow(.5+.5*cos(phaseAngle*3.+1.),10.));
    // Use the actual painted ridges as the mask. Only the temple, shoulder
    // seam and hair participate. Preserve black openings and the face profile.
    float settle=smoothstep(8.68,11.15,T);
    if(settle>0. && p.x>1040. && p.x<1360. && p.y>130. && p.y<470.){
        float ink=smoothstep(.024,.36,base.g);
        float crown=fog((p-vec2(1140.,225.))/vec2(66.,59.));
        float shoulder=fog((p-vec2(1153.,311.))/vec2(52.,62.));
        float strand=pulse(1176.,1212.,1284.,1331.,p.x)*pulse(208.,270.,395.,458.,p.y);
        float line=p.x+.47*p.y;
        float rise=.5+.5*sin(phaseAngle*2.+2.39+.13*sin(phaseAngle+.34)+(line-1290.)*.023);
        rise=mix(rise,.52+.13*sin(phaseAngle+.03*(line-1290.)),rest);
        float catchRim=bell((p.y-284.+.53*(p.x-1152.)+13.*(tide-.5))/16.);
        float cascade=.5+.5*cos(phaseAngle*2.-.023*(p.y-202.)+.15*sin(phaseAngle));
        float sculpt=crown*(.48+.24*tide)+shoulder*(.48+.73*rise);
        sculpt+=strand*(.39+.67*cascade*cascade);
        vec3 reflected=mix(frost,silver,.48)*(.37*sculpt*ink+.25*catchRim*collar*rise);
        reflected+=frost*(.034+.062*rise)*shoulder*ink;
        light+=settle*reflected;
    }
    vec2 q=p-vec2(1204.,402.);
    float local=fog(q/vec2(236.,313.))+.5*fog((p-vec2(830.,716.))/vec2(387.,88.));
    light+=driftField(p,phaseAngle,61.,23.,.89)*local*.52;
    light+=frost*rim*.028*(.3+.7*fall);
    return clamp(base+live*light*(1.-base*.8),0.,1.);
}


// The same bent front controls Win32 coverage in Frames.cpp. Only a thin bank of
// travelling highlights belongs in the movie. Real workspace pixels stay live.
float curtainDistance(vec2 uv,float q){
    float front=-.43+1.84*(.52*q+.48*smoothstep(0.,1.,q));
    float bend=.132*(uv.y-.5)+.045*sin(5.37*uv.y+q*2.14)+.018*sin(9.6*uv.y-2.68*q);
    return uv.x-bend-front;
}
vec3 releaseThreads(vec2 p,float T){
    if(T<9.2||T>10.60)return vec3(0.);
    float q=(T-9.2)/1.4;
    float x=curtainDistance(p/size,q)*1456.;
    float mask=pulse(.05,.21,.79,.97,q);
    float depth=.5+.5*cos(p.y*.009+6.*q);
    float filament=x-12.-27.*sin(p.y*.0074-q*5.8);
    float thread=.165*bell(filament/1.45)+.085*bell(filament/7.2);
    float lace=.102*bell((filament-55.*cos(p.y*.012+q*3.7))/1.15);
    vec3 edge=frost*(thread+lace)*(.22+.78*depth);
    edge+=mix(lilac,frost,depth)*(.077*bell(x/76.)+.023*bell(x/154.));
    edge+=driftField(p,T*1.4,39.,223.,.60)*bell(x/77.)*.97;
    return mask*edge;
}
