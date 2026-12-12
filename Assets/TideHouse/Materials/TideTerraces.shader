Shader "Tide House/Gamsu terraces"{
 Properties{
  _Wetness("Wet stone",Range(0,1))=0
  _SnowAmount("Settled snow",Range(0,1))=0
  _RainIntensity("Rain",Range(0,1))=0
  _SkyTint("Horizon",Color)=(.035,.062,.11,1)
 }
 SubShader{
  Tags{"RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Tags{"LightMode"="ForwardBase"}
   Cull Off
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_instancing
   #pragma multi_compile_fog
   #include "UnityCG.cginc"
   #include "TidePhotoColor.cginc"
   half _Wetness,_SnowAmount,_RainIntensity;
   half4 _SkyTint;
   struct App{float4 p:POSITION;float4 uv:TEXCOORD0;half4 c:COLOR;float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct Bay{float4 pos:SV_POSITION;float3 p:TEXCOORD0;float4 data:TEXCOORD1;half3 paint:COLOR;half3 n:TEXCOORD2;UNITY_FOG_COORDS(3) UNITY_VERTEX_OUTPUT_STEREO};
   Bay vert(App v){
    Bay o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.p);o.p=mul(unity_ObjectToWorld,v.p).xyz;
    o.paint=v.c.rgb;o.data=v.uv;o.n=UnityObjectToWorldNormal(v.n);
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   float noise(float2 q){float3 p=frac(q.xyx*float3(.107,.099,.173));p+=dot(p,p.zxy+24.1);return frac(p.z*(p.x+p.y));}
   half4 frag(Bay i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    float dist=length(UnityWorldSpaceViewDir(i.p));
    float2 uv=i.data.xy;
    float type=i.data.z,gain=i.data.w;
    float3 n=normalize(i.n+float3(.00001,0,0));
    float v=uv.y,u=uv.x,front=saturate(n.z);
    half3 c=i.paint;
    float ground=saturate(n.y);
    float side=.64+.18*dot(n,float3(-.52,.75,.55))+.28*ground;
    float face=i.p.x*.81+i.p.z*.57;
    float thin=1-smoothstep(.025,.18,fwidth(face));
    half3 glow=0;
    if(type<3.5){
        float ox=sin(3*i.p.x+i.p.z*.31);
        if(type>.5&&type<1.5){
            float2 p0=float2(face*1.81,i.p.y*2.89);
            p0.x+=floor(p0.y)*.428;
            float joint=1-smoothstep(.01,.096,min(abs(frac(p0.y+.5)-.5),abs(frac(p0.x+.5)-.5)));
            c*=.88+(noise(floor(p0))-.4)*.49-joint*.29*thin;
        }
        if(type>1.5&&type<2.5){
            float jamb=smoothstep(.19,.56,v)*(1-smoothstep(.78,.998,v));
            c*=.49+.49*jamb+.046*ox-.123*(1-smoothstep(.0,.093,min(u,1-u)));
            float2 q=float2((u-.5)*5.8,v*3.1-2.24);
            glow=half3(.097,.051,.019)*exp2(-1.17*dot(q,q))*front*step(.43,gain);
        }
        if(type>2.5){
            float seam=sin(face*19.9)*thin;
            c*=.85+.1*seam+.18*v;
        }
        float frost=saturate(ground*ground*1.5*_SnowAmount);
        c=lerp(c*(1-.25*_Wetness),half3(.85,.89,.94),frost);
        c*=side*half3(.054,.071,.093);
        c+=front*i.paint*half3(.025,.015,.006);
        c+=glow;
    }else if(type<4.5){
        float side0=smoothstep(.035,.26,min(u,1-u));
        float blind=1-smoothstep(.76,.916,v);
        float linen=.75+.16*side0+.093*blind+.048*sin(u*28)*thin;
        float silhouette=1-.21*(1-smoothstep(.0,.20,v));
        c*=lerp(half3(.047,.055,.076),half3(.96,.86,.71)*(.126+.76*gain*gain)*linen*silhouette,step(.04,gain));
    }else if(type<5.5) c*=gain;
    else {
        float2 tile=i.p.xz*float2(2.5,3.8);
        tile.x+=floor(tile.y)*.5;
        float seam=max(abs(frac(tile.x)-.5),abs(frac(tile.y)-.5));
        float setts=1-.184*thin*smoothstep(.436,.5,seam)+.11*(noise(floor(tile))-.5);
        c=lerp(c*setts,half3(.74,.75,.75),.76*_SnowAmount);
        c*=half3(.063,.081,.101)*(1-.22*_Wetness);
    }
    half haze=1-exp2(-max(0,dist-56)*(.00168+.00512*_RainIntensity+.00321*_SnowAmount));
    half3 col=lerp(TidePhotoColor(c,1),_SkyTint.rgb*half3(.66,.72,.8),haze);
    UNITY_APPLY_FOG(i.fogCoord,col);
    return half4(col,1);
   }
   ENDCG
  }
 }
}
