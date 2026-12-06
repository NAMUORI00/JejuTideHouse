Shader "JejuCozyLoft/JejuCinemaSea"
{
    Properties
    {
        _FleetGlow ("Fishing grounds",Float)=0
        _DeepColor ("Deep Sea Color", Color) = (0.04, 0.12, 0.22, 1)
        _ShallowColor ("Shallow Horizon Color", Color) = (0.14, 0.34, 0.46, 1)
        _SkyTint ("Sky Reflection Tint", Color) = (0.76, 0.56, 0.42, 1)
        _Wetness ("Storm Chop", Range(0, 1)) = 0
        [HideInInspector] _CrownGust ("Shared wind and clock offset", Vector) = (0,0,0,0)
        _SnowAmount ("Winter Mist", Range(0, 1)) = 0
        _RainIntensity ("Rain Ripples", Range(0, 1)) = 0
        [HideInInspector] _CoastSun ("Sun direction and daylight",Vector) = (0,1,0,0)
        [HideInInspector] _CoastClockOffset ("Instance clock", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "../../TideHouse/Materials/MarineDaylight.cginc"

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _SkyTint;
            float _Wetness;
            float4 _CrownGust;
            float _SnowAmount;
            float _RainIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                UNITY_FOG_COORDS(1)
                UNITY_VERTEX_OUTPUT_STEREO
            };

            float _FleetGlow;
            float4 _Ground0,_Ground1,_Ground2,_Ground3,_Ground4;
            float LampTrack(float2 p,float4 boat,float chop){
                float2 view=normalize(_WorldSpaceCameraPos.xz-boat.xz+.00001);
                float2 off=p-boat.xz;float along=dot(view,off);
                float across=abs(dot(float2(-view.y,view.x),off));
                float width=.84+.16*max(along,0);
                float envelope=exp(-across*across/(width*width))*exp(-max(along,0)*.10)*smoothstep(-1.0,.3,along);
                return boat.w*envelope*smoothstep(.44,.71,chop);
            }
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float waveFbm(float2 p, float t)
            {
                // Elongated coastal ocean wave swells (wider along X horizon, tighter along Z depth)
                float2 q1 = float2(p.x * 0.14 + t * 0.18, p.y * 0.46 - t * 0.34);
                float2 q2 = float2(p.x * 0.31 - t * 0.24, p.y * 0.92 - t * 0.52);
                float2 q3 = float2(p.x * 0.72 + t * 0.38, p.y * 1.95 + t * 0.65);
                float n = vnoise(q1) * 0.54 + vnoise(q2 + 13.7) * 0.30 + vnoise(q3 + 29.3) * 0.16;
                return n;
            }

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                float t = _Time.y * (0.75 + _Wetness * 0.55);
                wp.y += sin(wp.z * 0.28 - t * 1.15 + wp.x * 0.06) * 0.10 + cos(wp.x * 0.14 + wp.z * 0.18 - t * 0.85) * 0.07;
                o.worldPos = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, wp);
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 wp = i.worldPos;
                float t = _Time.y;
                float3 V = normalize(_WorldSpaceCameraPos - wp);

                // Smooth organic FBM ocean normal via finite differences (zero periodic polka-dots!)
                float eps = 0.28;
                float hC = waveFbm(wp.xz, t);
                float hX = waveFbm(wp.xz + float2(eps, 0.0), t);
                float hZ = waveFbm(wp.xz + float2(0.0, eps), t);
                float wind = saturate(_CrownGust.x);
                float chop = 0.38 + _Wetness * 0.26 + _RainIntensity * 0.16 + wind*.43;
                float3 N = normalize(float3((hC - hX) * chop * 3.0, 1.0, (hC - hZ) * chop * 3.8));

                // Day/Sunset/Night adaptive water luminance driven by active ambient & directional light
                float3 amb = max(UNITY_LIGHTMODEL_AMBIENT.rgb, float3(0.04, 0.06, 0.10));
                float3 sunCol = _LightColor0.rgb;
                float sunLum = dot(sunCol, float3(0.299, 0.587, 0.114));
                float ambLum = dot(amb, float3(0.299, 0.587, 0.114));
                float dayFactor = saturate(sunLum * 0.72 + ambLum * 0.65);

                // The water deepens outside the shallow ring around the hull.
                float hullDist = length(max(abs(wp.xz-float2(0,-1.50))-float2(6.80,7.30),0.0));
                float shallowMask = (.32+.28*vnoise(wp.xz*.094+23.4))*exp(-length(wp.xz-float2(9,-4))*.037);

                // Grazing Fresnel + Dynamic 24h Time-Matched Sky Horizon Reflection (no stale sunset probe bleed at night!)
                // A distant screen pixel spans many ripples. Average unresolved normals before Fresnel and specular lighting.
                float rippleFootprint=max(length(ddx(wp.xz)),length(ddy(wp.xz)));
                float unresolved=smoothstep(.17,1.65,rippleFootprint);
                N=normalize(lerp(N,float3(0,1,0),unresolved*.83));
                // Long swell and short crossing capillaries travel in different directions.
                // Match the derivative of the displaced mesh before adding fine wave normals.
                float st=t*(.75+_Wetness*.55);
                float slopeA=.10*cos(wp.z*.28-st*1.15+wp.x*.06);
                float slopeB=-.07*sin(wp.x*.14+wp.z*.18-st*.85);
                float2 k=float2(.79,.61), crosswind=float2(-.38,.925);
                float packet=.55+.45*sin(dot(wp.xz,float2(.29,-.14))-.28*t);
                float2 capSlope=k*cos(dot(wp.xz,k)*6.4-t*2.15+.9*hC)*.038*packet
                               +crosswind*cos(dot(wp.xz,crosswind)*9.1+t*2.78)*.021;
                N=normalize(N+float3(-(.06*slopeA+.14*slopeB),0,-(.28*slopeA+.18*slopeB))
                         +float3(capSlope.x,0,capSlope.y)*(1-smoothstep(.045,.48,rippleFootprint))*(.68+wind));
                float ndotv = saturate(dot(N, V));
                float fresnel = pow(1.0 - ndotv, 3.4);
                float3 skyReflect = lerp(amb * 1.15, _SkyTint.rgb * (0.65 + 0.45 * dayFactor), 0.78);

                float3 deepCol = _DeepColor.rgb * (0.28 + dayFactor * 0.92);
                float3 shalCol = _ShallowColor.rgb * (0.30 + dayFactor * 0.92);
                float3 waterCol = lerp(deepCol, shalCol, saturate(shallowMask * 0.72 + fresnel * 0.35));
                waterCol = lerp(waterCol, skyReflect, saturate(fresnel * 0.80 + 0.12));

                // Subtle organic elongated wave ribbon shading (no circular blobs)
                float swellRibbon = smoothstep(0.56, 0.82, hC) * (0.045 + _Wetness * 0.055);
                waterCol += (amb * 0.85 + sunCol * 0.35) * swellRibbon * (1.0-unresolved*.86);

                float wash = saturate((waveFbm(wp.xz*2.5,t)-.47)*3.6 + .13*sin(wp.z*4.1+t*1.6));
                waterCol *= 1.0 - .17*exp(-hullDist*1.3);
                // Trace the rounded hull perimeter; a filled rectangle reads as a flat patch from the terrace.
                float2 hullEdge=abs(wp.xz-float2(0,-1.50))-float2(5.92,6.40);
                float hullSdf=length(max(hullEdge,0))+min(max(hullEdge.x,hullEdge.y),0)-.62;
                float foamMask=(1-smoothstep(.02,.17+.17*_Wetness,abs(hullSdf-.035-.05*hC)))*wash*(.20+.26*wind);
                float3 foamTint = lerp(amb * 1.45 + float3(0.24, 0.32, 0.42), float3(0.92, 0.94, 0.96), dayFactor);
                waterCol = lerp(waterCol, foamTint, foamMask * (0.58 + _Wetness * 0.22));
                float caps = smoothstep(.61,.80,hC)*smoothstep(.45,.80,wash)*wind*wind;
                waterCol = lerp(waterCol,foamTint,caps*(.52-.36*unresolved));

                // Shimmering sunset / moonlit specular highlight highway on wave facets
                float3 L = normalize(_WorldSpaceLightPos0.xyz);
                float3 H = normalize(L + V);
                float specSharp = pow(saturate(dot(N, H)), 180.0) * 1.35;
                float specSoft = pow(saturate(dot(N, H)), 28.0) * 0.28;
                float3 specCol = sunCol * (specSharp + specSoft) * (1.0 - _Wetness * 0.45);

                // Winter mist veil during snow
                float3 col = waterCol + specCol;
                if (_CoastSun.w < .99) {
                    float shelter=saturate(.72*_RainIntensity+.28*wind);
                    float3 R=reflect(-V,N);
                    float skyAngle=smoothstep(.015,.70,R.y);
                    half3 nightSky=lerp(_SkyTint.rgb*half3(.51,.59,.74),half3(.014,.024,.060),skyAngle);
                    float shelf=vnoise(wp.xz*.17+5);
                    half3 depth=lerp(half3(.004,.009,.022),half3(.007,.033,.041),shallowMask*(.48+.52*shelf));
                    float moonDot=saturate(dot(N,normalize(normalize(_CoastSun.xyz)+V)));
                    float gloss=lerp(185,62,shelter);
                    float moon=pow(moonDot,gloss)*(.22+.78*smoothstep(.26,.71,hC))*(1-.73*shelter);
                    half3 moonWater=lerp(depth,nightSky,.07+.87*fresnel)+half3(.27,.35,.47)*moon;
                    moonWater=lerp(moonWater,foamTint,.66*foamMask+.30*caps);
                    col=lerp(col,moonWater,1-_CoastSun.w);
                }
                UNITY_BRANCH if(_CoastSun.w>.001) {
                    float2 drift=MarineDrift();
                    float shelf=vnoise(wp.xz*.073+drift*.22);
                    float shelfDepth=hullDist+11*(shelf-.5);
                    float shoal=1-smoothstep(3,62,shelfDepth);
                    float nearWater=1-smoothstep(65,165,hullDist);
                    half3 clearWater=lerp(half3(.012,.095,.196),half3(.009,.28,.235),shoal);
                    clearWater*=.56+.43*shelf+.43*hC;
                    clearWater=lerp(clearWater,skyReflect,.09+.31*fresnel);
                    col=lerp(col,clearWater,nearWater*_CoastSun.w*.98);
                    // Long but broken glints along the solar bearing. Average fine crests at distance.
                    float along=saturate(dot(-V.xz/max(.001,length(V.xz)),_CoastSun.xz/max(.001,length(_CoastSun.xz))));
                    float crest=smoothstep(.53,.77,hC+.10*(wash-.5));
                    float facets=pow(saturate(dot(N,H)),50);
                    float2 micro=wp.xz*float2(2.45,5.3);
                    float folds=sin(micro.y+micro.x*.58+3.2*drift.x+2.5*hC)
                        +.48*sin(micro.x-micro.y*.74+4.1*drift.y);
                    float comb=lerp(smoothstep(.45,1.21,folds),.20,saturate(fwidth(folds)*1.25));
                    float2 glintUV=float2(wp.x*8.9+wp.z*2.8,wp.z*15.7-wp.x*2.7);
                    float grain=vnoise(glintUV+drift*3+float2(wash,hC)*1.2);
                    float glints=lerp(smoothstep(.56,.84,grain),.19,smoothstep(.28,1.1,rippleFootprint*12));
                    float shimmer=(pow(along,12)*crest*(.22+.78*wash)+facets*.58)*(.08+1.04*comb)*(.09+1.70*glints)*(1-.86*unresolved);
                    col+=half3(.89,.77,.51)*shimmer*_CoastSun.w*(.63+.37*shoal);
                }
                if(_FleetGlow>.002){
                    float chop=waveFbm(wp.xz*1.45,t);
                    float warm=LampTrack(wp.xz,_Ground0,chop)+LampTrack(wp.xz,_Ground2,chop)+LampTrack(wp.xz,_Ground3,chop);
                    float cool=LampTrack(wp.xz,_Ground1,chop)+LampTrack(wp.xz,_Ground4,chop);
                    col+=_FleetGlow*(float3(.85,.47,.16)*warm+float3(.34,.63,.91)*cool);
                }
                col = lerp(col, col * 0.82 + amb * 0.55 + float3(0.10, 0.14, 0.18), _SnowAmount * 0.35);

                float distanceXZ = length(wp.xz-_WorldSpaceCameraPos.xz);
                float saltHaze = smoothstep(52.0, 490.0, distanceXZ)*(.18+.22*_RainIntensity);
                // Coastal shoals retain their turquoise cast, with a bluer offshore band.
                float shelfLight = (1.0-smoothstep(16.0,140.0,hullDist))*_CoastSun.w;
                half3 waterBalance = lerp(half3(.79,.94,1.12), half3(.85,1.035,1.045), shelfLight);
                col *= lerp(half3(1,1,1),waterBalance,dayFactor);
                col = lerp(TidePhotoColor(col, 1.0h-saturate(dayFactor)), _SkyTint.rgb, saltHaze);
                fixed4 outCol = fixed4(col, 1.0);
                UNITY_APPLY_FOG(i.fogCoord, outCol);
                return outCol;
            }
            ENDCG
        }
    }
    FallBack "Mobile/Diffuse"
}
