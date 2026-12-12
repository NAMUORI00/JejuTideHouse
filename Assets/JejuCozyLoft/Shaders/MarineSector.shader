Shader "Jeju/Marine Sector Beam" {
Properties { _Strength ("Night visibility",Range(0,1))=0 }
SubShader { Tags {"Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True"}
Pass { Blend SrcAlpha One ZWrite Off Cull Off
CGPROGRAM
#pragma vertex vert
#pragma fragment frag
#pragma multi_compile_instancing
#include "UnityCG.cginc"
float _Strength;
struct A{float4 pos:POSITION;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
struct B{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float density:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
B vert(A v){B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.pos);o.uv=v.uv;
 // The integrated path through mist thins towards the silhouette of the cone.
 float3 eye=ObjSpaceViewDir(v.pos);
 float2 r=float2(v.pos.x,v.pos.y/.57);
 float2 d=normalize(float2(eye.x,eye.y/.57)+.0001);
 o.density=abs(dot(normalize(r),d));
 return o;}
half4 frag(B i):SV_Target{return half4(.97,.813,.556,.041*_Strength*pow(saturate(1-i.uv.x),2.1)*smoothstep(.01,.93,i.density));}
ENDCG
}}}
