// SPDX-License-Identifier: GPL-2.0-or-later
#include <obs-module.h>
#include <graphics/vec2.h>
#include <graphics/vec4.h>
#include <atomic>
#include <cmath>
#include <initializer_list>
#include "gerak.hpp"
#include "gerak.effect.hpp"

OBS_DECLARE_MODULE()
MODULE_EXPORT const char *obs_module_description(void) {
    return "GBI Gerak | Geser, Lengkung, Pita Emas, Iris";
}

namespace {
constexpr const char *ids[]={"gbi_geser","gbi_lengkung","gbi_pita","gbi_iris"};
constexpr const char *titles[]={"GBI Geser","GBI Lengkung","GBI Pita Emas","GBI Iris"};
struct State {
    obs_source_t *self;
    int style;
    gs_effect_t *fx{};
    gs_texrender_t *target{};
    std::atomic<float> accent{1.f};
    gs_eparam_t *param(const char *key) {return gs_effect_get_param_by_name(fx,key);}
    void set(const char *key,float x,float y,float w,float h) {
        vec4 value;
        vec4_set(&value,x,y,w,h);
        gs_effect_set_vec4(param(key),&value);
    }
};
void update(void *d,obs_data_t *s){
    static_cast<State*>(d)->accent=static_cast<float>(obs_data_get_double(s,"accent"));
}
void defaults(obs_data_t *s){obs_data_set_default_double(s,"accent",1.0);}
obs_properties_t *properties(void*){
    auto p=obs_properties_create();
    obs_properties_add_float_slider(p,"accent","Intensitas emas",0.0,1.0,0.01);
    return p;
}
void destroy(void *d){
    auto state=static_cast<State*>(d);
    obs_enter_graphics();
    gs_texrender_destroy(state->target);
    gs_effect_destroy(state->fx);
    obs_leave_graphics();
    delete state;
}
template<int K>void *create(obs_data_t *s,obs_source_t *self) {
    State *state=new State{self,K};
    update(state,s);
    obs_enter_graphics();
    char *errors=nullptr;
    state->fx=gs_effect_create(effect_source,"gbi-gerak.effect",&errors);
    if(errors){blog(LOG_WARNING,"[GBI Gerak] %s",errors);bfree(errors);}
    state->target=gs_texrender_create(GS_RGBA,GS_ZS_NONE);
    obs_leave_graphics();
    if(!state->fx || !state->target){
        blog(LOG_ERROR,"[GBI Gerak] Gagal memuat efek");
        destroy(state);
        return nullptr;
    }
    return state;
}

// Sources A and B are retained only during the current render call.
struct SceneRef {
    obs_source_t *source;
    ~SceneRef(){obs_source_release(source);}
    obs_sceneitem_t *item(const char *name) const {
        auto scene=source ? obs_scene_from_source(source) : nullptr;
        return scene ? obs_scene_find_source(scene,name) : nullptr;
    }
};
bool read_panel(obs_sceneitem_t *item,Rect& r) {
    if(!item || !obs_sceneitem_visible(item) || obs_sceneitem_get_alignment(item)!=(OBS_ALIGN_LEFT|OBS_ALIGN_TOP)
       || obs_sceneitem_get_rot(item)!=0) return false;
    vec2 p,b;
    obs_sceneitem_get_pos(item,&p);
    obs_sceneitem_get_bounds(item,&b);
    r={p.x,p.y,b.x,b.y};
    return b.x>1 && b.y>1;
}
struct Panel {
    float mode=0;
    Rect rect{0,0,1,1};
    float sx=1,sy=1;
    gs_texture_t *texture=nullptr;
};
Panel shared_panel(State *state,float t,float width,float height){
    if(state->style>1)return {};
    SceneRef a{obs_transition_get_source(state->self,OBS_TRANSITION_SOURCE_A)};
    SceneRef b{obs_transition_get_source(state->self,OBS_TRANSITION_SOURCE_B)};
    for(const char *name:{"Kamera Firman","HDMI Firman"}) {
        auto ia=a.item(name),ib=b.item(name);
        Rect from,to;
        if(!read_panel(ia,from) || !read_panel(ib,to))continue;
        obs_source_t *src=obs_sceneitem_get_source(ia);
        if(!src || src!=obs_sceneitem_get_source(ib) || !obs_source_enabled(src))continue;
        uint32_t w=obs_source_get_width(src),h=obs_source_get_height(src);
        if(!w||!h)continue;
        Panel result;
        if(std::fabs(from.w-to.w)<0.5f && std::fabs(from.h-to.h)<0.5f){
            result.mode=3;
            return result;
        }
        Rect r=move_panel(from,to,t,state->style==1);
        result.rect={r.x/width,r.y/height,r.w/width,r.h/height};
        result.mode=from.w>to.w ? 1.f : 2.f;
        float aspect=(r.w*h)/(r.h*w);
        bool cover=obs_sceneitem_get_bounds_type(ia)==OBS_BOUNDS_SCALE_OUTER;
        if((aspect<1.f)==cover)result.sx=aspect;else result.sy=1.f/aspect;

        gs_texrender_reset(state->target);
        if(!gs_texrender_begin(state->target,w,h))return {};
        vec4 black;
        vec4_set(&black,0,0,0,1);
        gs_clear(GS_CLEAR_COLOR,&black,0,0);
        gs_ortho(0,(float)w,0,(float)h,-100,100);
        obs_source_video_render(src);
        gs_texrender_end(state->target);
        result.texture=gs_texrender_get_texture(state->target);
        if(result.texture)return result;
    }
    return {};
}
void draw(void *d,gs_texture_t *a,gs_texture_t *b,float t,uint32_t cx,uint32_t cy) {
    State *s=static_cast<State*>(d);
    auto p=shared_panel(s,t,(float)cx,(float)cy);
    bool previous=gs_framebuffer_srgb_enabled();
    gs_enable_framebuffer_srgb(true);
    gs_effect_set_texture_srgb(s->param("scene_a"),a);
    gs_effect_set_texture_srgb(s->param("scene_b"),b);
    gs_effect_set_texture_srgb(s->param("live"),p.texture?p.texture:a);
    s->set("params",t,(float)s->style,p.mode,s->accent.load());
    s->set("panel",p.rect.x,p.rect.y,p.rect.w,p.rect.h);
    s->set("crop",p.sx,p.sy,0,0);
    while(gs_effect_loop(s->fx,"Draw"))gs_draw_sprite(nullptr,0,cx,cy);
    gs_enable_framebuffer_srgb(previous);
}
void video(void *d,gs_effect_t*){obs_transition_video_render(static_cast<State*>(d)->self,draw);}
float mix_a(void*,float t){return 1.f-t;}
float mix_b(void*,float t){return t;}
bool audio(void *d,uint64_t *time,obs_source_audio_mix *buffer,uint32_t mixers,size_t channels,size_t rate){
    return obs_transition_audio_render(static_cast<State*>(d)->self,time,buffer,mixers,channels,rate,mix_a,mix_b);
}
template<int K> void add(){
    obs_source_info i{};
    i.id=ids[K];
    i.type=OBS_SOURCE_TYPE_TRANSITION;
    i.get_name=[](void*)->const char*{return titles[K];};
    i.create=create<K>;
    i.destroy=destroy;
    i.get_properties=properties;
    i.get_defaults=defaults;
    i.update=update;
    i.video_render=video;
    i.audio_render=audio;
    obs_register_source(&i);
}
}
MODULE_EXPORT bool obs_module_load(void){
    add<0>();add<1>();add<2>();add<3>();
    blog(LOG_INFO,"[GBI Gerak] 4 transisi terdaftar");
    return true;
}
