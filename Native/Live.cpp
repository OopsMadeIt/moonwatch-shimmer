#include <cstdio>
#include <cmath>
#include <vector>
#include <string>
#include <filesystem>
#include <fstream>
#include <iterator>
#include <algorithm>
#include <stdexcept>
#include <memory>
#include <cstring>
#include "../Renderer/guide.h"
#include "../Renderer/ribbons.h"
#include "../Renderer/silk.h"
using namespace std;
#include "engrave.h"
using H=void*;using U=unsigned;using I=int;using B=unsigned char;
extern "C" {
H eglGetDisplay(H);H eglGetProcAddress(const char*);
I eglInitialize(H,I*,I*);I eglGetError();I eglChooseConfig(H,const I*,H*,I,I*);H eglCreateContext(H,H,H,const I*);H eglCreatePbufferSurface(H,H,const I*);I eglMakeCurrent(H,H,H,H); I eglTerminate(H); I eglDestroyContext(H,H);I eglDestroySurface(H,H);
void glTexSubImage2D(U,I,I,I,I,I,U,U,const void*);void glActiveTexture(U);void glUniform1i(I,I);void glUniform2f(I,float,float);void glDisable(U);U glGetError();const B* glGetString(U);U glCreateShader(U);void glShaderSource(U,I,const char* const*,const I*);void glCompileShader(U);void glGetShaderiv(U,U,I*);void glGetShaderInfoLog(U,I,I*,char*);U glCreateProgram();void glAttachShader(U,U);void glLinkProgram(U);void glGetProgramiv(U,U,I*);void glGetProgramInfoLog(U,I,I*,char*);void glUseProgram(U);
void glGenTextures(I,U*);void glBindTexture(U,U);void glTexParameteri(U,U,I);void glTexImage2D(U,I,I,I,I,I,U,U,const void*);void glGenBuffers(I,U*);void glBindBuffer(U,U);void glBufferData(U,long long,const void*,U);void glViewport(I,I,I,I);I glGetUniformLocation(U,const char*);void glUniform1f(I,float);void glDrawElements(U,I,U,const void*);void glReadPixels(I,I,I,I,U,U,void*);
void glGetProgramBinary(U,I,I*,U*,void*);void glProgramBinary(U,U,const void*,I);void glProgramParameteri(U,U,I);
}
static void need(bool test,const string& why){if(!test)throw runtime_error(why);}
static string load(const filesystem::path& p){
    ifstream f(p,ios::binary|ios::ate);need(bool(f),"input missing");
    auto n=f.tellg();need(n>0 && n<128*1024*1024,"size");
    string s(size_t(n),0);f.seekg(0);f.read(s.data(),n);need(bool(f),"read");return s;
}
#include "atlas.h"
struct Live {
    filesystem::path dir;
    H display=nullptr,cx=nullptr,cfg=nullptr,surf=nullptr;
    int width=0,height=0,tw=0,th=0,indexCount=0;
    U prog=0,gems=0,type=0;
    I clockLoc,phaseLoc,speechLoc,cueStart,cueFade,cueStyle,dims,typeAt;
    static constexpr int W=1456,Ht=816;
    LightTable silk;
    string gpu;
    ~Live(){
        if(display){
            eglMakeCurrent(display,nullptr,nullptr,nullptr);
            if(surf)eglDestroySurface(display,surf);
            if(cx)eglDestroyContext(display,cx);
            eglTerminate(display);
        }
    }
    void resize(int w,int h){
        if(w==width&&h==height&&surf)return;
        need(w>=1&&h>=1&&w<=12288&&h<=8192&&1LL*w*h<=36000000,"oversized viewport");
        const I size[]={0x3057,w,0x3056,h,0x3038};
        H next=eglCreatePbufferSurface(display,cfg,size);need(next,"surface");
        if(!eglMakeCurrent(display,next,next,cx)){eglDestroySurface(display,next);throw runtime_error("context");}
        if(surf)eglDestroySurface(display,surf);
        surf=next;width=w;height=h;glViewport(0,0,w,h);
    }
    filesystem::path shimmer(const char* ext)const{
        return dir.parent_path()/(dir.filename().string()+"-179"+ext);
    }
    U shader(string file,U stage){
        auto s=load(stage==0x8b30 ? shimmer(".frag") : dir/file);
        if(stage==0x8b30){
            string marker="// @moonlight";
            s.replace(s.find(marker),marker.size(),load(dir/"moonlight.glsl"));
        }
        const char* p=s.c_str();U sh=glCreateShader(stage);
        glShaderSource(sh,1,&p,nullptr);glCompileShader(sh);int ok=0;glGetShaderiv(sh,0x8b81,&ok);
        if(!ok){char msg[8192]={};glGetShaderInfoLog(sh,sizeof msg,nullptr,msg);throw runtime_error(file+" "+msg);}
        return sh;
    }
    U tex(int n,const char* key,int w,int h,const void* bytes,bool raw=false){
        glActiveTexture(0x84c0+n);U t;glGenTextures(1,&t);glBindTexture(3553,t);
        for(U p:{10241U,10240U})glTexParameteri(3553,p,raw?9728:9729);
        for(U p:{10242U,10243U})glTexParameteri(3553,p,33071);
        glTexImage2D(3553,0,raw?0x8814:0x1908,w,h,0,0x1908,raw?0x1406:0x1401,bytes);
        glUniform1i(glGetUniformLocation(prog,key),n);
        return t;
    }
    void init(const wchar_t* p,bool bake){
        dir=p;
        auto platform=(H(*)(I,H,const I*))eglGetProcAddress("eglGetPlatformDisplayEXT");
        I options[]={0x3203,0x3208,0x3038};
        display=platform?platform(0x3202,nullptr,options):eglGetDisplay(nullptr);
        need(display&&eglInitialize(display,nullptr,nullptr),"D3D11 offscreen");
        I attrs[]={0x3033,1,0x3040,0x40,0x3024,8,0x3023,8,0x3022,8,0x3021,8,0x3038},count=0;
        need(eglChooseConfig(display,attrs,&cfg,1,&count)&&count==1,"config");
        I ctx[]={0x3098,3,0x3038};
        cx=eglCreateContext(display,cfg,nullptr,ctx);need(cx,"EGL 3");
        resize(32,32);gpu=(const char*)glGetString(0x1f01);
        prog=glCreateProgram();int ok=0;
        if(!bake&&filesystem::exists(shimmer(".bin"))){
            auto blob=load(shimmer(".bin"));U format;
            if(blob.size()>4){memcpy(&format,blob.data(),4);glProgramBinary(prog,format,blob.data()+4,int(blob.size()-4));glGetProgramiv(prog,0x8b82,&ok);}
            if(!ok){glGetError();prog=glCreateProgram();}
        }
        if(!ok){
            glAttachShader(prog,shader("live.vert",0x8b31));glAttachShader(prog,shader("live.frag",0x8b30));
            glProgramParameteri(prog,0x8257,1);glLinkProgram(prog);glGetProgramiv(prog,0x8b82,&ok);
            if(!ok){char msg[8192]={};glGetProgramInfoLog(prog,sizeof msg,nullptr,msg);throw runtime_error(msg);}
            if(bake){
                int n=0;glGetProgramiv(prog,0x8741,&n);
                if(n>0){vector<B> v(n);U format;int got=0;glGetProgramBinary(prog,n,&got,&format,v.data());
                    if(got>0){ofstream f(shimmer(".bin"),ios::binary);f.write((const char*)&format,4);f.write((const char*)v.data(),got);}}
            }
        }else gpu+=" [program cache]";
        glUseProgram(prog);glDisable(0x0bd0);
        {auto art=load(dir/"source.rgba");need(art.size()==4*W*Ht,"art size");
        tex(0,"art",W,Ht,art.data());}
        if(bake&&!filesystem::exists(dir.parent_path()/"guide.bin")){
            ofstream f(dir.parent_path()/"guide.bin",ios::binary);
            auto put=[&](const auto& data){f.write((const char*)data.data(),data.size());};
            put(guides(W,Ht));put(guides(W,Ht,true));put(wand(W,Ht).tex);put(train(W,Ht).tex);need(bool(f),"guide write");
        }
        // Upload one plane at a time. No four-plane CPU copy during setup.
        {
            ifstream f(dir.parent_path()/"guide.bin",ios::binary|ios::ate);
            constexpr int plane=4*W*Ht;
            need(f&&f.tellg()==streamoff(4*plane),"invalid guides");
            f.seekg(0);vector<B> buf(plane);
            auto send=[&](int unit,const char* key){
                f.read((char*)buf.data(),plane);need(bool(f),"guide read");
                tex(unit,key,W,Ht,buf.data());
            };
            send(1,"cues");send(6,"embroidery");send(2,"coil");send(3,"trainMap");
        }
        auto edges=engraving();tex(4,"edges",1024,int(edges.size()/4096),edges.data(),true);
        type=tex(5,"lettering",1,1,nullptr);
        gems=tex(7,"jewels",W,Ht,nullptr);
        if(bake&&!filesystem::exists(dir.parent_path()/"silk.bin")){
            Silk stitches(W,Ht);
            silk.bake(dir.parent_path()/"silk.bin",190,402,stitches);
        }
        silk.open(dir.parent_path()/"silk.bin");
        glUniform1f(glGetUniformLocation(prog,"strength"),1.f);
        speechLoc=glGetUniformLocation(prog,"speechSec");cueStart=glGetUniformLocation(prog,"cueStart");
        cueFade=glGetUniformLocation(prog,"cueFade");
        cueStyle=glGetUniformLocation(prog,"cueStyle");
        need(min({speechLoc,cueStart,cueFade,cueStyle})>=0,"17.5 shader required");
        clockLoc=glGetUniformLocation(prog,"elapsedSec");phaseLoc=glGetUniformLocation(prog,"phase");
        dims=glGetUniformLocation(prog,"screenSize");typeAt=glGetUniformLocation(prog,"typeOrigin");
        vector<U> mesh;
        for(int j=0;j<204;j++)for(int i=0;i<364;i++){U n=j*365+i;mesh.insert(mesh.end(),{n,n+1,n+365,n+365,n+1,n+366});}
        U ibo;glGenBuffers(1,&ibo);glBindBuffer(34963,ibo);glBufferData(34963,mesh.size()*sizeof(U),mesh.data(),35044);
        indexCount=int(mesh.size());need(glGetError()==0,"asset upload");
    }
    void render(int w,int h,int slot,B* out,B* txt,int x,int y,int a,int b,const float* line){
        resize(w,h);glUniform2f(dims,float(w),float(h));
        // 60 Hz wall time drives the voice, glyphs and all continuous motion.
        // Only the transition envelope is spread over the extended dialogue.
        const double wall=slot/60.,u=clamp((wall-8.)/3.2,0.,1.);
        auto ease=[](double x){
            double q=clamp(x/.60,0.,1.);
            return .60*q*q*q*(1.-.5*q)+max(0.,x-.60);
        };
        const double t=wall-(5./6.1)*(ease(wall-6.90)-ease(wall-13.00));
        glUniform1f(speechLoc,float(wall));
        glUniform2f(cueStart,line[0],line[1]);
        glUniform2f(cueFade,line[2],line[3]);
        glUniform2f(cueStyle,line[4],line[5]);
        double angle=wall-.25*(3.2*(u*u*u-.5*u*u*u*u)+max(0.,wall-11.2));
        glUniform1f(phaseLoc,float(angle*6.2831853071795864769/12.));glUniform1f(clockLoc,float(t));
        if(slot>=190&&slot<402){
            glActiveTexture(0x84c7);glBindTexture(3553,gems);
            auto rgba=silk.at(slot);
            // Two fixed sizes keep D3D staging reuse bounded. Future artwork
            // crossing row 352 takes the full texture path, including erasure.
            const int y0=silk.uploadStart<352?0:352;
            if(silk.uploadEnd>silk.uploadStart)
                glTexSubImage2D(3553,0,0,y0,W,Ht-y0,0x1908,0x1401,rgba+y0*W);
        }
        if(txt&&a>0&&b>0){
            glActiveTexture(0x84c5);glBindTexture(3553,type);
            if(tw!=a||th!=b){glTexImage2D(3553,0,0x1908,a,b,0,0x1908,0x1401,txt);tw=a;th=b;}
            else glTexSubImage2D(3553,0,0,0,a,b,0x1908,0x1401,txt);
            glUniform2f(typeAt,float(x),float(y));
        }else if(!tw)glUniform2f(typeAt,-50000.f,-50000.f);
        glDrawElements(4,indexCount,0x1405,nullptr);
        glReadPixels(0,0,w,h,0x1908,0x1401,out);need(glGetError()==0,"draw");
    }
};
static thread_local string diagnostic;
extern "C" __declspec(dllexport) Live* VectorOpen(const wchar_t* dir,I bake){
    try{auto v=make_unique<Live>();v->init(dir,bake!=0);diagnostic=v->gpu;return v.release();}
    catch(const exception& e){diagnostic=e.what();return nullptr;}
}
extern "C" __declspec(dllexport) void VectorClose(Live* v){delete v;}
extern "C" __declspec(dllexport) const char* VectorInfo(){return diagnostic.c_str();}
extern "C" __declspec(dllexport) int VectorFrame(Live* v,int w,int h,int id,B* dst,int bytes,B* glyph,int x,int y,int a,int b,const float* line){
    if(!line||!v||!dst||w<=0||h<=0||w>12288||h>8192||1LL*w*h*4>bytes||id<0||id>=972)return 1;
    try{v->render(w,h,id,dst,glyph,x,y,a,b,line);return 0;}
    catch(const exception& e){diagnostic=e.what();return 2;}
}