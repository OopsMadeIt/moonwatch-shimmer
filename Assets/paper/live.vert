#version 300 es
precision highp float;
uniform float phase;
uniform float elapsedSec;
uniform float strength;
out vec2 sourcePoint;
out vec2 lighting;
const float PI=3.141592653589793;
const vec2 BOUNDS=vec2(1456.0,816.0);
float ramp(float a,float b,float x){return smoothstep(a,b,x);}
float gate(float a,float b,float c,float d,float x){return ramp(a,b,x)*(1.0-ramp(c,d,x));}
float bell(float v){return exp(-v*v);}
float local(vec2 v,vec2 radii){vec2 d=v/radii;return exp(-dot(d,d));}
float crest(float a,float b){return exp((cos(a)-1.0)*b);}
vec2 turn(vec2 a){return vec2(-a.y,a.x);}

// A quicker intake and a longer release. Only integer harmonics enter
// the settled pose, including the lagged samples at the loop boundary.
float respiration(float t){
    float a=2.*t+2.24+.13*sin(t+.34);
    return sin(a+.19*sin(a+.91))+.072*sin(2.*a-.7);
}

// Seated idle. One turn is 16 seconds. Ribs, nape, hair and hanging cloth
// use different phase delays. Nothing translates the whole painted figure.
vec2 poseAtRest(vec2 p,float t){
    float x=p.x,y=p.y;
    vec2 d=vec2(0.);
    float inhale=2.*t+.32*sin(t-.37)+.12*sin(3.*t-.44);
    float breath=.77*sin(inhale)+.14*sin(2.*inhale+.8)-.09*cos(t-.43);
    float following=.83*sin(inhale-.33)+.11*sin(2.*inhale+.28);
    float glance=crest(t-1.16,2.2)-.68*crest(t-4.35,3.6);
    float air=.62*sin(t-.58)+.26*sin(3.*t+.76)+.12*cos(4.*t-.18);
    if(y<490. && x>1012. && x<1360.){
        // Shoulder follows a tiny lateral expansion, with a planted elbow.
        float trunk=gate(1054.,1100.,1171.,1222.,x)*gate(230.,289.,340.,428.,y);
        float shoulder=local(p-vec2(1171.,303.),vec2(33.,49.));
        float rib=local(p-vec2(1126.,339.),vec2(21.,36.));
        vec2 chest=vec2(-.12*breath,-.54*following)*trunk;
        chest+=vec2(-.40,-.08)*breath*rib;
        chest+=vec2(.09,-.29)*following*shoulder;
        d+=chest;
        // The head rotates about the nape. No squash or stretching of the jaw.
        float face=gate(1040.,1075.,1201.,1248.,x)*gate(133.,160.,260.,315.,y);
        vec2 look=vec2(.34*glance+.10*air,-.17*following+.12*glance);
        look+=turn(p-vec2(1158.,279.))*(.0036*glance+.0011*sin(t-.3));
        d+=face*look;
        float ear=gate(1087.,1104.,1116.,1135.,x)*gate(151.,171.,187.,209.,y);
        float flick=crest(t-1.38,157.)-.35*crest(t-1.56,96.)+.18*crest(t-1.74,92.);
        d+=ear*turn(p-vec2(1121.,206.))*(.049*flick+.004*air);
        float fore=local(p-vec2(1126.,277.),vec2(14.,24.));
        d+=fore*vec2(1.14*sin(2.*t-.61)+.44*sin(3.*t-.8),.39*sin(t-.7));
        // The underlayer is carried by the nape. Air reaches the outer layer
        // first. Each tip settles behind its root and stays above the seat.
        float u=clamp((y-215.)/245.,0.,1.);
        float hinge=ramp(207.,286.,y);
        float edge=466.-.40*max(0.,x-1240.);
        float tip=1.-ramp(edge-38.,edge+1.,y);
        float comb=gate(1179.+24.*u,1204.+23.*u,1305.,1340.,x)*hinge*tip;
        float outside=ramp(1205.+44.*u,1240.+53.*u,x);
        float drag=t-1.54*u-.36;
        float w=2.*t-3.6*u+.21*sin(t-.1);
        float airfront=crest(t-.94-1.42*u,4.1)-.46*crest(t-1.88-1.58*u,3.3);
        float under=.85*sin(drag)+.44*sin(w-.89)+.18*sin(3.*t-4.81*u);
        float veil=1.26*sin(w+.41)+.47*sin(3.*t-4.16*u+.62)+1.27*airfront;
        float arc=mix(under,veil,outside)*(.56+1.94*u);
        float twist=sin(4.*t-5.9*u+.047*x)*u;
        d+=comb*vec2(arc+.33*twist,-.22*arc+.30*twist);
        // Keep the attachment points, hair ornament and crescent fixed.
        d*=1.-.95*local(p-vec2(1191.,188.),vec2(10.,11.));
        d*=1.-ramp(211.,232.,length(p-vec2(1157.,263.6)))*ramp(1248.,1292.,x)*ramp(366.,429.,y);
    }
    if(y>425.){
        float pendant=gate(1238.,1250.,1275.,1284.,x)*gate(521.,544.,605.,628.,y);
        d+=pendant*turn(p-vec2(1263.6,524.))*(.013*sin(3.*t-1.16)+.005*sin(4.*t-.63));
        float u=(1007.-x)/900.;
        float hem=gate(899.,1062.,1306.,1340.,x)*gate(482.,589.,690.,775.,y);
        d+=hem*vec2(.87*sin(t-.015*y)+.30*sin(3.*t-.021*y),.46*cos(2.*t-.011*y));
        float lip=652.-27.*bell((x-510.)/83.)+25.*ramp(555.,747.,x);
        float floating=gate(115.,227.,849.,997.,x)*gate(432.,472.,lip-42.,lip+39.,y);
        float wave=2.*t-6.1*u-.37+.14*sin(t);
        float wake=crest(t-3.1*u-1.16,4.1)-.50*crest(t-3.35*u-1.92,4.5);
        float path=gate(60.,178.,873.,966.,x);
        vec2 freeCord=vec2(1.28*cos(wave-.45)+.7*wake,2.33*sin(wave)+1.27*wake+.6*sin(3.*t-4.3*u));
        float fold=gate(3.,65.,823.,997.,x)*gate(552.,659.,701.,779.,y);
        float airPocket=sin(t-4.1*u+.013*y)+.38*sin(3.*t-6.2*u+.015*y);
        float rise=.78*sin(wave-1.08)+.48*airPocket+.32*wake;
        d+=freeCord*floating*path;
        d+=vec2(1.34*airPocket,-1.67*rise)*fold*(1.-floating);
        float leg=gate(877.,922.,1010.,1053.,x)*gate(458.,504.,682.,736.,y)*bell((x-1009.+.505*(y-510.))/36.);
        d*=1.-leg;
    }
    return d;
}

