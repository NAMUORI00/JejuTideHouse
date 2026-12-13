Shader "Tide House/Rain glass"
{
    Properties
    {
        _RainIntensity ("Rain", Range(0,1))=0
        _Wetness ("Film", Range(0,1))=0
        _Shade ("Electrochromic tint", Range(0,1))=0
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
            float _RainIntensity,_Wetness,_RoofFilm,_Shade;
            half4 _SkyTint;
            struct Input {float4 vertex:POSITION;float3 normal:NORMAL;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;UNITY_VERTEX_OUTPUT_STEREO};
            Output vert(Input v){Output o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.pos=UnityObjectToClipPos(v.vertex);o.w=mul(unity_ObjectToWorld,v.vertex).xyz;o.n=UnityObjectToWorldNormal(v.normal);return o;}
            float noise1(float2 p)
            {
                p=frac(p*float2(.1031,.0973));
                p+=dot(p,p.yx+33.33);
                return frac((p.x+p.y)*p.x);
            }
            half4 frag(Output i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float overhead=step(.7,abs(i.n.y));
                float2 uv=overhead>.5 ? i.w.xz : float2(abs(i.n.x)>.6?i.w.z:i.w.x,i.w.y);
                float pixel = max(length(ddx(uv)),length(ddy(uv)));
                half rain=0, glint=0;
                UNITY_BRANCH if (_RainIntensity>.001 && pixel<.020)
                {
                    float2 p = uv*float2(17,7);
                    float lane = floor(p.x);
                    float seed = noise1(float2(lane,3));
                    float clock = _Time.y*(.18+.53*seed);
                    // A bead sticks, then runs. Its trail follows the same stationary
                    // meander on the pane rather than sliding sideways with the bead.
                    p.y += noise1(float2(lane,1))*7 + (1-overhead)*(clock+.124*sin(6.283185*clock));
                    float2 id = floor(p);
                    float2 q = frac(p)-float2(.24+.52*noise1(id),.27);
                    q.x -= .042*sin(uv.y*31+lane*4.6)*(1-overhead);
                    float size = .038+.057*noise1(id+7.7);
                    float aa = clamp(pixel*9,.004,.098);
                    float2 bead = float2(q.x,q.y*lerp(1.73,2.43,overhead));
                    float r = length(bead);
                    float fill = 1-smoothstep(size-aa,size+aa,r);
                    float edge = fill*smoothstep(.37*size,.94*size,r);
                    float run = (1-smoothstep(.006,.018+aa,abs(q.x)))*smoothstep(.01,.07,q.y)
                               *(1-smoothstep(.12,.58,q.y))*(1-overhead);
                    float coverage = smoothstep(.08,.65,noise1(id+1.4))*_RainIntensity;
                    glint = coverage*fill*(.28*edge + .89*(1-smoothstep(.0,size*.52+aa,
                                 length(bead-size*float2(-.31,.38)))));
                    rain = coverage*(.24*fill+.22*edge+.16*run)+glint*.41;
                    // Smaller stationary beads in the gaps between the long tracks.
                    float2 dots = uv*39.3;
                    float2 grid = floor(dots);
                    float2 tiny = frac(dots)-.19-.62*float2(noise1(grid+3),noise1(grid+6));
                    float fleck = (1-smoothstep(.021,.092+aa,length(tiny)))*smoothstep(.48,.94,noise1(grid));
                    rain += .38*fleck*_RainIntensity*(1-smoothstep(.001,.005,pixel));
                    rain *= 1-smoothstep(.003,.017,pixel);
                }
                float fres=pow(saturate(1-abs(dot(normalize(i.n),normalize(_WorldSpaceCameraPos-i.w)))),3);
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
                    // Only the overhead panes carry this coating. Retain the
                    // interior light reflected in the glass when darkened.
                    float density=saturate(_Shade*_RoofFilm);
                    float transmission=exp2(-6.45*density);
                    pane=1-(1-pane)*transmission;
                    float3 midnight=float3(.0068,.0115,.0186)+float3(.052,.032,.019)*roomGlow;
                    colour=lerp(colour,midnight,density);
                    glint*=1-.92*density;
                }
                return half4(colour+glint*half3(.76,.85,1),saturate(pane+rain));
            }
            ENDCG
        }
    }
}
