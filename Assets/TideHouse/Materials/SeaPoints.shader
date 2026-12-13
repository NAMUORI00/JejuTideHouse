Shader "Tide House/Sea Points"
{
    Properties { [HideInInspector] _ReefCurrent ("Water movement",Range(0,1))=0 [HideInInspector] _CoastClockOffset ("Shared clock",Float)=0 [HideInInspector] _CoastSun ("Coastal sun",Vector)=(0,1,0,0)
        _Night("Reef night",Float)=0 _MarinePhase("Marine phase",Float)=0 _Intensity("Fleet lamps",Float)=0 _Fleet("Fishing mode",Float)=0 }
    SubShader {Tags {"Queue"="Transparent+10" "RenderType"="Transparent" "DisableBatching"="True"}
        ZWrite Off Cull Off Blend One One
        Pass {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "ReefCurrent.cginc"
            float _CoastClockOffset;
            float _MarinePhase,_Night,_Intensity,_Fleet;
            struct In {float4 vertex:POSITION;float4 color:COLOR;float2 uv:TEXCOORD0;float2 data:TEXCOORD1;float2 attachment:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out {float4 pos:SV_POSITION;float2 uv:TEXCOORD0;float4 tint:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In v){Out o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float phase=_MarinePhase*.06544985;float seed=v.data.y;float3 w=mul(unity_ObjectToWorld,v.vertex).xyz;
                if(_Fleet<.5){
                    float a=ReefAngle(_CoastClockOffset);
                    if(v.attachment.x<0){
                        float2 flow=ReefSurge(w.xz,a);
                        w.xz+=flow*.67+float2(.11*cos(a*3+seed),.09*sin(4*a-seed));
                        w.y+=.14*sin(3*a+seed)+.055*cos(5*a+seed);
                    }else w+=ReefBranchOffset(w,v.attachment.x,a);
                }
                float4 eye=mul(UNITY_MATRIX_V,float4(w,1));
                float loose=(_Fleet<.5 && v.attachment.x<0)?1:0;
                float radius=v.data.x*(1+.40*loose);
                // Advance only the marked shore lenses, along each eye ray.
                // A fixed world-space offset would move the halo beside its housing.
                if(_Fleet>.5 && v.attachment.y>.001){
                    float d=max(.01,length(eye.xyz));
                    float front=min(.41*d,v.attachment.y);
                    eye.xyz*=1-front/d;
                    radius*=lerp(.66,.953,smoothstep(2.1,19,d));
                }
                eye.xy+=v.uv*radius;
                o.pos=mul(UNITY_MATRIX_P,eye);o.uv=v.uv;
                float wave=.5+.5*sin(phase*12+seed*3);
                float strength= _Fleet>.5 ? _Intensity*(.80+.20*sin(phase*17+seed)) : (.10+_Night*.94)*(.12+1.17*wave*wave)*exp(-.04*length(w-_WorldSpaceCameraPos));
                if(_Fleet>.5 && v.attachment.y>.001){
                    float close=1-smoothstep(11,51,length(eye.xyz));
                    strength*=lerp(.91,.36,close);
                }
                if(_Fleet<.5){
                    strength*=smoothstep(1.71,4.06,ReefViewerDistance(w,float4(0,0,0,0)))*(.89+.21*loose);
                    float cool=.5+.5*sin(seed*7.89);
                    v.color.rgb=lerp(v.color.rgb,lerp(float3(.51,.24,.92),float3(.06,.83,.90),cool),loose*.41);
                }
                o.tint=float4(v.color.rgb*strength,1);return o;}
            half4 frag(Out i):SV_Target {float r2=dot(i.uv,i.uv);return half4(i.tint.rgb*(exp(-r2*76)+.20*exp(-r2*9)+.055*(1-saturate(_Fleet))*exp(-r2*4.8))*(1-smoothstep(.64,1,r2)),1);}
            ENDCG
        }
    }
}
