// The audio thread owns voices. The main thread posts immutable one-shots.
// A background service thread opens and closes the default device.
#define MA_NO_RESOURCE_MANAGER
#define MA_NO_ENGINE
#define MA_NO_NODE_GRAPH
#define MA_NO_GENERATION
#define MA_NO_ENCODING
#define MA_NO_FLAC
#define MA_NO_MP3
#define MA_NO_VORBIS
#define MA_ENABLE_ONLY_SPECIFIC_BACKENDS
#define MA_ENABLE_WASAPI
#define MA_ENABLE_DSOUND
#define MA_ENABLE_WINMM
#define MINIAUDIO_IMPLEMENTATION
#include "vendor/miniaudio/miniaudio.h"
#include <atomic>
#include <cmath>
#include <cstring>

#define API extern "C" __declspec(dllexport)
namespace {
constexpr unsigned rate=48000, count=3, capacity=32, maxFrames=rate/2;
struct Sound {
    float data[maxFrames+1];
    unsigned frames;
} sounds[count];
struct Shot {
    unsigned index, epoch;
    float left,right,step,cutoff;
} queue[capacity];
struct Voice {
    Shot shot;
    float position,z,fade;
    bool active;
} voices[6];
std::atomic<unsigned> head(0),tail(0),epoch(1);
std::atomic<int> running(0),restart(0);
ma_device device;
bool opened=false;
float duck=1;
static_assert(std::atomic<unsigned>::is_always_lock_free, "A lock-free voice queue is required");

float limit(float v,float low,float high) {
    return v<low?low:v>high?high:v;
}

void enqueue(const Shot& shot) {
    for(auto& voice: voices) {
        if(voice.active)continue;
        voice=Voice{shot,0,0,1,true};
        return;
    }
    // Reserve room for a condition alert if several lights fire on the same frame.
    if(shot.index==2)for(auto& voice: voices) {
        if(voice.shot.index!=0)continue;
        voice=Voice{shot,0,0,1,true};return;
    }
}
void render(ma_device*,void* output,const void*,ma_uint32 frames) {
    auto dst=static_cast<float*>(output);
    std::memset(dst,0,sizeof(float)*frames*2);
    const unsigned stop=epoch.load(std::memory_order_acquire);
    unsigned r=tail.load(std::memory_order_relaxed),w=head.load(std::memory_order_acquire);
    for(;r!=w;r=(r+1)%capacity) {
        if(queue[r].epoch==stop)enqueue(queue[r]);
    }
    tail.store(r,std::memory_order_release);
    for(unsigned i=0;i<frames;i++) {
        float l=0,rgt=0;
        bool warning=false;
        for(auto& voice: voices)if(voice.active && voice.shot.index==2)warning=true;
        duck+=((warning?.42f:1.f)-duck)*.0019f;
        for(auto& v: voices) {
            if(!v.active)continue;
            const auto& s=v.shot;
            const auto& a=sounds[s.index];
            unsigned pos=static_cast<unsigned>(v.position);
            if(pos>=a.frames || v.fade<=0) {v.active=false;continue;}
            if(s.epoch!=stop)v.fade-=1.f/200;
            float env=limit(v.position/90,0,1)*limit((a.frames-v.position)/240,0,1);
            float sample=a.data[pos]+(v.position-pos)*(a.data[pos+1]-a.data[pos]);
            v.z+=s.cutoff*(sample-v.z);
            sample=v.z*env*v.fade*(s.index==2?1.f:duck);
            l+=sample*s.left;
            rgt+=sample*s.right;
            v.position+=s.step;
        }
        dst[2*i]=limit(l,-.96f,.96f);
        dst[2*i+1]=limit(rgt,-.96f,.96f);
    }
}
void changed(const ma_device_notification* n) {
    if(n->type==ma_device_notification_type_stopped ||
       n->type==ma_device_notification_type_rerouted ||
       n->type==ma_device_notification_type_interruption_ended)restart.store(1);
}
}
API int __cdecl CueLoad(int index,const unsigned char* wave,int size) {
    if(opened || index<0 || index>=count || !wave || size<44 || size>1024*1024)return -1;
    ma_decoder_config cfg=ma_decoder_config_init(ma_format_f32,1,rate);
    cfg.encodingFormat=ma_encoding_format_wav;
    ma_uint64 n=0;
    void* memory=nullptr;
    auto error=ma_decode_memory(wave,size,&cfg,&n,&memory);
    if(error!=MA_SUCCESS || !memory)return error==MA_SUCCESS?-1:error;
    bool valid=n>240 && n<=maxFrames;
    if(valid) {
        auto& dst=sounds[index];
        dst.frames=static_cast<unsigned>(n);
        std::memcpy(dst.data,memory,n*sizeof(float));
        dst.data[n]=0;
    }
    ma_free(memory,nullptr);
    return valid?0:-2;
}
API void __cdecl CueStop() {epoch.fetch_add(1,std::memory_order_release);}
API int __cdecl CuePlay(int index,float pan,float gain,float step,float cutoff) {
    if(running.load(std::memory_order_acquire)==0 || index<0 || index>=count || gain<=0)return 0;
    unsigned w=head.load(std::memory_order_relaxed),next=(w+1)%capacity;
    if(next==tail.load(std::memory_order_acquire))return 0;
    float p=limit(pan,-1,1);
    gain=limit(gain,0,.7f);
    queue[w]=Shot{static_cast<unsigned>(index),epoch.load(std::memory_order_acquire),
        gain*std::sqrt(.5f-.5f*p),gain*std::sqrt(.5f+.5f*p),limit(step,.65f,1.55f),
        1.f-std::exp(-6.2831853f*limit(cutoff,500,20000)/rate)};
    head.store(next,std::memory_order_release);
    return 1;
}
API void __cdecl CueClose() {
    running.store(0,std::memory_order_release);
    if(opened)ma_device_uninit(&device);
    opened=false;
    CueStop();
}
API int __cdecl CueStatus() {
    return restart.load()!=0?-1:running.load();
}
API int __cdecl CueOpen() {
    if(opened)return -1;
    for(const auto& src:sounds)if(src.frames==0)return -2;
    for(auto& v:voices)v.active=false;
    duck=1;
    restart.store(0);
    ma_device_config cfg=ma_device_config_init(ma_device_type_playback);
    cfg.playback.format=ma_format_f32;
    cfg.playback.channels=2;
    cfg.sampleRate=rate;
    cfg.performanceProfile=ma_performance_profile_low_latency;
    cfg.noFixedSizedCallback=MA_TRUE;
    cfg.wasapi.noAutoConvertSRC=MA_TRUE;
    cfg.wasapi.noHardwareOffloading=MA_TRUE;
    cfg.periodSizeInMilliseconds=5;
    cfg.periods=2;
    cfg.dataCallback=render;
    cfg.notificationCallback=changed;
    ma_result result=ma_device_init(nullptr,&cfg,&device);
    if(result!=MA_SUCCESS)return result;
    opened=true;
    result=ma_device_start(&device);
    if(result!=MA_SUCCESS){CueClose();return result;}
    running.store(1,std::memory_order_release);
    return 0;
}
