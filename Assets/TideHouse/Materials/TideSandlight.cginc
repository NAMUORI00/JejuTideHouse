#ifndef TIDE_SANDLIGHT_INCLUDED
#define TIDE_SANDLIGHT_INCLUDED

// Colonies between shells. The location, lifetime and size of each colony
// are world anchored. Fade unresolved grains instead of flickering white.
float3 ArkHash(float2 p)
{
    float3 q=frac(p.xyx*float3(.1031,.11369,.13787));
    q+=dot(q,q.yzx+17.17);
    return frac((q.xxy+q.yzz)*q.zyx);
}
float2 Ostracods(float2 grid,float a)
{
    float3 trait=ArkHash(floor(grid));
    float2 q=frac(grid)-.5-(trait.xy-.5)*.69;
    float edge=max(.002,length(fwidth(grid)));
    float phase=trait.z*6.2831853;
    float live=.575+.425*sin(5*a+phase);
    float r=.016+.029*trait.x;
    float w=r+.24*edge;
    float d=dot(q,q);
    float field=exp2(-d/(w*w))*r/w+.131*exp2(-d*109);
    float signal=field*(.24+.79*live*live)*(1-smoothstep(.032,.193,edge));
    return float2(signal,signal*smoothstep(.13,.79,trait.y));
}
half3 SandLine(float3 hit,float3 normal,float lace,float a)
{
    // A shallow ribbon of water through the hollow between the arches.
    float2 p=hit.xz;
    float2 q=float2(dot(p,float2(.906,.423)),dot(p,float2(-.423,.906)));
    q+=float2(.24*sin(hit.y*1.32),.20*cos(hit.y*1.79));
    float bend=sin(q.x*.92+1.46*sin(q.y*.87)+.17*sin(a));
    float lip=sin(q.y*1.63+1.7*bend+sin(q.x*1.21));
    float place=.23+.77*smoothstep(.08,1.18,lip+.39*bend);
    float trans=smoothstep(.22,.93,normal.y)*(.59+.45*lace);
    float2 fire=Ostracods(p*2.89,a)+.73*Ostracods(q*5.31,a);
    half3 pulse=half3(.021,.407,.479)*(fire.x-fire.y)+half3(.26,.16,.519)*fire.y;
    float chain=1-smoothstep(.06,.59,abs(lip-.75));
    float pool=(.047+.062*lace)*chain*place;
    half3 beds=lerp(half3(.091,.015,.193),half3(.006,.23,.23),.5+.5*bend);
    return trans*(pulse*place+beds*pool);
}
#endif
