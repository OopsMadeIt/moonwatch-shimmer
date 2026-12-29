#define NOMINMAX
#include <windows.h>
#include <d2d1.h>
#include <dwrite.h>
#include <algorithm>
#include <new>
template<class T> void drop(T*& p){if(p){p->Release();p=nullptr;}}
struct Stage {
 ID2D1Factory* factory=nullptr;
 ID2D1HwndRenderTarget* surface=nullptr;
 ID2D1Bitmap* image=nullptr;
 ID2D1Bitmap* edge[2]={};
 static constexpr int along=192,depth=32;
 bool vertical=false;
 ID2D1SolidColorBrush* ink=nullptr;
 IDWriteFactory* dw=nullptr;
 IDWriteTextFormat* text=nullptr;
 HWND hwnd;
 UINT w=0,h=0;
 Stage(HWND window):hwnd(window){}
 void reset(){drop(ink);drop(image);drop(edge[0]);drop(edge[1]);drop(surface);w=h=0;}
 ~Stage(){reset();drop(factory);drop(text);drop(dw);}
 // Extend only the ambient colour beyond the film. Sample the outer row or
 // column, attenuating high frequencies faster than the sky's broad glow.
 // No copy of the character/title is stretched into the free area.
 bool extend(const BYTE* pixels,bool topBottom){
  if(vertical!=topBottom){drop(edge[0]);drop(edge[1]);vertical=topBottom;}
  UINT sw=vertical?along:depth,sh=vertical?depth:along;
  BYTE out[along*depth*4];
  for(int side=0;side<2;side++){
   int prefix[along+1][4]={};
   int len=vertical?1456:816;
   for(int i=0;i<along;i++){
    int start=i*len/along,stop=(i+1)*len/along;
    int sum[4]={};
    for(int j=start;j<stop;j++){
     const BYTE* p=pixels+(vertical?(side*815*1456+j):(j*1456+side*1455))*4;
     for(int c=0;c<4;c++)sum[c]+=p[c];
    }
    for(int c=0;c<4;c++)prefix[i+1][c]=prefix[i][c]+sum[c]/(stop-start);
   }
   for(int d=0;d<depth;d++){
    float t=float(d)/(depth-1),opacity=(1-t)*(1-t)*(1+2*t);
    int r=int(t*t*48+t*4),k=side?d:depth-1-d;
    for(int i=0;i<along;i++){
     int lo=std::max(0,i-r),hi=std::min(along,i+r+1);
     float f=opacity/(hi-lo);
     BYTE* q=out+4*(vertical?k*along+i:i*depth+k);
     for(int c=0;c<4;c++)q[c]=BYTE((prefix[hi][c]-prefix[lo][c])*f+.5f);
    }
   }
   if(!edge[side]){
    auto ty=D2D1::BitmapProperties(D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM,D2D1_ALPHA_MODE_PREMULTIPLIED),96,96);
    if(FAILED(surface->CreateBitmap(D2D1::SizeU(sw,sh),out,sw*4,ty,&edge[side])))return false;
   }else if(FAILED(edge[side]->CopyFromMemory(nullptr,out,sw*4)))return false;
  }
  return true;
 }
 HRESULT paint(void* pixels,bool day,double t,bool update){
  RECT r={};
  if(!GetClientRect(hwnd,&r))return E_FAIL;
  if(!r.right||!r.bottom)return S_FALSE;
  UINT x=r.right,y=r.bottom;
  if(!factory && FAILED(D2D1CreateFactory(D2D1_FACTORY_TYPE_SINGLE_THREADED,&factory)))return E_FAIL;
  if(!dw && SUCCEEDED(DWriteCreateFactory(DWRITE_FACTORY_TYPE_SHARED,__uuidof(IDWriteFactory),(IUnknown**)&dw))){
   dw->CreateTextFormat(L"Segoe UI",nullptr,DWRITE_FONT_WEIGHT_NORMAL,DWRITE_FONT_STYLE_NORMAL,DWRITE_FONT_STRETCH_NORMAL,13.f,L"en-US",&text);
   if(text){text->SetTextAlignment(DWRITE_TEXT_ALIGNMENT_CENTER);text->SetParagraphAlignment(DWRITE_PARAGRAPH_ALIGNMENT_CENTER);}
  }
  if(!surface){
   auto props=D2D1::RenderTargetProperties(D2D1_RENDER_TARGET_TYPE_DEFAULT,D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM,D2D1_ALPHA_MODE_IGNORE),96,96);
   auto host=D2D1::HwndRenderTargetProperties(hwnd,D2D1::SizeU(x,y),D2D1_PRESENT_OPTIONS_IMMEDIATELY);
   auto hr=factory->CreateHwndRenderTarget(props,host,&surface);if(FAILED(hr))return hr;
   auto ty=D2D1::BitmapProperties(D2D1::PixelFormat(DXGI_FORMAT_B8G8R8A8_UNORM,D2D1_ALPHA_MODE_PREMULTIPLIED),96,96);
   hr=surface->CreateBitmap(D2D1::SizeU(1456,816),pixels,5824,ty,&image);
   if(FAILED(hr)){reset();return hr;}
   surface->CreateSolidColorBrush(D2D1::ColorF(0xffffff),&ink);
   w=x;h=y;update=false;
  }
  if(w!=x||h!=y){
   if(FAILED(surface->Resize(D2D1::SizeU(x,y)))){reset();return D2DERR_RECREATE_TARGET;}
   w=x;h=y;
  }
  if(update&&FAILED(image->CopyFromMemory(nullptr,pixels,5824))){reset();return D2DERR_RECREATE_TARGET;}
  float k=std::min(w/1456.f,h/816.f),dx=(w-1456*k)*.5f,dy=(h-816*k)*.5f;
  bool pad=(dx>.5f||dy>.5f)&&extend(static_cast<const BYTE*>(pixels),dy>dx);
  float fade=std::clamp(float((t-14.2)/1.4),0.f,1.f);
  surface->BeginDraw();
  surface->Clear(day?D2D1::ColorF(0xf7f9fd):D2D1::ColorF(fade*25/255,fade*29/255,fade*39/255));
  if(pad){
   float reach=std::min(190.f,vertical?dy:dx);
   surface->DrawBitmap(edge[0],vertical?D2D1::RectF(0,dy-reach,w,dy):D2D1::RectF(dx-reach,0,dx,h));
   surface->DrawBitmap(edge[1],vertical?D2D1::RectF(0,h-dy,w,h-dy+reach):D2D1::RectF(w-dx,0,w-dx+reach,h));
  }
  surface->DrawBitmap(image,D2D1::RectF(dx,dy,w-dx,h-dy),1,D2D1_BITMAP_INTERPOLATION_MODE_LINEAR);
  if(text&&ink&&t<14.2){
   float a=std::clamp(float((14.2-t)*3),0.f,1.f);
   auto rect=(w<950&&dy<58)?D2D1::RectF(18,19,118,51):D2D1::RectF(w-119.f,19,w-19.f,51);
   ink->SetColor(D2D1::ColorF(day?0xe5ecf8:0x1c273b,.73f*a));
   surface->FillRoundedRectangle(D2D1::RoundedRect(rect,16,16),ink);
   ink->SetColor(D2D1::ColorF(day?0x283d61:0xdce9ff,.96f*a));
   surface->DrawText(L"Skip   \x00B7   Esc",14,text,rect,ink);
  }
  auto hr=surface->EndDraw();if(FAILED(hr))reset();
  return hr;
 }
};
extern "C" __declspec(dllexport) Stage* StageNew(HWND h){return new(std::nothrow) Stage(h);}
extern "C" __declspec(dllexport) int StagePaint(Stage* s,void* p,int day,double t,int refresh){
 if(!s||!p)return E_POINTER;
 auto hr=s->paint(p,day,t,refresh);if(hr==D2DERR_RECREATE_TARGET)hr=s->paint(p,day,t,true);
 return hr;
}
extern "C" __declspec(dllexport) void StageFree(Stage* s){delete s;}
