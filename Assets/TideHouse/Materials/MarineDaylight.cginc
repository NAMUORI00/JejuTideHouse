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
                float3(.0055,.017,.032),night);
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

#endif
