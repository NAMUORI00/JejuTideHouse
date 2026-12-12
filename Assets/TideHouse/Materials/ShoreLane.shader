Shader "Jeju/Shore Lane"
{
 Properties {
  _TrafficA("Towards the bay",Vector)=(0,0,0,0)
  _TrafficB("Towards town",Vector)=(0,0,0,0)
  _VillageLight("Inlet light",2D)="black"{}
        _Wetness("Wet",Range(0,1))=0
  _SnowAmount("Snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SkyTint("Sky",Color)=(.6,.75,.82,1)
  _Distant("Offshore",Float)=0
 }
 SubShader{
  Tags {"RenderType"="Opaque"}
  CGPROGRAM
  #pragma target 3.0
  #pragma surface surf Standard vertex:ChartLane
  half _Wetness,_SnowAmount,_Distant;
  sampler2D _VillageLight;
    half4 _SkyTint;
  struct Input {float4 color:COLOR;float3 worldPos;float2 station;};
  void ChartLane(inout appdata_full v,out Input o){
    UNITY_INITIALIZE_OUTPUT(Input,o);
    o.station=v.texcoord.xy;
  }
  float4 _TrafficA,_TrafficB;
  // Low beams and tyre shadows follow the vehicle. In a mirror both use the same
  // world-space footprint and do not depend on camera direction.
  half3 Passing(float2 xz,float4 vehicle){
    float gate=length(vehicle.zw);
    float2 delta=xz-vehicle.xy;
    float2 axis=vehicle.zw/max(gate,.0001);
    float along=dot(delta,axis);
    float across=abs(dot(delta,float2(-axis.y,axis.x)));
    half2 d=abs(float2(across,along));
    half shade=(1-smoothstep(.54,1.14,d.x))*(1-smoothstep(1.22,2.11,d.y));
    half2 offset=d-half2(.739,1.198);
    half tyre=exp2(-dot(offset,offset)*46);
    float reach=max(0,along-1.69);
    float cone=(across-.53)/( .286+.186*reach );
    half head=smoothstep(1.62,2.25,along)*exp2(-cone*cone-.286*reach)*(1-smoothstep(6.9,9.47,reach));
    half2 rear=half2((across-.546)*3.8,(along+1.95)*1.55);
    half tail=exp2(-dot(rear,rear));
    return gate*half3(saturate(.69*shade+.5*tyre),head,tail);
  }
  float grit(float2 p){float3 q=frac(p.xyx*.1031);q+=dot(q,q.yzx+33.33);return frac((q.x+q.y)*q.z);}
  void surf(Input i,inout SurfaceOutputStandard o)
  {
    float road=(1-step(.5,i.color.g))*(1-i.color.b);
    float across=abs(i.color.r-.5)*2;
    float blur=clamp(fwidth(across),.004,.22);
    float centre=1-smoothstep(.015,.018+blur,across);
    float edge=1-smoothstep(.012,.015+blur,abs(across-.939));
    float markings=saturate(centre+edge)*saturate(.024/blur);
    float track=1-smoothstep(.05,.146,abs(abs(across-.49)-.263));
    float2 xz=i.worldPos.xz;
    float fleck=(grit(floor(xz*44))-.5)*(1-smoothstep(.007,.032,fwidth(xz.x)+fwidth(xz.y)));
    half3 tar=half3(.108,.116,.118)*(1-.075*track+.24*fleck+.041*sin(xz.x*2+sin(xz.y)));
    tar=lerp(tar,half3(.82,.52,.106),markings*(.83+.18*fleck));
    half3 tint=lerp(lerp(half3(.091,.095,.09),half3(.242,.124,.106),step(.76,i.color.g)),tar,road);
    // Hamdeok paving. A brick ribbon delineates the kerb and muted sea-glass
    // blocks continue towards the water. Fade the joints before they shimmer.
    // Bend the pavers with the actual curb, not a world-axis grid.
    float2 blocks=i.station*float2(2.55,4.6);
    blocks.x+=.5*frac(floor(blocks.y)*.5)*2;
    float2 cell=abs(frac(blocks)-.5);
    float aa=clamp(length(fwidth(i.station))*3,.008,.5);
    float mortar=smoothstep(.48-aa,.5+aa,max(cell.x,cell.y))*(1-smoothstep(.1,.42,aa));
    half3 sea=lerp(half3(.293,.135,.119),half3(.155,.302,.292),smoothstep(.112,.122,i.color.r));
    sea=lerp(sea,half3(.408,.392,.309),1-smoothstep(.009,.018,abs(i.color.r-.125)));
    half shade=1-smoothstep(.18,.48,aa);
    sea*=1+.113*(grit(floor(blocks))-.5)*shade+.16*fleck;
    float foot=1-smoothstep(.025,.287,abs(i.station.y-3.265));
    sea*=1-.27*foot;
    // Split granite edge strip and a softer contact shadow below the curb.
    half granite=1-smoothstep(.051,.074,i.station.y);
    half joint=(1-smoothstep(.009,.022,abs(frac(i.station.x*.927)-.5)))*shade;
    sea=lerp(sea,half3(.329,.31,.259)*(.96+.27*fleck-.36*joint),granite);
    half gutter=smoothstep(.903,.99,across);
    tint*=1-road*.31*gutter;
    // Brick on the inland verge, with clearly separated stones at eye level.
    half verge=step(.77,i.color.g)*(1-step(.94,i.color.g));
    half3 red=half3(.265,.133,.097)*(1+.15*fleck+.11*shade*(grit(floor(blocks))-.5));
    tint=lerp(tint,lerp(red,half3(.362,.335,.287),mortar*.43),verge);
    tint=lerp(tint,lerp(sea,half3(.36,.383,.352),mortar*.55),step(.94,i.color.g));
    if(i.color.b>.5){
        float h=i.color.r;
        float seaward=1-step(.0,i.color.a-.5);
        h=saturate(h*(1+seaward*3)-seaward*3);
        float phase=i.station.x;
        float ridge=sin(phase*1.82+.7*sin(phase*1.32))*.137+sin(phase*3.57)*.063;
        float cap=step(.245,i.color.g);
        float wear=grit(floor(float2(phase*27,i.worldPos.y*34)))-.5;
        float panel=abs(frac(phase*.308)-.5);
        float seam=smoothstep(.489,.5,panel)*(1-smoothstep(.006,.063,fwidth(phase)));
        float course=.5+.5*sin(phase*1.15+sin(phase*.48));
        float soil=1-smoothstep(.125,.31,h+.043*course+.022*wear);
        half3 concrete=lerp(half3(.061,.079,.08),half3(.225,.338,.344),smoothstep(.08,.95,h));
        float w=h-.46-ridge;
        concrete=lerp(concrete,half3(.36,.476,.462),smoothstep(-.022,.023,w)*.66);
        concrete=lerp(concrete,half3(.62,.627,.54),1-smoothstep(.012,.04,abs(w)));
        concrete=lerp(concrete,half3(.078,.096,.089),seaward*(1-smoothstep(.0,.44,h)));
        tint=lerp(concrete,half3(.458,.452,.403),cap)*(.77+.23*h-.148*seam-.12*soil+.023*course+.102*wear*(1-smoothstep(.02,.095,fwidth(phase))));
    }
    float frost=saturate(_SnowAmount*(1-.77*track*road)*1.3)*(1-i.color.b*(1-step(.24,i.color.g))*.86);
    o.Albedo=lerp(tint*(1-.27*_Wetness),half3(.64,.69,.72),frost);
    o.Smoothness=.14+.31*_Wetness*(1-frost);
    o.Metallic=0;
    o.Emission=_SkyTint.rgb*(.012+_Wetness*.023)+.095*_Distant*tint;
    half3 wash=tex2D(_VillageLight,(i.worldPos.xz+float2(288,275))/float2(576,144)).rgb;
    half3 lantern=wash.g*half3(.96,.514,.236)+wash.b*half3(.431,.527,.586);
    half highWall=step(.5,i.color.b);
    o.Emission+=lantern*(tint+.035)*(1-.58*highWall)*(1-.16*_Wetness);
    half3 moving=Passing(xz,_TrafficA)+Passing(xz,_TrafficB);
    moving*=1-step(.5,i.color.b);
    o.Albedo*=1-moving.r;
    o.Emission*=1-.85*moving.r;
    o.Emission+=(half3(.304,.254,.176)*moving.g+half3(.196,.024,.006)*moving.b)*(.66+.43*_Wetness);
    o.Alpha=1;
  }
  ENDCG
 }
 FallBack "Diffuse"
}
