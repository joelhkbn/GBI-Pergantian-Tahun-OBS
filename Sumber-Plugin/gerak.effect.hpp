// SPDX-License-Identifier: GPL-2.0-or-later
#pragma once
static const char *effect_source = R"OBS(
uniform float4x4 ViewProj;
uniform texture2d scene_a;
uniform texture2d scene_b;
uniform texture2d live;
uniform float4 panel;
uniform float4 params;
uniform float4 crop;
sampler_state linearSampler {
    Filter = Linear;
    AddressU = Clamp;
    AddressV = Clamp;
};
struct VertData { float4 pos : POSITION; float2 uv : TEXCOORD0; };
VertData VS(VertData v_in)
{
    VertData o;
    o.pos = mul(float4(v_in.pos.xyz,1.0),ViewProj);
    o.uv = v_in.uv;
    return o;
}
float4 PS(VertData v_in) : TARGET
{
    float2 p = v_in.uv;
    float t = params.x;
    float style = params.y;
    float mode = params.z;
    float strength = params.w;
    float u = t*t*(3.0-2.0*t);
    float4 a = scene_a.Sample(linearSampler,p);
    float4 b = scene_b.Sample(linearSampler,p);
    float4 gold = float4(1.0,0.59,0.145,1.0);
    float4 pearl = float4(1.0,0.88,0.56,1.0);
    if (t<=0.00001) return a;
    if (t>=0.99999) return b;

    if (style>2.5) {
        // Iris. Two concentric rims with a moving reflection.
        float2 q = (p-0.5)*float2(1.26,1.0);
        float d = length(q)+0.092-0.99*u;
        float gleam = 0.5+0.5*sin(11.0*q.y+5.0*q.x-10.0*u);
        float4 color = lerp(b,a,smoothstep(-0.002,0.002,d));
        float edge = abs(d);
        float4 rim = lerp(gold,pearl,gleam);
        color = lerp(color,float4(0.085,0.009,0.046,1.0),0.82*(1.0-smoothstep(0.008,0.025,edge)));
        color = lerp(color,rim,strength*(1.0-smoothstep(0.002,0.005,edge)));
        color = lerp(color,rim,strength*0.83*(1.0-smoothstep(0.0008,0.002,abs(d-0.034))));
        color.rgb += rim.rgb*(0.34*strength*exp(-47.0*edge));
        return color;
    }
    if (style>1.5) {
        // Pita Emas. The leading and trailing bevels have different widths.
        float d = p.x+0.22*p.y+0.27-1.76*u;
        float glint = 0.5+0.5*cos(5.7*p.y-12.0*u+21.0*d);
        float4 wine = lerp(float4(0.029,0.003,0.024,1.0),float4(0.25,0.013,0.045,1.0),glint);
        float4 satin = lerp(float4(0.39,0.14,0.021,1.0),pearl,glint);
        float4 band = lerp(wine,satin,strength*smoothstep(0.075,0.078,d));
        band = lerp(band,pearl,strength*(1.0-smoothstep(0.001,0.003,abs(d+0.111))));
        band = lerp(band,gold,strength*(1.0-smoothstep(0.002,0.005,abs(d-0.044))));
        float4 color = lerp(b,a,step(0.0,d));
        color = lerp(band,color,smoothstep(0.145,0.148,abs(d)));
        color = lerp(color,satin,strength*(1.0-smoothstep(0.005,0.007,abs(d+0.173))));
        color.rgb += gold.rgb*0.23*strength*exp(-58.0*abs(d-0.146));
        return color;
    }

    if (mode>0.5 && mode<2.5) {
        // Sumber bersama. Reframe the original pixels, never stretch the image.
        float2 r = (p-panel.xy)/panel.zw;
        float2 uv = (r-0.5)*crop.xy+0.5;
        float4 src = live.Sample(linearSampler,uv);
        float2 inset = min(r,1.0-r)*panel.zw*float2(1.778,1.0);
        float border = min(inset.x,inset.y);
        float4 base = mode<1.5 ? b : a;
        float4 color = lerp(base,src,step(0.0,border)*step(0.0,min(min(uv.x,uv.y),min(1.0-uv.x,1.0-uv.y))));
        float pulse = 4.0*u*(1.0-u);
        color = lerp(color,gold,pulse*strength*(1.0-smoothstep(0.0009,0.0025,abs(border))));
        color.rgb += gold.rgb*(0.14*pulse*strength*exp(-90.0*abs(border)));
        color = lerp(a,color,smoothstep(0.0,0.126,t));
        return lerp(color,b,smoothstep(0.874,1.0,t));
    }
    if (mode>2.5) {
        // Shared camera stays still when both scenes are full screen.
        float k = p.x+0.1*p.y-1.24*u+0.07;
        return lerp(b,a,smoothstep(-0.065,0.065,k));
    }
    if (style<0.5) {
        float split = p.x+u-1.0;
        float4 x = scene_a.Sample(linearSampler,p+float2(u,0.0));
        float4 y = scene_b.Sample(linearSampler,p-float2(1.0-u,0.0));
        return lerp(lerp(x,y,step(0.0,split)),gold,strength*(1.0-smoothstep(0.001,0.002,abs(split)))*4.0*u*(1.0-u));
    }
    float arc = p.x+0.21*(p.y-0.5)*(p.y-0.5)+0.11*p.y-1.32*u+0.08;
    float4 back = scene_a.Sample(linearSampler,(p-0.5)*(1.0-0.085*u)+0.5);
    float4 front = scene_b.Sample(linearSampler,(p-0.5)*(0.915+0.085*u)+0.5);
    float4 color = lerp(front,back,smoothstep(-0.048,0.048,arc));
    color.rgb += gold.rgb*strength*0.19*exp(-47.0*abs(arc));
    return color;
}
technique Draw
{
    pass {
        vertex_shader = VS(v_in);
        pixel_shader = PS(v_in);
    }
}
)OBS";
