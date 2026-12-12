#ifndef TIDE_MARINE_DAYLIGHT_INCLUDED
#define TIDE_MARINE_DAYLIGHT_INCLUDED
#include "TidePhotoColor.cginc"

// xyz is the world direction toward the sun; w is the fraction of direct daylight.
float4 _CoastSun;
float _CoastClockOffset;

// Same exponential-squared extinction as the local player's Unity fog. The
// camera retains over 98% transmission through the first five metres of water.
float ReefTransmission(float metres)
{
    float depth=max(0,metres)*.026;
    return exp(-depth*depth);
}
float3 ReefWaterTint(float night,float direct)
{
    return lerp(lerp(float3(.033,.128,.158),float3(.046,.202,.228),direct),
                float3(.0048,.024,.048),night);
}

float2 MarineDrift()
{
    float angle=frac((_Time.y+_CoastClockOffset)/64.0)*6.2831853;
    return float2(sin(angle),cos(angle));
}

float3 UnderwaterSun()
{
    // The ratio of air and seawater refractive indices bends the ray toward the vertical.
    float2 tangent=_CoastSun.xz*.75;
    return float3(tangent.x,sqrt(max(.01,1-dot(tangent,tangent))),tangent.y);
}

float ShaftField(float2 xz,float2 drift)
{
    float2 p=float2(dot(xz,float2(.83,.55)),dot(xz,float2(-.55,.83)));
    float bend=.84*sin(.37*p.y+drift.y)+.34*sin(.82*p.y+drift.x);
    float band=.5+.5*cos(.97*p.x+bend+drift.x*.72);
    float stripes=.5+.5*cos(2.85*p.x+2.9*bend-drift.y*.58);
    return smoothstep(.48,.98,band)*(.35+.65*stripes);
}

float3 WaterColumnLight(float3 eye,float3 hit)
{
    float3 segment=hit-eye;
    float distanceToHit=max(.001,length(segment));
    float3 ray=segment/distanceToHit;
    float span=min(distanceToHit,15.0);
    float3 sun=UnderwaterSun();
    float2 drift=MarineDrift();
    // Sample the light passing through two points on the viewing ray, projected back to the moving surface.
    float3 a=eye+ray*(span*.28), b=eye+ray*(span*.71);
    float2 slope=sun.xz/sun.y;
    float shafts=.5*(ShaftField(a.xz-a.y*slope,drift)+ShaftField(b.xz-b.y*slope,drift));
    float scatter=.22+.78*pow(saturate(dot(ray,sun)),2.5);
    float distant=smoothstep(3.5,17.0,distanceToHit);
    return float3(.095,.18,.145)*shafts*scatter*distant*_CoastSun.w;
}

// Integrate a projected wave over the visible section of a ray.
// sin(x)/x avoids stepping artifacts and tends to 1 for a parallel beam.
float MoonStripe(float mid,float halfChange)
{
    float r=max(.0004,abs(halfChange));
    return .5+.5*cos(mid)*sin(r)/r;
}

// The shaft texture is anchored at the air/water interface. Each eye
// integrates to its own opaque hit, including the submerged side of the waves.
half3 MoonPath(float3 eye,float3 hit,float clarity)
{
    float3 span=hit-eye;
    float dist=max(.0001,length(span));
    float3 v=span/dist;
    float reach=min(dist,17.5);
    float3 moon=UnderwaterSun();
    float2 slope=moon.xz/max(.2,moon.y);
    float2 delta=(v.xz-v.y*slope)*(.5*reach);
    float2 p=eye.xz-eye.y*slope+delta;
    float2 a=MarineDrift();
    float2 roll=float2(.94,.342);
    float bend=.76*sin(.72*dot(p,roll.yx)+a.x)+.63*a.y;
    float u=dot(p,roll)*2.04+bend;
    float du=dot(delta,roll)*2.04;
    float beam=MoonStripe(u,du);
    float fine=MoonStripe(2.3*u+.86*a.x,du*2.3);
    float lanes=beam*(.22+.78*beam)*(.44+.56*fine);
    float glancing=saturate(dot(v,moon));
    float thickness=(1-exp2(-.26*reach))*smoothstep(.0,1.5,-eye.y);
    float tint=.5+.5*sin(.32*p.y-.21*p.x+a.y);
    half3 source=lerp(half3(.012,.046,.104),half3(.007,.11,.138),tint);
    float strength=(.28+.53*glancing+.50*glancing*glancing)*(.60+.40*saturate(v.y+.6));
    half3 shaft=source*lanes*strength*(.34+.66*clarity);
    half3 blue=half3(.0006,.004,.011)*saturate(.58+v.y)*(.74+.26*tint);
    return (shaft+blue)*thickness;
}


// The two energy fields are baked by projecting a 20-wave spectrum onto
// a receiving plane. A small, looping warp carries each through the other.
sampler2D _Wash;
float MoonLace(float2 plane,float2 drift)
{
    float2 uv=plane*float2(.212,.179);
    float2 q=uv+.04*float2(sin(plane.y*.84+drift.x),cos(plane.x*1.23-drift.y));
    float2 r=float2(.83*q.x-.56*q.y,.56*q.x+.83*q.y);
    float a=tex2D(_Wash,q+.094*drift+.028*drift.yx).r;
    float b=tex2D(_Wash,r*1.38+.052*float2(drift.y,-drift.x)).g;
    return saturate(.57*a+.33*b+.64*a*b);
}
#endif
