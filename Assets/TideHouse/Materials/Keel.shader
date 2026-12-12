Shader "Tide House/Submerged bronze"
{
    Properties {
        _Kind("Hull, tube, enamel, diffuser",Float)=0
        _Wash("Refracted light",2D)="black"{}
    }
    SubShader{
        Tags{"RenderType"="Opaque"}
        Pass{
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma target 3.0
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _Kind;
            sampler2D _Wash;
            struct In {float4 p:POSITION; float3 n:NORMAL; float4 c:COLOR; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Out {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 normal:TEXCOORD1;float4 tint:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            Out vert(In i) {
                Out o;
                UNITY_SETUP_INSTANCE_ID(i); UNITY_INITIALIZE_OUTPUT(Out,o); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.w=mul(unity_ObjectToWorld,i.p).xyz;
                o.normal=UnityObjectToWorldNormal(i.n);o.tint=i.c;
                o.pos=UnityObjectToClipPos(i.p);return o;
            }
            half4 frag(Out i):SV_Target{
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 span=_WorldSpaceCameraPos-i.w;
                float d=max(.001,length(span));
                float3 v=span/d;
                float3 N=normalize(i.normal+.00001);
                float3 L=normalize(float3(.23,-.82,-.52));
                float graz=pow(1-saturate(abs(dot(N,v))),2.3);
                float shine=pow(saturate(abs(dot(N,normalize(v+L)))),19);
                float facing=saturate(.45+.55*dot(N,L));
                float2 p=i.w.xz+.51*i.w.y;
                float2 uv=.195*p+.051*float2(sin(_Time.y*.31),cos(_Time.y*.23));
                float caustic=tex2D(_Wash,uv).r;
                half3 c;
                if(_Kind<.5){
                    // Welded steel plates, darker seams, a small pool of bounced ladder light.
                    float2 u=p*float2(.69,.41);
                    float2 q=abs(frac(u+.5)-.5);
                    float seam=min(q.x,q.y);
                    float2 cell=floor(u+.5);
                    float mottle=frac(sin(dot(cell,float2(37.74,61.25)))*1451.6);
                    float joins=1-smoothstep(.002,.006+min(.03,fwidth(seam)),seam);
                    float tie=1-smoothstep(.014,.019+min(.04,fwidth(seam)),length((q-float2(.041,.024))*float2(1,1.66)));
                    c=half3(.0045,.014,.022)*(.7+.34*mottle+.7*graz+.55*caustic);
                    c*=1-.48*joins;
                    c+=half3(.007,.017,.018)*tie;
                    float2 toRung=i.w.xz-float2(6.91,-2.485);
                    c+=half3(.024,.032,.024)*exp2(-1.20*dot(toRung,toRung))*(.54+caustic);
                } else if(_Kind<1.5){
                    c=half3(.029,.066,.088)*(.38+.43*facing+.24*caustic+.89*graz+.93*shine);
                    c+=half3(.022,.019,.012)*shine;
                } else if(_Kind<2.5){
                    c=half3(.181,.107,.041)*(.43+.45*facing+.48*caustic+graz+.93*shine);
                } else if(_Kind<3.5){
                    c=i.tint.rgb*lerp(.71,1.05,facing)+i.tint.rgb*(.25*graz+.19*caustic);
                } else{
                    // Bronze and black rubber at the ladder have their own
                    // directional fill. Keep the dive control on its older,
                    // brighter branch. The fibre falls away across mip levels.
                    half light=saturate(.46+.44*dot(N,normalize(float3(.63,.74,-.26))));
                    half submerged=1-smoothstep(-.18,.16,i.w.y);
                    half alloy=smoothstep(.03,.085,i.tint.r);
                    half rope=smoothstep(.24,.28,i.tint.r);
                    half3 reflectSky=lerp(half3(.33,.24,.18),half3(.24,.53,.68),saturate(N.y*.72+.5));
                    half term=.15+.52*light+.19*graz+.08*caustic;
                    c=i.tint.rgb*term;
                    c+=reflectSky*(.009+.065*alloy)*(.13+.62*graz+.4*shine)*(1-rope);
                    float twist=dot(i.w,float3(73.,137.,-34.));
                    half braid=cos(twist*6.283185+3*N.x+4*N.z);
                    c*=1+.115*braid*rope*(1-smoothstep(.12,.52,fwidth(twist)));
                    c+=half3(.011,.031,.039)*submerged*caustic*(.38+.63*light);
                }
                half3 haze=half3(.0048,.024,.048);
                float transmitted=exp2(-.00117*d*d);
                c=lerp(haze,c,transmitted);
                return half4(c,1);
            }
            ENDCG
        }
    }
}
