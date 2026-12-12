Shader "Tide House/Glass fishing lights"
{
    Properties {
        [HDR] _EmissionColor("Lamp temperature",Color)=(1,.83,.62,1)
    }
    SubShader {
        Tags{"RenderType"="Opaque" "Queue"="Geometry"}
        Pass {
            Tags{"LightMode"="ForwardBase"}
            Cull Off
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            half4 _EmissionColor;
            struct Input{float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Vary{float4 pos:SV_POSITION;half power:TEXCOORD0;UNITY_FOG_COORDS(1) UNITY_VERTEX_OUTPUT_STEREO};
            Vary vert(Input v)
            {
                Vary o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_OUTPUT(Vary,o);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.vertex);
                float3 view=normalize(ObjSpaceViewDir(v.vertex));
                o.power=lerp(.39,.77,abs(dot(view,v.normal)));
                UNITY_TRANSFER_FOG(o,o.pos);return o;
            }
            half4 frag(Vary i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 colour=half3(.011,.014,.018)+_EmissionColor.rgb*i.power;
                UNITY_APPLY_FOG(i.fogCoord,colour);
                return half4(colour,1);
            }
            ENDCG
        }
    }
}
