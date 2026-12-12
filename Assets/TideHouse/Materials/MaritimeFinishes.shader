Shader "Tide House/Maritime finishes"
{
 Properties {
  _Lava("Littoral stone",2D)="gray"{}
  _Masonry("Mooring concrete",2D)="gray"{}
  _SkyTint("Horizon",Color)=(.054,.072,.117,1)
  _SnowAmount("Snow",Range(0,1))=0
  _Wetness("Rain",Range(0,1))=0
  _RainIntensity("Rain front",Range(0,1))=0
  _Night("Night",Range(0,1))=1
  [HDR] _EmissionColor("Marine lens",Color)=(1.12,.94,.68,1)
 }
 SubShader{
  Tags { "RenderType"="Opaque" "Queue"="Geometry" "DisableBatching"="True" }
  Cull Off
  Pass{
   Tags { "LightMode"="ForwardBase" }
   CGPROGRAM
   #pragma vertex vert
   #pragma fragment frag
   #pragma target 3.0
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   #include "TidePhotoColor.cginc"
   half4 _SkyTint,_EmissionColor;
   float _Night,_SnowAmount,_Wetness,_RainIntensity;
   float hash21(float2 p){
     p=frac(p*float2(123.34,456.21));p+=dot(p,p+45.32);return frac(p.x*p.y);
   }
   #include "Assets/JejuCozyLoft/Shaders/JejuSeaDetail.cginc"
   sampler2D _Lava,_Masonry;
   struct Input{float4 vertex:POSITION;half4 col:COLOR;float2 mooring:TEXCOORD0;float2 type:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Output{float4 pos:SV_POSITION;half4 col:COLOR;float3 world:TEXCOORD0;float2 type:TEXCOORD1;float3 fixedPos:TEXCOORD3;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   Output vert(Input v){
    Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Output,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    float3 p=mul(unity_ObjectToWorld,v.vertex).xyz;
    if(v.type.y>.001){
     // Evaluate in the same world frame as the sea. The house moves relative to both.
     float2 offset=v.vertex.xz-v.mooring;
     float2 anchor=p.xz-offset;
     float t=_Time.y;
     float2 k=float2(.06,.28),m=float2(.14,.18);
     float2 tilt=(.10*cos(dot(k,anchor)-t*.8625)*k-.07*sin(dot(m,anchor)-t*.6375)*m)*(1+.26*_Wetness);
     float2 lean=tilt*.71+float2(.004,.011)*sin(t*1.61+v.mooring.x);
     p.xz-=v.type.y*lean*v.vertex.y;
     p.y+=v.type.y*(SeaSwell(anchor,t)+dot(offset,lean));
    }
    o.fixedPos=v.vertex.xyz;
    o.world=p;o.type=v.type;o.col=v.col;o.pos=mul(UNITY_MATRIX_VP,float4(p,1));
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(Output i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float3 dx=ddx(i.world),dy=ddy(i.world);
    half3 n=normalize(cross(dy,dx));half3 view=normalize(UnityWorldSpaceViewDir(i.world));
    n*=dot(n,view)<0?-1:1;
    half up=saturate(n.y);half shadow=i.col.a;
    half3 base=i.col.rgb*i.col.rgb;
    float3 p=i.fixedPos;
    float y=p.y;
    float2 coord=p.xz+p.y*float2(.19,.79);
    // Keep a straight grain on coping edges and on the lighthouse plinth.
    half3 w=abs(n);
    w*=w;w*=w;w/=max(.001,w.x+w.y+w.z);
    float pixel=max(length(dx),length(dy));
    half3 masonry=tex2D(_Masonry,coord*.39).rgb;
    half3 lava=tex2D(_Lava,coord*.283).rgb;
    half face=i.type.x;
    float nearPier=(1-smoothstep(32,69,length(UnityWorldSpaceViewDir(i.world))))*step(2.95,face);
    UNITY_BRANCH if(nearPier>.001){
        half3 blocks=tex2Dgrad(_Masonry,p.zy*.427,dx.zy*.427,dy.zy*.427).rgb*w.x+
                     tex2Dgrad(_Masonry,p.xz*.427,dx.xz*.427,dy.xz*.427).rgb*w.y+
                     tex2Dgrad(_Masonry,p.xy*.427,dx.xy*.427,dy.xy*.427).rgb*w.z;
        half3 joints=tex2Dgrad(_Lava,p.zy*.32,dx.zy*.32,dy.zy*.32).rgb*w.x+
                     tex2Dgrad(_Lava,p.xz*.32,dx.xz*.32,dy.xz*.32).rgb*w.y+
                     tex2Dgrad(_Lava,p.xy*.32,dx.xy*.32,dy.xy*.32).rgb*w.z;
        masonry=lerp(masonry,blocks,nearPier);
        lava=lerp(lava,joints,nearPier);
    }
    half stone=step(2.5,face)*(1-step(3.5,face));
    half concrete=step(4.5,face)*(1-step(5.5,face));
    half paint=step(3.5,face)*(1-step(4.5,face));
    half water=1-smoothstep(.057,.73,y-.43*lava.r);
    half dist=length(UnityWorldSpaceViewDir(i.world));
    half sun=saturate(dot(n,normalize(_WorldSpaceLightPos0.xyz)));
    half limb=1-saturate(dot(view,n));
    half3 fill=lerp(half3(.46,.53,.64),half3(.057,.084,.134),_Night);
    half3 bounce=fill*(.51+.49*up)+_LightColor0.rgb*(.12+.76*sun);
    half3 lights=0;
    if(p.z< -140){
        // Pools beneath the four hoods. No extra real-time lights or extra shadow maps.
        float index=clamp(round(dot(p.xz-float2(-54.24,-184.146),float2(.049793,.18672))),0,3);
        float3 d=p-(float3(-54.24,4.27,-184.146)+float3(1.3333,0,5)*index);
        float3 red=p-float3(-31,6.07,-164.47);
        lights=half3(1,.51,.209)*(.322+.51*up)*exp2(-.14*dot(d,d));
        lights+=half3(1,.117,.046)*.184*exp2(-.114*dot(red,red));
    }else if(abs(p.z)<6){
        float3 led=p-float3(sign(p.x)*1.49,2.48,clamp(p.z,-.54,3.53));
        float3 interior=p-float3(sign(p.x)*1.01,1.86,-2.35);
        lights=half3(.183,.199,.203)*(.44+.56*up)*exp2(-.70*dot(led,led));
        lights+=half3(.054,.032,.017)*exp2(-1.7*dot(interior,interior));
    }else{
        float3 lantern=p-float3(-39,16.64,-99);
        float3 threshold=p-float3(-39,6.8,-96.97);
        lights=half3(1,.69,.37)*(.36*exp2(-.44*dot(lantern,lantern))+.24*exp2(-.33*dot(threshold,threshold)));
        lights+=half3(.052,.034,.024)*exp2(-.055*dot(threshold,threshold));
    }
    base*=1+(clamp(.52+lava*3.21,.58,1.39)-1)*stone;
    base*=1+(clamp(.72+masonry*1.61,.74,1.25)-1)*(concrete+.52*paint);
    half grit=(1-smoothstep(.008,.038,pixel))*(masonry.g-.17);
    base*=1-.15*_Wetness+.124*grit;
    base*=1-concrete*.135*(1-smoothstep(.22,1.12,y+.052*sin(p.x*4.57+p.z)));
    base=lerp(base,base*half3(.69,.83,.78),i.type.y*(1-smoothstep(.04,.31,y+.05*grit)));
    half3 col=lerp(base,half3(.61,.74,.81),up*_SnowAmount*.84)*(bounce+lights*_Night)*shadow;
    col=lerp(col,col*.416+half3(.001,.007,.011),water);
    col+=_SkyTint.rgb*(.10+.34*water)*limb*limb;
    if(face>.5&&face<1.5){
        half edge=1-smoothstep(0,.17,abs(p.y-1.125));
        half light=lerp(.88,.61,edge);
        col=half3(.014,.023,.033)+half3(.249,.128,.046)*_Night*shadow*light;
        col+=_SkyTint.rgb*(.18*limb+.186*saturate(.36+reflect(-view,n).y));
    }
    if(face>1.5&&face<2.5){
        half harbour=(1-step(-140,p.z))*(1-step(4.7,p.y));
        half iris=1-harbour*.45*(1-smoothstep(9,57,dist));
        col+=base*(.12+2.86*_Night)*iris;
    }
    if(face>5.5)col+=_EmissionColor.rgb*1.28;
    half mist=1-exp(-max(0,dist-85)*(.00082+.0034*_RainIntensity+.00106*_SnowAmount));
    col=lerp(TidePhotoColor(col,_Night),_SkyTint.rgb*half3(.71,.88,1),mist);
    UNITY_APPLY_FOG(i.fogCoord,col);return half4(col,1);
   }
   ENDCG
  }
 }
}