void main(){
    int id=gl_VertexID;
    vec2 p=vec2(float(id%365),float(id/365))*4.0;
    float t=phase;
    float calm=ramp(8.1,11.2,elapsedSec);
    float liftWind=(1.-calm)*bell((elapsedSec-4.21)/1.63);
    float hairTime=t*2.-.38;

    float x=p.x,y=p.y;
    vec2 offset=vec2(0.);
    float shine=0.,halo=0.;

    // Seated skeleton. The pelvis, wrist on the knee and palm on the seat carry the weight.
    float chest=0.91*sin(3.*t)+.102*sin(6.*t+.4)+.084*sin(2.*t-1.4);
    float ribs=0.92*sin(3.*t+.17)+.114*sin(6.*t+.77)+.05*sin(4.*t);
    float head=.93*sin(3.*t-.19)+.106*sin(6.*t-.32)+.066*sin(2.*t-1.75);
    float drift=.78*sin(t+.18)+.36*sin(2.*t-.74);
    // One smooth, slightly deeper inhalation gives the finished silhouette weight.
    float breath=(1.-calm)*bell((elapsedSec-5.28)/.65);
    chest+=.39*breath;ribs+=.21*breath;head+=.43*breath;
    // Two breaths per 16 s. The rib cage leads the shoulder and then the head.
    float resting=ramp(7.97,10.86,elapsedSec);
    ribs=mix(ribs,respiration(t+.056),resting);
    chest=mix(chest,respiration(t),resting);
    head=mix(head,respiration(t-.097),resting);
    // Wait for the greeting. Transfer the weight to the seated pose before
    // the curtain clears, then keep the same eight-second breath on both sides.
    float settled=ramp(8.68,11.15,elapsedSec);
    vec2 pin=vec2(1191.3,188.4);
    if(y<502. && x>1016. && x<1368.){
        float scalp=(1.-ramp(239.,307.,y))*gate(1044.,1066.,1191.,1238.,x)*ramp(126.,161.,y);
        float neck=gate(1036.,1111.,1183.,1220.,x)*gate(157.,195.,286.,434.,y);
        vec2 breathe=vec2(-.74*chest+drift*.44,-2.49*chest+.16*drift);
        vec2 lift=vec2(-.68*head+drift*.50,-2.42*head+.15*drift);
        vec2 nod=turn(p-vec2(1161.,284.))*(.0053*sin(t-.47)+.0038*head);
        // Rotate the skull as one small rigid part around the nape. Taper the
        // load along the upper arm before the two planted hands and the seat.
        vec2 thorax=vec2(.52*drift-1.14*chest,-4.72*chest);
        vec2 skull=vec2(.68*drift-.72*head,-4.28*head)
                  +turn(p-vec2(1162.,282.))*(.0091*head+.0052*sin(t-.47));
        float face=gate(1040.,1068.,1199.,1245.,x)*gate(134.,161.,266.,312.,y);
        float back=gate(1041.,1103.,1186.,1241.,x)*gate(171.,205.,328.,425.,y);
        offset+=mix(mix(neck*breathe,lift+nod,scalp),mix(back*thorax,skull,face),resting);
        // Rotate around the hips, carrying the shoulder and collar together.
        // The nape leads the head by a fraction of a second. Keep the jaw,
        // ears and hairpin on one rigid transform, with no scaling of the face.
        float spine=gate(1055.,1105.,1192.,1234.,x)*(1.-ramp(314.,423.,y));
        float hinge=gate(1042.,1070.,1202.,1252.,x)*(1.-ramp(255.,309.,y));
        vec2 roll=turn(p-vec2(1153.,411.))*(-.014*chest);
        vec2 upper=roll+vec2(-.72*ribs,-2.16*chest-.40*ribs);
        vec2 chin=vec2(-2.24*head,-2.85*head)
                 +turn(p-vec2(1162.,282.))*(.0056*head+.0033*sin(t-.78));
        offset+=settled*ramp(125.,161.,y)*mix(upper*spine,chin,hinge);
        // The ear follows the in-breath a fraction late. Its base stays on the skull.
        float catchLight=crest(2.*t-.37,14.)-.53*crest(2.*t-.69,15.);
        float ear=gate(1093.,1105.,1120.,1139.,x)*gate(162.,176.,190.,214.,y);
        offset+=ear*turn(p-vec2(1121.,211.))*(.055*catchLight+.013*sin(3.*t-.52));
        float rib=local(p-vec2(1126.,342.),vec2(26.,39.));
        offset+=vec2(-1.73,-.60)*ribs*rib;
        offset+=vec2(.31,-.70)*chest*local(p-vec2(1176.,309.),vec2(21.,31.));
        float fringe=local(p-vec2(1125.,279.),vec2(13.,24.));
        offset+=fringe*vec2(2.61*sin(3.*t-.7)+.71*sin(5.*t),1.24*sin(2.*t));
        // Three bundles, with increasing travel and delayed bending down the shaft.
        float lengthAlong=ramp(221.,366.,y);
        float inner=1184.+.142*max(0.,y-285.);
        float lock=ramp(inner-9.,inner+21.,x)*(1.-ramp(1316.,1350.,x));
        float edge=472.-max(0.,x-1245.)*.413;
        float release=1.-ramp(edge-62.,edge+1.,y);
        float flex=lengthAlong*lock*release;
        float u=(y-243.)*.0114;
        float outer=ramp(1211.+.293*(y-310.),1241.+.293*(y-310.),x);
        float wave=sin(2.*t-u+.64)+.28*sin(3.*t-u*1.38+.64)+.13*sin(5.*t-2.1*u+.42);
        float veil=sin(2.*t-u-.23)+.31*sin(3.*t-1.64*u-.29)+.11*cos(5.*t-u*1.94);
        // A wind front bends the outer locks first. Delay and attenuate it in the underlayer.
        float hlock=gate(1190.,1215.,1298.,1335.,x)*gate(249.,318.,387.,460.,y);
        float trail=sin(hairTime-u*1.46+x*.013)+.27*sin(t*3.-u*1.27+.44);
        float sway=mix(7.6*veil,13.2*wave,outer)+2.14*drift;
        float cascade=bell((elapsedSec-3.03-.005*(y-219.))/.78);
        sway+=liftWind*(9.65*cascade+4.3*sin(hairTime-u*1.35));
        float breeze=crest(t-1.37-u*.68,4.)-.43*crest(t-2.36-u*.75,5.);
        sway*=1.-.19*calm;
        sway+=calm*breeze*(2.35+3.15*outer);
        // The wave peaks at the middle of the lock. The free tuft turns
        // after its root. Keep the painted junction with the moon pinned.
        float tow=respiration(t-.06-.087*u);
        float feather=sin(2.*t-1.79*u+.38)+.24*sin(4.*t-2.17*u);
        sway+=resting*(3.6*feather+3.11*tow+.72*drift);
        // A broad bend reaches the outside first. At the seat only the tips
        // drift. Drive the low-frequency motion through the painted locks
        // rather than relying on a few subpixel highlights after downsampling.
        float along=ramp(238.,425.,y);
        float air=2.*t+.62-2.14*along+.19*sin(t-.73);
        float lean=sin(air)+.21*sin(2.*air-.67);
        float recoil=sin(air-1.19);
        float canopy=gate(1171.,1204.,1290.,1353.,x)*gate(220.,300.,358.,461.,y);
        vec2 comb=vec2(5.4*lean+2.9*recoil,-3.3*lean-1.6*tow);
        offset+=settled*canopy*comb;
        float ripple=1.33*sin(4.*t-u*2.+x*.064);
        offset+=flex*vec2(sway+ripple,-.28*sway+2.46*sin(2.*t-u-.88));
        offset+=hlock*vec2(3.85*trail,-1.96*trail)*(.93-.28*calm);
        float ends=gate(1212.,1256.,1304.,1318.,x)*gate(352.,400.,427.,451.,y);
        offset+=ends*vec2(2.54,-2.81)*sin(3.*t-u*1.69-.52);
        offset*=1.-ramp(216.,236.5,length(p-vec2(1157.,263.6)))*ramp(1248.,1290.,x)*ramp(369.,428.,y);
        float tip=lock*lengthAlong*(1.-release)*(1.-ramp(edge-12.,edge-3.,y));
        offset+=tip*vec2(1.2,-.7)*sin(2.*t-1.53);
        offset*=1.-gate(1184.,1202.,1259.,1275.,x)*ramp(449.,468.,y);
        shine+=flex*(.077*sin(t*2.-u*2.15+x*.035)+.032*sin(t*3.-u));
        shine+=.035*chest*rib;
        shine+=resting*(.14*ribs*neck+.165*feather*flex);
        halo+=resting*.026*(1.+tow)*local(p-vec2(1190.,304.),vec2(58.,121.));
        float blink=crest(2.*t-.66,5.)*.64+crest(3.*t+1.64,8.)*.34;
        shine+=local(p-pin,vec2(14.))*blink*.57;
        halo+=blink*(.17*local(p-pin,vec2(9.))+.034*local(p-pin,vec2(25.)));
    }

    // The small pendulum has a fixed attachment on the underside of the crescent.
    if(y>514. && x>1210.){
        float pendant=gate(1239.,1252.,1274.,1282.,x)*gate(520.,545.,605.,632.,y);
        float angle=.050*sin(t*3.-1.1)+.018*sin(t*2.-.52)+.017*sin(t*4.+.9);
        offset+=pendant*turn(p-vec2(1263.6,524.))*angle;
        shine+=.22*pendant*crest(3.*t+1.,7.);
    }
    if(y>426.){
        float ground=1.-ramp(709.,786.,y);
        
        float chi=(1010.-x)*.0075;
        float gust=sin(2.*t-chi)+.36*sin(3.*t-.7-chi*1.27)+.17*sin(t-chi*.56);
        // A hanging thread starts at the calf ornament and fans out into two fine arcs.
        float split=1.-ramp(330.,422.,x);
        
        
        
        float threadCut=672.-26.*bell((x-510.)/83.)+25.*ramp(555.,747.,x);
        float thread=gate(114.,222.,880.,997.,x)*gate(429.,470.,threadCut-52.,threadCut+25.,y);
        float flown=sin(2.*t-chi*.93-.4)+.36*sin(t-chi*.56)+.15*cos(4.*t-chi*1.61);
        float tipDrift=gate(306.,361.,400.,470.,x)*ramp(525.,615.,y);
        vec2 cord=thread*vec2((5.9+split*3.2)*sin(2.*t-chi*.8-1.4)+tipDrift*5.0*gust, (9.7+split*3.2)*flown+tipDrift*3.35*sin(3.*t-.55));
        offset+=cord;
        // Fine fabric moves in delayed waves. Above the floor each panel has its own phase.
        float carrier=gate(-9.,44.,837.,1001.,x);
        float clothTop=mix(594.,666.,ramp(175.,754.,x))-ramp(780.,967.,x)*122.;
        float train=carrier*ground*ramp(clothTop-56.,clothTop+22.,y);
        float back=ramp(687.,772.,y);
        float sail=(1.-back)*(.81*sin(2.*t-chi-1.05)+.38*cos(t-.71*chi+.85)+.17*sin(4.*t-1.94*chi))+
                   back*(.47*sin(2.*t-chi*.85-1.55)+.28*sin(3.*t-1.64*chi+1.36));
        float bight=local(p-vec2(559.,674.),vec2(113.,57.));
        float curl=local(p-vec2(172.,668.),vec2(117.,64.));
        vec2 sheet=vec2((7.3+4.*bight)*cos(2.*t-chi*.91-.8)+2.1*sin(3.*t-chi*1.27),
            (10.5+3.8*bight+4.8*curl)*sail);
        sheet+=vec2(2.75*sin(t*3.-chi*1.58),2.1*gust)*sin(y*.044+chi*.45);
        offset+=train*(1.-thread)*sheet;
        float swell=crest(t-chi*.61-1.86,3.8)-.4*crest(t-chi*.61-2.77,4.);
        offset+=vec2(1.38,-3.3)*swell*train*calm*(1.-thread);
        // A front underneath the train lifts a fold, then lets it sink.
        float wake=elapsedSec-4.35-.00098*(941.-x);
        float rise=bell(wake/.22)-.42*bell((wake-.36)/.31);
        offset+=vec2(-2.7,-9.2)*rise*train*(1.-thread);
        offset+=vec2(1.53,-2.86)*respiration(t-.16-.054*chi)*train*calm*(1.-thread);
        float low=ramp(605.,684.,y)*(1.-ramp(760.,790.,y))*ramp(1.,39.,x)*(1.-ramp(538.,884.,x));
        offset+=low*vec2(2.4*sin(3.*t-chi*1.77),1.1*cos(2.*t-chi*.88));
        // Keep both sides of the calf fixed even where luminous folds cross it.
        float legX=1009.-.505*(y-510.);
        float leg=gate(886.,929.,1015.,1054.,x)*gate(458.,504.,690.,734.,y)*bell((x-legX)/36.);
        offset*=1.-leg;
        float skirt=gate(899.,1067.,1306.,1340.,x)*gate(478.,590.,726.,788.,y);
        float tail=gate(1164.,1227.,1326.,1364.,x)*gate(584.,667.,737.,780.,y);
        float drape=(y-490.)*.014;
        float lag=sin(2.*t-drape+x*.014)+.27*sin(3.*t-drape*1.43-.23);
        offset+=skirt*vec2(4.08*lag,1.95*cos(2.*t-drape-.73));
        offset+=tail*vec2(4.74*cos(2.*t-drape),3.98*sin(2.*t-drape-.51));
        float memory=gate(24.,128.,1345.,1433.,x)*gate(521.,625.,775.,797.,y);
        shine+=memory*(.056*cos(2.*t-chi-.025*y)+.099*crest(t-chi*.93-2.,9.));
        shine+=.16*thread*crest(2.*t-chi*.86,4.);
    }
    // Trace light around the rim in polar coordinates. The crescent itself is rigid.
    if(x>894. && y<560.){
        vec2 v=p-vec2(1162.,282.);
        float theta=atan(v.y,v.x);
        float visible=max(ramp(1260.,1320.,x),1.-ramp(161.,194.,y));
        float radial=gate(194.,222.,277.,311.,length(v))*visible;
        float left=gate(907.,945.,992.,1012.,x)*gate(366.,406.,479.,491.,y);
        float band=crest(1.18*theta-t+.4,6.9);
        float rim=crest(1.18*theta-t+.4,39.);
        float cycle=cos(1.18*theta-t+.4);
        shine+=(radial+left)*(.042*cycle+.126*band+.046*rim-.022);
        halo+=radial*bell((length(v)-248.)/27.)*(.022*band+.009*rim);
    }
    // Settled cloth moves less than the body. Keep the floor, leg and moon pinned.
    offset*=1.-calm*.35*ramp(500.,705.,y);
    // Ease out of the original greeting as the desktop is revealed.
    float rest=ramp(9.25,11.12,elapsedSec);
    if(rest>0.){
        float u=clamp((elapsedSec-8.)/3.2,0.,1.);
        float atRest=(elapsedSec-.8*u*u*u*(1.-.5*u))*6.28318530718/12.;
        offset=mix(offset,poseAtRest(p,atRest),rest);
        float skin=gate(1046.,1090.,1184.,1225.,x)*gate(145.,194.,360.,430.,y);
        shine*=1.-rest*(.28+.60*skin);
        halo*=1.-rest*(.17+.37*skin);
    }
    sourcePoint=p;
    lighting=vec2(shine,halo)*strength;
    vec2 pos=(p+strength*offset)/BOUNDS;
    gl_Position=vec4(2.*pos.x-1.,2.*pos.y-1.,0.,1.);
}
