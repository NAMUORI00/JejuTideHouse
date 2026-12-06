#ifndef TIDE_REEF_CURRENT_INCLUDED
#define TIDE_REEF_CURRENT_INCLUDED
// _CoastClockOffset is supplied by the instance weather clock. All harmonics
// complete whole cycles in 64 seconds, including at a clock wrap or late join.
float _ReefCurrent;
// Use a single comfort radius across both eyes, including when rendering a mirror.
float ReefViewerDistance(float3 position,float4 localHead)
{
    #if defined(USING_STEREO_MATRICES)
    float3 eye=(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1])*.5;
    #else
    float3 eye=_WorldSpaceCameraPos;
    #endif
    float d=distance(position,eye);
    return min(d,lerp(d,distance(position,localHead.xyz),localHead.w));
}
float ReefAngle(float clockOffset)
{
    return frac((_Time.y+clockOffset)/64.0)*6.2831853;
}

float2 ReefSurge(float2 place,float a)
{
    float along=dot(place,float2(.18,.09));
    float across=dot(place,float2(-.11,.16));
    float push=sin(2*a-along)+.26*sin(3*a+.7*across);
    float eddy=sin(a+.64*across)+.31*cos(4*a+.5*along);
    return (.68+.52*saturate(_ReefCurrent))*(float2(.75,-.40)*push+float2(.19,.36)*eddy);
}

// Attached polyps use exactly the displacement of their supporting branch.
float3 ReefBranchOffset(float3 rest,float height,float a)
{
    float h=clamp(height,0,1.45);
    float2 sway=ReefSurge(rest.xz,a-h*.32)*(.15*h*h);
    return float3(sway.x,-.025*h*dot(sway,sway),sway.y);
}
#endif
