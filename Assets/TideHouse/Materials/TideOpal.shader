Shader "Tide House/Opaline glass"
{
 Properties{
  _Color("Day shade",Color)=(.94,.868,.707,1)
  [HDR] _EmissionColor("Circuit",Color)=(.5,.276,.095,1)
 }
 SubShader{
  Tags {"RenderType"="Opaque" "Queue"="Geometry"}
  Pass{
   Tags {"LightMode"="ForwardBase"}
   CGPROGRAM
   #pragma target 3.0
   #pragma vertex vert
   #pragma fragment frag
   #pragma multi_compile_fog
   #pragma multi_compile_instancing
   #include "UnityCG.cginc"
   #include "Lighting.cginc"
   half4 _Color,_EmissionColor;
   struct A{float4 p:POSITION;float3 n:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
   struct B{float4 pos:SV_POSITION;float3 n:TEXCOORD0;float3 world:TEXCOORD1;UNITY_FOG_COORDS(2) UNITY_VERTEX_OUTPUT_STEREO};
   B vert(A v){
    B o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
    o.pos=UnityObjectToClipPos(v.p);o.n=UnityObjectToWorldNormal(v.n);
    o.world=mul(unity_ObjectToWorld,v.p).xyz;
    UNITY_TRANSFER_FOG(o,o.pos);return o;
   }
   half4 frag(B i):SV_Target{
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    half3 n=normalize(i.n),view=normalize(UnityWorldSpaceViewDir(i.world));
    half edge=1-saturate(dot(n,view));
    half face=1-edge*edge;
    half shade=saturate(.56+.26*n.y+.26*dot(n,_WorldSpaceLightPos0.xyz));
    half3 ceramic=_Color.rgb*(half3(.032,.041,.058)+UNITY_LIGHTMODEL_AMBIENT.rgb*.42*shade+_LightColor0.rgb*.127*shade);
    // A local, switchable bulb. No Standard keyword variant to strip on save.
    half3 milk=_EmissionColor.rgb*half3(1.136,1.247,1.51)*(.32+.91*face)*(.906-.144*n.y);
    half rim=pow(edge,4);
    half3 result=ceramic+milk+half3(.038,.042,.049)*rim;
    result=result/(1+.27*max(0,result-.27));
    UNITY_APPLY_FOG(i.fogCoord,result);return half4(result,1);
   }
   ENDCG
  }
 }
}
