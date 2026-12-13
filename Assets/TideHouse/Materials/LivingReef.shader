Shader "Tide House/Living Reef"
{
    Properties {
        [HideInInspector] _DiverHead("Local diver",Vector)=(0,0,0,0)
        _Night("Night",Range(0,1))=0 _MarinePhase("Marine phase",Float)=0 _Jelly("Jelly tissue",Float)=0
        [HideInInspector] _ReefCurrent ("Water movement", Range(0,1)) = 0
        [HideInInspector] _CoastSun ("Sun direction and daylight",Vector) = (0,1,0,0)
        [HideInInspector] _CoastClockOffset ("Instance clock", Float) = 0
    }
    SubShader {
        Tags {"Queue"="Transparent" "RenderType"="Transparent" "DisableBatching"="True"}
        Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "MarineDaylight.cginc"
            #include "ReefCurrent.cginc"
            float _Night,_MarinePhase,_Jelly;
            float4 _DiverHead;
            struct In {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 uv:TEXCOORD0;float2 attachment:TEXCOORD1;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float4 color:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v) {
                Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 anchor=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                float a=ReefAngle(_CoastClockOffset);
                float3 w, normal=UnityObjectToWorldNormal(v.normal);
                if(_Jelly>.5){
                    // The authored yaw stays constant as the bell travels through the garden.
                    float seed=frac(.5+atan2(unity_ObjectToWorld._m02,unity_ObjectToWorld._m22)*.15915494);
                    float beat=a*(24+floor(seed*8))+seed*6.28;
                    // Brief bell contraction followed by a longer refill and glide.
                    float squeeze=pow(.5+.5*cos(beat+.52*sin(beat-.7)),2);
                    float tail=saturate(-v.vertex.y/.72);
                    float rim=saturate((.22-v.vertex.y)/.29);
                    float width=1+.07*rim-.23*squeeze*rim;
                    v.vertex.xz*=width;
                    v.vertex.y*=.95+.17*squeeze;
                    normal=UnityObjectToWorldNormal(v.normal/float3(width,.95+.17*squeeze,width));
                    float3 offset=mul((float3x3)unity_ObjectToWorld,v.vertex.xyz);
                    float2 flow=ReefSurge(anchor.xz,a);
                    float2 lag=ReefSurge(anchor.xz,a-tail*.54);
                    float scale=length(mul((float3x3)unity_ObjectToWorld,float3(0,1,0)));
                    offset.xz+=float2(.10*sin(beat-tail*3),.075*cos(seed*8+a*7-tail*4))*tail*tail*scale;
                    offset.xz+=.22*offset.y*flow;
                    w=anchor+offset;
                    w.xz+=.30*flow+.33*tail*(lag-flow)+.14*float2(cos(a*3+seed*6),sin(a*2+seed*5));
                    w.y+=.16*sin(2*a+seed*5)+.078*sin(beat-.45)*scale;
                    normal.y-=.22*dot(normal.xz,flow);
                }else{
                    w=mul(unity_ObjectToWorld,v.vertex).xyz;
                    w+=ReefBranchOffset(w,v.attachment.x,a);
                }
                o.pos=mul(UNITY_MATRIX_VP,float4(w,1));o.w=w;
                o.normal=normal;o.color=v.color;o.uv=v.uv;return o;
            }
            half4 frag(Out i):SV_Target {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float rim=pow(1-saturate(abs(dot(normalize(i.normal+.000001),normalize(_WorldSpaceCameraPos-i.w)))),2.1);
                float pulse=.81+.19*sin(_MarinePhase*.06544985*12+i.w.x*3.51+i.w.y*6.80+i.w.z);
                float3 c=i.color.rgb;
                float alpha=1;
                if(_Jelly>.5){
                    float spokes=pow(.5+.5*cos(i.uv.x*6.2831853*16),12)*i.uv.y;
                    float gain=.20+.69*rim+.37*spokes+i.color.a;
                    c=lerp(c,c.ggg*float3(.68,.95,1),.46);
                    // Let the jelly bell remain translucent; the rim and canals catch the moon.
                    c*=gain*(.57+_Night*.20)*pulse;
                    c+=_Night*float3(.028,.098,.125)*rim*(.45+.55*pulse);
                    float bell=smoothstep(.0,.31,i.uv.y);
                    c+=_Night*lerp(half3(.052,.021,.094),half3(.028,.124,.131),bell)*(.4+.6*rim)*pulse;
                    float tide=.5+.5*sin(6.283*i.uv.y+.63*i.w.x+.42*i.w.z+_MarinePhase*.19635);
                    half3 opal=lerp(half3(.44,.13,.50),half3(.025,.42,.46),tide);
                    float fringe=smoothstep(.46,1,i.uv.y);
                    float trim=.43+.48*sin(3.7*i.w.y-2.8*i.w.x+_MarinePhase*.19635);
                    c=lerp(c,c*(.67+opal)+opal*(.36*rim+.33*spokes+.26*fringe*trim),_Night);
                    alpha=saturate(.09+.41*rim+.32*i.color.a+.11*spokes);
                }else{
                    c*=lerp(.40+.45*rim,.125+.90*i.color.a*pulse+.29*rim,_Night);
                    c+=_Night*i.color.rgb*half3(.11,.08,.13)*(.56+.44*rim);
                    alpha=.90;
                }
                UNITY_BRANCH if(_CoastSun.w>.001) {
                    float3 sun=UnderwaterSun();
                    float edge=saturate(.48+.52*dot(normalize(i.normal+.00001),sun));
                    if(_Jelly>.5){
                        c+=_CoastSun.w*(half3(.96,.70,.54)*rim*edge+.15*i.color.rgb*i.color.a);
                        alpha=saturate(alpha+_CoastSun.w*.14*rim);
                    }else{
                        c+=i.color.rgb*half3(.86,.61,.47)*(.32+.63*edge)*_CoastSun.w;
                    }
                }
                float d=length(i.w-_WorldSpaceCameraPos);
                return half4(lerp(ReefWaterTint(_Night,_CoastSun.w),TideReefColor(c,_Night),ReefTransmission(d)),alpha*lerp(1,smoothstep(1.83,3.68,ReefViewerDistance(i.w,_DiverHead)),_Jelly));
            }
            ENDCG
        }
    }
}
