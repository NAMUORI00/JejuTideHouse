Shader "JejuCozyLoft/JejuCinemaSea"
{
    Properties
    {
        [NoScaleOffset] _Inlet ("Coastal bearings",2D)="black"{}
        _FleetGlow ("Fishing grounds",Float)=0
        [NoScaleOffset] _SlopeField ("Windward wave spectrum",2D)="gray"{}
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
            #pragma target 3.0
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

            sampler2D _Inlet;
            float _FleetGlow;
            float4 _Ground0,_Ground1,_Ground2,_Ground3,_Ground4;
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

            #include "JejuSeaDetail.cginc"
            #include "SeaLens.cginc"
            #include "TideSparkle.cginc"

            v2f vert(appdata v)
            {
                v2f o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                wp.y += SeaSwell(wp.xz, _Time.y);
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

                float rippleFootprint = max(length(ddx(wp.xz)),length(ddy(wp.xz)));
                float unresolved = smoothstep(.17,1.65,rippleFootprint);
                float wind = saturate(_CrownGust.x);
                SeaSurface surf = SeaDetail(wp.xz,t,rippleFootprint,wind);
                WaterLens pond=ReadSeaLens(wp.xz,surf.normal.xz,t,wind);
                float3 N=normalize(surf.normal+float3(pond.slope.x,0,pond.slope.y));
                float hC = surf.height;
                float glimmer = smoothstep(.37,.72,surf.grain + N.z*.72);
                float chopLight = lerp(.16+.84*glimmer,.50,unresolved);
                float2 longUV = float2(dot(wp.xz,float2(.13,.042)),dot(wp.xz,float2(-.024,.26)));
                float reach = vnoise(longUV+float2(t*.091,t*-.22));
                float wavelets = smoothstep(.30,.76,reach+.68*N.z+.34*(surf.grain-.5));
                float horizonMask = smoothstep(.012,.13,rippleFootprint)*(1-smoothstep(1.3,5,rippleFootprint));

                // Day/Sunset/Night adaptive water luminance driven by active ambient & directional light
                float3 amb = max(UNITY_LIGHTMODEL_AMBIENT.rgb, float3(0.04, 0.06, 0.10));
                float3 sunCol = _LightColor0.rgb;
                float sunLum = dot(sunCol, float3(0.299, 0.587, 0.114));
                float ambLum = dot(amb, float3(0.299, 0.587, 0.114));
                float dayFactor = saturate(sunLum * 0.72 + ambLum * 0.65);

                // The water deepens outside the shallow ring around the hull.
                float hullDist = length(max(abs(wp.xz-float2(0,-1.50))-float2(6.80,7.30),0.0));
                float shallowMask = (.32+.28*vnoise(wp.xz*.094+23.4))*exp(-length(wp.xz-float2(9,-4))*.037);

                // _SnowAmount measures snow left on land. A saturated blue horizon
                // means the sky has cleared even if the snow has yet to melt.
                float winterMist = _SnowAmount*smoothstep(.37,.64,_SkyTint.r/max(_SkyTint.b,.001));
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

                float wash = saturate((.61*surf.grain+.39*hC-.47)*3.6 + .13*sin(wp.z*4.1+t*1.6)*(1-unresolved));
                waterCol *= 1.0 - .17*exp(-hullDist*1.3);
                // Trace the rounded hull perimeter; a filled rectangle reads as a flat patch from the terrace.
                float2 hullEdge=abs(wp.xz-float2(0,-1.50))-float2(5.92,6.40);
                float hullSdf=length(max(hullEdge,0))+min(max(hullEdge.x,hullEdge.y),0)-.62;
                float foamMask=(1-smoothstep(.02,.17+.17*_Wetness,abs(hullSdf-.035-.05*hC)))*wash*(.20+.26*wind);
                float3 foamTint = lerp(amb * 1.45 + float3(0.24, 0.32, 0.42), float3(0.92, 0.94, 0.96), dayFactor);
                waterCol = lerp(waterCol, foamTint, foamMask * (0.58 + _Wetness * 0.22));
                float caps = smoothstep(.63,.84,hC)*smoothstep(.42,.85,wash)*wind*wind*(1-unresolved);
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
                    float shelter=saturate(.72*_RainIntensity+.28*wind+.6*winterMist);
                    float3 R=reflect(-V,N);
                    float skyAngle=smoothstep(.015,.70,R.y);
                    half3 nightSky=lerp(_SkyTint.rgb*half3(.51,.59,.74),half3(.014,.024,.060),skyAngle);
                    float shelf=vnoise(wp.xz*.17+5);
                    half3 depth=lerp(half3(.004,.009,.022),half3(.007,.033,.041),shallowMask*(.48+.52*shelf));
                    float moonDot=saturate(dot(N,normalize(normalize(_CoastSun.xyz)+V)));
                    float gloss=lerp(225,66,shelter);
                    float moon=pow(moonDot,gloss)*(.22+.78*smoothstep(.26,.71,hC))*(1-.85*shelter);
                    // Break up the moon path into short, silver facets with a softer halo beneath.
                    moon *= (.28 + 1.65*chopLight)*(1-.69*shelter);
                    moon += .10*pow(moonDot,36)*(1-.87*shelter);
                    float haze = saturate(_RainIntensity*.56 + winterMist*.71);
                    nightSky = lerp(nightSky,half3(.073,.097,.132)*(.74+.55*skyAngle),haze);
                    float facets = saturate(.50 + 2.05*N.z + .71*(surf.grain-.5));
                    depth *= lerp(.63,1.41,facets);
                    nightSky *= lerp(.74,1.25,facets);
                    depth += half3(.001,.012,.012)*shallowMask*(.25+.75*hC);
                    half3 moonWater=lerp(depth,nightSky,.07+.87*fresnel)+half3(.27,.35,.47)*moon;
                    moonWater=lerp(moonWater,foamTint,.66*foamMask+.23*caps);
                    // Warm window light decays just outside the cabin footprint.
                    float pool = exp2(-hullDist*1.05)*smoothstep(.18,.82,hC+.55*(surf.grain-.5));
                    moonWater += half3(.103,.051,.014)*pool*chopLight;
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
                    float shimmer=(pow(along,12)*crest*(.22+.78*wash)+facets*.49)*(.08+1.04*comb)*(.09+1.28*glints)*(1-.86*unresolved);
                    col+=half3(.89,.77,.51)*shimmer*_CoastSun.w*(.63+.37*shoal);
                }
                if(_FleetGlow>.002){
                    // Once individual ripples are subpixel, retain the transverse
                    // variation of the lamp tracks rather than five flat discs.
                    float grain = reach;
                    float streak = lerp(smoothstep(.34,.72,hC+N.z+.42*(surf.grain-.5)),
                                        .09+.59*lerp(grain,.45,smoothstep(1.6,5,rippleFootprint)),unresolved);
                    float warm = _Ground0.w*SeaLight(wp.xz,_Ground0.xz,.85,.124,.092,streak)
                               + _Ground2.w*SeaLight(wp.xz,_Ground2.xz,.85,.124,.092,streak)
                               + _Ground3.w*SeaLight(wp.xz,_Ground3.xz,.85,.124,.092,streak);
                    float cool = _Ground1.w*SeaLight(wp.xz,_Ground1.xz,.85,.124,.092,streak)
                               + _Ground4.w*SeaLight(wp.xz,_Ground4.xz,.85,.124,.092,streak);
                    col+=_FleetGlow*(float3(.85,.47,.16)*warm+float3(.34,.63,.91)*cool);
                }
                // The skerry rides in the same reference frame as the water, while the
                // camera is fixed to the cabin. Only shade the portion of sea near the buoys.
                float2 station=mul(unity_ObjectToWorld,float4(0,0,0,1)).xz+float2(-39,-99);
                float2 rel=wp.xz-station;
                float2 basePos=station-float2(-39,-99);
                float2 offshore=wp.xz-basePos;
                // Only the island-facing slice receives light from the village.
                // Adjacent bearings share an endpoint. Blend radiance rather than
                // sampling a single changing source or sliding a lamp along the road.
                UNITY_BRANCH if(offshore.y< -31 && abs(offshore.x)<225 && offshore.y> -219){
                    float2 centre=_WorldSpaceCameraPos.xz-basePos;
                    float2 ray=offshore-centre;
                    float2 look=ray*rsqrt(max(.0001,dot(ray,ray)));
                    float2 sight=centre+look*(182-dot(centre,look));
                    float bearing=sight.x*rsqrt(max(.0001,dot(sight,sight)));
                    float u=bearing*.5+.5;
                    float4 west=tex2Dlod(_Inlet,float4(u,.25,0,0));
                    float4 east=tex2Dlod(_Inlet,float4(u,.75,0,0));
                    float a=west.x*rsqrt(max(.0001,dot(west.xy,west.xy)));
                    float b=east.x*rsqrt(max(.0001,dot(east.xy,east.xy)));
                    float crossfade=smoothstep(a,max(a+.0002,b),bearing);
                    float breakup=lerp(smoothstep(.37,.80,hC+N.z*.69+.67*(surf.grain-.5)),.13+.54*wavelets,unresolved);
                    float pulse=pow(saturate(.65*breakup+.6*reach-.145),2);
                    float2 ripple=wp.xz+float2(.741,.31)*(reach-.5);
                    float2 lampA=west.xy+basePos,lampB=east.xy+basePos;
                    float beamA=SeaLight(ripple,lampA,.794,.082,.044,.088+.95*pulse);
                    float beamB=SeaLight(ripple,lampB,.794,.082,.044,.088+.95*pulse);
                    half3 amber=half3(.208,.101,.031),white=half3(.085,.141,.182);
                    half3 leftLight=lerp(amber,white,west.z)*west.w*beamA*(1-smoothstep(74,131,length(lampA-wp.xz)));
                    half3 rightLight=lerp(amber,white,east.z)*east.w*beamB*(1-smoothstep(74,131,length(lampB-wp.xz)));
                    float taper=smoothstep(31,72,-offshore.y)*(1-smoothstep(202,219,-offshore.y))*(1-smoothstep(196,225,abs(offshore.x)));
                    col+=lerp(leftLight,rightLight,crossfade)*taper*(1-.51*_RainIntensity-.281*winterMist);
                }
                UNITY_BRANCH if (abs(rel.x)<42 && rel.y<71 && rel.y> -98) {
                    float along=length(rel*float2(.078,.125));
                    float breaker=vnoise(rel*.38+N.xz*1.2-float2(.09,.19)*t);
                    float collar=abs(along-.953-.21*(breaker-.5)-.082*sin(t*1.4+rel.x*.58));
                    float patch=smoothstep(.32,.79,.41*surf.grain+.59*breaker+.17*wavelets);
                    float froth=(1-smoothstep(.045,.248,collar))*patch;
                    float shallow=1-smoothstep(.66,2.16,along);
                    col=lerp(col,col*half3(.58,1.09,.97)+half3(.001,.007,.004),shallow);
                    col+=half3(.13,.19,.21)*froth*(.83+.45*wind);
                    float spec=lerp(.015+.93*smoothstep(.35,.79,hC+.74*N.z+.61*(surf.grain-.5)),
                                     .055+.66*wavelets,unresolved);
                    float ribbon=SeaLight(wp.xz+float2(.44,.11)*(reach-.5),station,1.21,.073,.047,spec);
                    float ruby=SeaLight(wp.xz,station+float2(8,-65.474),.91,.048,.084,spec);
                    float gold=SeaLight(wp.xz,station+float2(-11,-70.15),1.16,.076,.13,spec);
                    col+=(half3(.514,.285,.103)*ribbon+half3(.582,.039,.007)*ruby+half3(.37,.152,.036)*gold)
                         *(1-_CoastSun.w)*(1-.61*_RainIntensity-.286*winterMist);
                }
                // A thin stripe of broken water on gusty crests, with a
                // low-frequency fallback beyond the resolution of the ripple field.
                col *= 1 + horizonMask*(wavelets-.5)*(.34+.23*wind);
                float tips = smoothstep(.69,.96,surf.grain+.52*N.z)*smoothstep(.55,.79,hC);
                col += foamTint*tips*(.019+.27*wind*wind)*(1-unresolved);
                col += float3(.104,.145,.174)*surf.rain*(.72+dayFactor);
                col = lerp(col, col * 0.82 + amb * 0.55 + float3(0.10, 0.14, 0.18), winterMist * 0.17);

                float distanceXZ = length(wp.xz-_WorldSpaceCameraPos.xz);
                float saltHaze = smoothstep(52.0, 490.0, distanceXZ)*(.18+.22*_RainIntensity);
                // Coastal shoals retain their turquoise cast, with a bluer offshore band.
                float shelfLight = (1.0-smoothstep(16.0,140.0,hullDist))*_CoastSun.w;
                half3 waterBalance = lerp(half3(.79,.94,1.12), half3(.85,1.035,1.045), shelfLight);
                col *= lerp(half3(1,1,1),waterBalance,dayFactor);
                col=BrokenLight(col,pond,N,V,_CoastSun.w,saturate(_RainIntensity+.69*_SnowAmount),1-smoothstep(3.1,29,hullDist),_CoastSun.xz,wind);
                float bioHour=frac((_Time.y+_CoastClockOffset)/64.0)*6.2831853;
                float midnight=saturate(1-dayFactor);
                float boom=1-smoothstep(.57,8.6,abs(hullSdf));
                col=BackOfShoal(col,wp.xz,V,N.xz,surf.grain,float2(10.961,-3.482),float2(.20791,-.97815),
                    _RainIntensity,midnight,saturate(.74*wind+.26*_RainIntensity),rippleFootprint,bioHour);
                col+=AgitatedLight(wp.xz,N.xz,surf.grain,hC,foamMask+caps,boom,V.y,
                    midnight,_Wetness,wind,_RainIntensity,winterMist,rippleFootprint,bioHour);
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
