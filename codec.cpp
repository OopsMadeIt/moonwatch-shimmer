#include <tmmintrin.h>
#include <cstdio>
#include <cstdint>
#include <cstring>
#include <vector>
#include <memory>
#include <algorithm>
#define API extern "C" __declspec(dllexport)
extern "C" {
void* ZSTD_createCCtx();size_t ZSTD_freeCCtx(void*);size_t ZSTD_CCtx_setParameter(void*,int,int);
size_t ZSTD_compress2(void*,void*,size_t,const void*,size_t);
void* ZSTD_createDCtx();size_t ZSTD_freeDCtx(void*);
size_t ZSTD_decompressDCtx(void*,void*,size_t,const void*,size_t);unsigned ZSTD_isError(size_t);
}
constexpr int bytes=1456*816*4,frames=972;
const unsigned magic=0x31434c53;
#ifdef SIGNED_INDEX
#include "index.h"
#endif
struct Cache {
 int key=-1;
 bool valid(int frame,size_t n)const{
#ifdef SIGNED_INDEX
  if(key<0 || key>=8||n<8||n!=lengths[key][frame])return false;
  unsigned value;memcpy(&value,encoded.data()+n-4,4);
  return (encoded[4]&4)&&value==checks[key][frame];
#else
  return true;
#endif
 }
 FILE* f=nullptr;void *ctx=nullptr;bool write=false;int at=-1;
 std::vector<unsigned char> last,buf,encoded;
 unsigned sizes[frames+1]={magic};
 ~Cache(){if(ctx){if(write)ZSTD_freeCCtx(ctx);else ZSTD_freeDCtx(ctx);}if(f)fclose(f);}
 bool open(const wchar_t* file,bool wr){
  write=wr;f=_wfopen(file,wr?L"wb":L"rb");if(!f)return false;
  ctx=wr?ZSTD_createCCtx():ZSTD_createDCtx();if(!ctx)return false;
  unsigned maxBlock=0;
  if(wr){
   if(ZSTD_isError(ZSTD_CCtx_setParameter(ctx,100,2))||ZSTD_isError(ZSTD_CCtx_setParameter(ctx,201,1)))return false;
   if(fwrite(sizes,1,sizeof sizes,f)!=sizeof sizes)return false;
   maxBlock=bytes+65536;
  }else{
   if(fread(sizes,1,sizeof sizes,f)!=sizeof sizes||sizes[0]!=magic)return false;
   long long total=sizeof sizes;
   for(int i=1;i<=frames;i++){
    if(!sizes[i]||sizes[i]>bytes+65536)return false;
    total+=sizes[i];maxBlock=std::max(maxBlock,sizes[i]);
   }
   if(_fseeki64(f,0,SEEK_END)!=0||_ftelli64(f)!=total||_fseeki64(f,sizeof sizes,SEEK_SET)!=0)return false;
  }
  last.resize(bytes);buf.resize(bytes);encoded.resize(maxBlock);
  return true;
 }
 bool put(const unsigned char* rgba){
  if(!write||!rgba||at+1>=frames)return false;
  auto g=_mm_setr_epi8(1,-1,1,-1,5,-1,5,-1,9,-1,9,-1,13,-1,13,-1);
  for(int i=0;i<bytes;i+=16){
   auto v=_mm_loadu_si128((const __m128i*)(rgba+i));
   auto d=_mm_sub_epi8(v,_mm_loadu_si128((const __m128i*)(last.data()+i)));
   _mm_storeu_si128((__m128i*)(last.data()+i),v);
   _mm_storeu_si128((__m128i*)(buf.data()+i),_mm_sub_epi8(d,_mm_shuffle_epi8(d,g)));
  }
  size_t n=ZSTD_compress2(ctx,encoded.data(),encoded.size(),buf.data(),bytes);
  if(ZSTD_isError(n)||fwrite(encoded.data(),1,n,f)!=n)return false;
  ++at;sizes[at+1]=unsigned(n);
  if(at==frames-1){
   if(fseek(f,0,SEEK_SET)||fwrite(sizes,1,sizeof sizes,f)!=sizeof sizes||fflush(f))return false;
  }
  return true;
 }
 const void* get(int frame){
  if(write||frame<0||frame>=frames)return nullptr;
  if(frame<at){
   if(_fseeki64(f,sizeof sizes,SEEK_SET))return nullptr;
   at=-1;std::fill(last.begin(),last.end(),0);
  }
  const auto g=_mm_setr_epi8(1,-1,1,-1,5,-1,5,-1,9,-1,9,-1,13,-1,13,-1);
  while(at<frame){
   auto n=sizes[at+2];
   if(fread(encoded.data(),1,n,f)!=n||!valid(at+1,n)||ZSTD_decompressDCtx(ctx,buf.data(),bytes,encoded.data(),n)!=bytes)return nullptr;
   for(int i=0;i<bytes;i+=16){
    auto d=_mm_loadu_si128((const __m128i*)(buf.data()+i));
    auto v=_mm_add_epi8(d,_mm_shuffle_epi8(d,g));
    _mm_storeu_si128((__m128i*)(last.data()+i),_mm_add_epi8(v,_mm_loadu_si128((const __m128i*)(last.data()+i))));
   }
   at++;
  }
  return last.data();
 }
};
#ifndef SIGNED_INDEX
API Cache* CacheOpen(const wchar_t* file,int wr){
 try{auto c=std::make_unique<Cache>();if(c->open(file,wr!=0))return c.release();}catch(...){}
 return nullptr;
}
API int CachePut(Cache* c,const unsigned char* p){return c&&c->put(p);}
API const void* CacheRead(Cache* c,int slot){return c?c->get(slot):nullptr;}
API void CacheClose(Cache* c){delete c;}

API int CacheDiff(Cache* pack,Cache* base,const unsigned char* raw,int frame){
 if(!pack||!base||!raw||!base->get(frame))return 0;
 for(int i=0;i<bytes;i+=16){
  auto x=_mm_xor_si128(_mm_loadu_si128((const __m128i*)(base->last.data()+i)),_mm_loadu_si128((const __m128i*)(raw+i)));
  _mm_storeu_si128((__m128i*)(base->buf.data()+i),x);
 }
 return pack->put(base->buf.data());
}
#else
struct Stream{
 Cache base;std::unique_ptr<Cache> extra;
 bool init(const wchar_t* baseFile,const wchar_t* delta,int id){
  if(id<0||id>=8)return false;
  base.key=id&4;
  if(!base.open(baseFile,false))return false;
  if(id%4){
   extra=std::make_unique<Cache>();extra->key=id;
   if(!extra->open(delta,false))return false;
  }
  return true;
 }
 const void* get(int frame){
  auto raw=base.get(frame);
  if(!raw||!extra)return raw;
  if(!extra->get(frame))return nullptr;
  for(int i=0;i<bytes;i+=16){
   auto v=_mm_xor_si128(_mm_loadu_si128((const __m128i*)(base.last.data()+i)),_mm_loadu_si128((const __m128i*)(extra->last.data()+i)));
   _mm_storeu_si128((__m128i*)(base.buf.data()+i),v);
  }
  return base.buf.data();
 }
};
API Stream* Open176(const wchar_t* base,const wchar_t* patch,int id){
 try{auto h=std::make_unique<Stream>();if(h->init(base,patch,id))return h.release();}catch(...){}
 return nullptr;
}
API const void* Read176(Stream* h,int id){return h?h->get(id):nullptr;}
API void Close176(Stream* h){delete h;}
#endif
