Shader "Tide House/Inlet haze"{
 Properties{
  _SkyTint("Sky mist",Color)=(.05,.09,.13,1)
  _RainIntensity("Rain",Range(0,1))=0
  _Wetness("Humidity",Range(0,1))=0
  _SnowAmount("Winter",Range(0,1))=0
 }
 SubShader{
  Tags{"Queue"="Transparent+3" "RenderType"="Transparent" "IgnoreProjector"="True" "DisableBatching"="True"}
  Pass{
    Blend One One
    Cull Off ZWrite Off ColorMask RGB
    CGPROGRAM
    #pragma vertex vert
    #pragma fragment frag
    #pragma target 3.0
    #pragma multi_compile_instancing
    #include "UnityCG.cginc"
    half _RainIntensity,_SnowAmount,_Wetness;
    struct A{float4 p:POSITION;float4 uv:TEXCOORD0;float4 color:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
    struct B{float4 pos:SV_POSITION;float2 uv:TEXCOORD0;half4 tint:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
    B vert(A v){
      B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
      float4 cam=mul(UNITY_MATRIX_MV,v.p);
      float dist=length(cam.xyz);
      float rain=saturate(_RainIntensity+.64*_SnowAmount);
      float advance=min(.364,v.uv.z*.24);
      cam.xyz*=1-min(.35,advance/max(.01,dist));
      cam.xy+=v.uv.xy*v.uv.z*(1+.36*rain)*lerp(.67,1,smoothstep(4,23,dist));
      o.pos=mul(UNITY_MATRIX_P,cam);
      o.uv=v.uv.xy;
      float mist=exp2(-max(0,dist-43)*(.00173+.0064*_RainIntensity+.0043*_SnowAmount));
      o.tint=half4(v.color.rgb*v.uv.w*mist*(1+.113*_Wetness),rain);
      return o;
    }
    half4 frag(B i):SV_Target{
      UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
      float2 uv=i.uv;
      float a=dot(uv,uv);
      float s=dot(uv*float2(.58,1.8),uv*float2(.58,1.8));
      half central=exp2(-a*115);
      half wisp=exp2(-a*7.7)*(.073+.044*i.tint.a);
      half fringe=exp2(-s*27)*.072;
      return half4(i.tint.rgb*(central+wisp+fringe)*(1-smoothstep(.79,1,a)),1);
    }
    ENDCG
  }
 }
}
