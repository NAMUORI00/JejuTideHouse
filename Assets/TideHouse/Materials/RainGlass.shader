Shader "Tide House/Rain glass"
{
    Properties
    {
        _RainIntensity ("Rain", Range(0,1))=0
        _Wetness ("Film", Range(0,1))=0
        _RoofFilm ("Smoked laminated glass", Range(0,1))=0
        _SkyTint ("Reflection", Color)=(.70,.84,.87,1)
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            float _RainIntensity,_Wetness,_RoofFilm;
            half4 _SkyTint;
            struct Input {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Output vert(Input v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;}
            float noise1(float2 p){return frac(sin(dot(p,float2(33.21,87.77)))*4375.26);}
            half4 frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float overhead=step(.7,abs(i.n.y));
                float2 uv=overhead>.5 ? i.w.xz : float2(abs(i.n.x)>.6?i.w.z:i.w.x,i.w.y);
                float2 p=uv*float2(21,8);
                float lane=floor(p.x);
                p.y+=noise1(float2(lane,1))*6+(1-overhead)*_Time.y*(.19+.31*noise1(float2(lane,3)));
                float2 id=floor(p);
                float offset=.18+.64*noise1(id);
                float2 q=frac(p)-float2(offset,.31);
                float r=length(q*float2(1,lerp(2.45,1.60,overhead)));
                // Fade subpixel beads in wide shots. Close rain trails retain their outline.
                float2 footprint=fwidth(uv*float2(21,8));
                float width=max(.006,min(.055,.36*max(footprint.x,footprint.y)));
                float edge=1-smoothstep(.061-width,.061+width,r);
                float glint=(1-smoothstep(.013,.034,length((q-float2(-.014,.007))*float2(1,2))))*.36;
                float trail=(1-smoothstep(.004,.016,abs(q.x)))*smoothstep(.018,.080,q.y)*(1-smoothstep(.09,.48,q.y));
                float rain=(edge*.32+trail*.16*(1-overhead)+glint)*_RainIntensity*step(.30,noise1(id+1.4));
                float fres=pow(1-abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.w))),3);
                float film=saturate(_Wetness);
                float pane=.016+fres*(.092+.035*film);
                float3 colour=lerp(_SkyTint.rgb,float3(.55,.60,.60),.27);
                if (_RoofFilm>.001)
                {
                    float3 gaze=normalize(i.w-_WorldSpaceCameraPos);
                    float3 refl=reflect(gaze,normalize(i.n));
                    float roomGlow=pow(saturate(dot(refl,normalize(float3(.32,-.78,.54)))),16);
                    float3 smoke=lerp(float3(.037,.064,.077),_SkyTint.rgb,.16);
                    colour=lerp(colour,smoke+float3(.20,.114,.050)*roomGlow,_RoofFilm);
                    pane+=_RoofFilm*(.16+.16*fres+.045*roomGlow);
                }
                return half4(colour+glint*_RainIntensity,
                             pane+rain*(1-.57*smoothstep(.08,.33,max(footprint.x,footprint.y))));
            }
            ENDCG
        }
    }
}
