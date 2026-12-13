Shader "Tide House/Submerged surface"
{
    Properties
    {
        _Night ("Night", Range(0,1)) = 0
        [HideInInspector] _CoastSun ("Sun direction and daylight",Vector) = (0,1,0,0)
        [HideInInspector] _CoastClockOffset ("Instance clock", Float) = 0
        [NoScaleOffset] _Wash("Refracted light",2D)="black"{}
        [NoScaleOffset] _StarWash("Starry tide",2D)="black"{}
        _Wetness ("Squall", Range(0,1)) = 0
        [HideInInspector] _SurfaceSnow ("Falling snow", Float) = 0
        _SkyTint ("Sea light", Color) = (.42,.72,.74,1)
        [HideInInspector] _CrownGust ("Shared wind and clock offset", Vector) = (0,0,0,0)
        [HideInInspector] _RainIntensity ("Rain", Float) = 0
        [HideInInspector] _SnowAmount ("Snow", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry+2" }
        Cull Front
        Pass
        {
            CGPROGRAM
            #pragma target 3.0
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "Lighting.cginc"
            #include "MarineDaylight.cginc"

            float _Wetness, _Night, _RainIntensity, _SnowAmount, _SurfaceSnow;
            float4 _CrownGust, _SkyTint;

            // JejuSeaDetail also declares the spray functions used by the top face.
            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }
            #include "Assets/JejuCozyLoft/Shaders/JejuSeaDetail.cginc"

            struct InData { float4 vertex : POSITION; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct OutData { float4 pos : SV_POSITION; float3 p : TEXCOORD0; UNITY_VERTEX_OUTPUT_STEREO };

            OutData vert(InData v)
            {
                UNITY_SETUP_INSTANCE_ID(v);
                OutData o;
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                // Both sides of the shared mesh must use the same phase even
                // during a squall. Wetness changes amplitude, never clock speed.
                float4 wp = mul(unity_ObjectToWorld, v.vertex);
                wp.y += SeaSwell(wp.xz, _Time.y);
                o.p = wp.xyz;
                o.pos = mul(UNITY_MATRIX_VP, wp);
                return o;
            }

            half3 polarLight(float2 water, float viewUp)
            {
                // Several folded, translucent-looking ribbons share the weather clock's 64 second period.
                float phase = frac((_Time.y + _CrownGust.y)/64.0)*6.2831853;
                float2 q = float2(dot(water,float2(.86,.51)),dot(water,float2(-.51,.86)));
                float fold = q.y*.91 + 1.36*sin(q.x*.32+phase) + .45*sin(q.x*.81-phase);
                float loop = fold*1.16 + .48*sin(q.y*.46+q.x*.14-phase);
                float edge = sin(loop);
                float crest = exp2(-8.5*abs(edge));
                float skirt = exp2(-2.9*abs(edge)) * (.52+.48*smoothstep(-.46,.48,cos(loop)*edge));
                float streak = .5+.5*sin(q.x*5.1 + 1.15*sin(q.x*1.35-phase) + fold*1.46 + phase*2);
                streak = lerp(.5,streak,1-saturate(fwidth(q.x*5.1)*.65));
                float veil = .42 + .58*smoothstep(-.8,.85,sin(q.x*.29-q.y*.19+phase));
                float hue = .5+.5*sin(q.x*.25+q.y*.32-phase);
                half3 tint = lerp(half3(.015,.53,.40),half3(.055,.30,.68),smoothstep(.20,.78,hue));
                tint = lerp(tint,half3(.35,.13,.51),smoothstep(.71,.98,hue));
                half3 light = tint * (skirt*(.35+.75*streak) + .40*crest) * veil;
                light += half3(.085,.16,.13)*crest*streak*veil;
                float weather = saturate(.70*_RainIntensity+.30*_CrownGust.x);
                light *= lerp(1,.32,weather);
                light = lerp(light,light*half3(.83,.97,1.23),saturate(_SnowAmount));
                return light*smoothstep(.025,.51,viewUp);
            }

            // A small refracted shift leaves both eyes looking at the same
            // distant sky. The projected hemisphere has no seam at the zenith.
            sampler2D _StarWash;
            half3 midnightCurrent(float3 ray,float2 swell,float opening,float clarity)
            {
                float2 pull=swell*(.011+.017*saturate(_CrownGust.x));
                float3 bent=normalize(ray+float3(pull.x,0,pull.y));
                float2 q=bent.xz*rsqrt(max(.65,1+bent.y));
                half3 sky=tex2D(_StarWash,q*.481+.5).rgb;
                float glass=smoothstep(.043,.39,bent.y)*(.54+.46*opening);
                half3 ice=lerp(half3(1,1,1),half3(.82,.96,1.14),saturate(_SnowAmount));
                return sky*ice*glass*(.155+.52*clarity);
            }
            // Keep the rings within their cells and scatter the onset,
            // period, radius, location and visible arc independently.
            float impacts(float2 grid,float cycle,float rain)
            {
                float2 cell=floor(grid);
                float3 h=frac(cell.xyx*float3(.1031,.113,.0973));
                h+=dot(h,h.yzx+33.33);
                float3 seed=frac((h.xxy+h.yzz)*h.zyx);
                float stage=cycle*(27+floor(seed.z*26))+seed.x;
                float age=frac(stage);
                float2 centre=frac(seed.yz*float2(13.83,31.17)+floor(stage)*float2(.671,.372))-.5;
                float2 q=frac(grid)-.5-.55*centre;
                float keep=smoothstep(.1,.67,saturate(seed.y*rain+.23*rain));
                float radius=.017+(.14+.066*seed.x)*age;
                float d=length(q);
                float aa=max(.005,min(.062,fwidth(d)*.77));
                float ring=1-smoothstep(.005,.012+aa,abs(d-radius));
                float arc=smoothstep(-.03,.033,dot(q,seed.zy-.5));
                float wave=.19+.81*arc;
                float glimmer=.53*(1-smoothstep(.009,.026+aa,d))*saturate(1-age*5);
                float envelope=smoothstep(0,.086,age)*(1-smoothstep(.22,.88,age));
                return sqrt(keep)*(glimmer+wave*ring*envelope)*(1-saturate(2.1*(fwidth(grid.x)+fwidth(grid.y))));
            }
            half3 surfaceWeather(half3 water,float2 p,float up)
            {
                float phase=frac((_Time.y+_CoastClockOffset)/64.0);
                float a=phase*6.2831853;
                float wind=saturate(_CrownGust.x), rain=saturate(_RainIntensity), snow=saturate(_SurfaceSnow);
                float facing=smoothstep(.08,.53,up);
                UNITY_BRANCH if (wind>.08) {
                    float along=dot(p,float2(.83,.56)), across=dot(p,float2(-.56,.83));
                    float band=across*2.14+sin(along*.48+a)*.76-a*4;
                    float pendulum=sin(across*3.19+along*1.23-a*5+sin(along*.64));
                    float crossing=sin(along*4.71-across*1.76+pendulum+a*3);
                    float ridge=sin(band+.46*pendulum+.18*crossing)+.28*sin(band*2+along*.52+a);
                    float froth=MoonLace(p*1.72+float2(.061*crossing,.076*pendulum),MarineDrift());
                    float crest=smoothstep(.11,1.14,ridge)*(.23+.51*froth+.26*crossing*crossing);
                    float windy=smoothstep(.08,.78,wind);
                    half3 swellTint=lerp(half3(.15,.29,.29),half3(.060,.15,.18),_Night);
                    water*=1-facing*windy*(1-crest)*.20;
                    water+=.57*swellTint*crest*windy*facing*(.65+.35*sin(along*1.84+pendulum+a));
                }
                UNITY_BRANCH if (rain>.009) {
                    float2 tilted=float2(.91*p.x+.38*p.y,.96*p.y-.29*p.x);
                    float patch=.38+.62*smoothstep(-.35,.78,sin(p.x*.67+p.y*.35+a)+.48*cos(p.y*.88-a));
                    tilted+=.133*float2(sin(p.y*3.2+a*2),cos(p.x*2.7-a*3));
                    float2 spray=float2(dot(tilted,float2(.64,.77)),dot(tilted,float2(-.77,.64)));
                    float rings=patch*(impacts(tilted*1.64,phase,rain)+.63*impacts(spray*2.74+14.39,phase,rain));
                    water+=half3(.096,.183,.218)*rings*smoothstep(.01,.66,rain)*facing*lerp(1,.62,_Night);
                }
                UNITY_BRANCH if (snow>.009) {
                    float2 q=p*.81+float2(.14*cos(a),.18*sin(a));
                    float2 id=floor(q);float seed=frac(sin(dot(id,float2(12.97,78.23)))*1573.15);
                    float2 uv=frac(q)-.5-.5*float2(sin(seed*46.3),cos(seed*27.8));
                    float speck=1-smoothstep(.028,.072+min(.08,fwidth(uv.x)),length(uv));
                    float melt=.5-.5*cos(a*8+seed*6.283);
                    water=lerp(water,water*half3(.90,.99,1.07)+half3(.042,.061,.078),snow*facing);
                    water+=half3(.29,.34,.36)*speck*melt*snow*facing;
                }
                return water;
            }

            fixed4 frag(OutData i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 p = i.p.xz;
                float t = _Time.y;
                float ripple = sin(p.x*2.87+sin(p.y*3.1+t*.4)+t*.75)*.46 + sin(p.y*1.9-p.x*.94+t*.59)*.30;
                float3 ray = i.p-_WorldSpaceCameraPos;
                float distanceToSurface = length(ray);
                float up = ray.y/max(.001,distanceToSurface);
                half3 day = lerp(half3(.045,.22,.26),_SkyTint.rgb*half3(.48,.82,.84),saturate(up+ripple*.15));
                day += half3(.10,.20,.16)*smoothstep(.50,.77,ripple)*saturate(up+.2);
                UNITY_BRANCH if(_CoastSun.w>.001) {
                    float3 view=ray/max(.001,distanceToSurface);
                    float2 drift=MarineDrift();
                    float2 swell=float2(sin(p.x*.92+p.y*.48+drift.x),cos(p.y*.83-p.x*.41+drift.y));
                    swell+=.37*float2(sin(2.46*p.y+1.84*p.x+drift.y),cos(2.8*p.x-p.y+drift.x));
                    float2 fineUV=float2(7.4*p.x+5.1*p.y,8.7*p.y-2.6*p.x);
                    swell+=.22*sin(fineUV+float2(drift.x,drift.y)*3+swell.yx)*(1-saturate(fwidth(fineUV)*.35));
                    float3 normal=normalize(float3(.18*swell.x,1,.17*swell.y));
                    float incidence=dot(view,normal);
                    float window=smoothstep(.62,.72,incidence);
                    float alignment=saturate(dot(normalize(view+float3(swell.x,0,swell.y)*.085),UnderwaterSun()));
                    float glint=pow(alignment,29)*(.72+.28*ripple)+pow(alignment,140)*.35;
                    half3 deep=lerp(half3(.006,.084,.14),half3(.012,.27,.275),saturate(incidence));
                    half3 sky=lerp(half3(.095,.46,.58),half3(.31,.72,.74),saturate(incidence+ripple*.34));
                    half3 sunWindow=lerp(deep,sky,window)+half3(.84,.65,.32)*glint;
                    sunWindow*=.80+.33*ShaftField(p,drift);
                    sunWindow+=half3(.22,.32,.27)*(1-smoothstep(.012,.062,abs(incidence-.675)))
                        *(.35+.65*smoothstep(-.1,.67,ripple));
                    day=lerp(day,sunWindow,_CoastSun.w);
                }
                half3 night = half3(.003,.009,.023)+half3(.003,.008,.014)*smoothstep(.42,.81,ripple);
                UNITY_BRANCH if (_Night>.001) {
                    float a=frac((_Time.y+_CoastClockOffset)/64.0)*6.2831853;
                    float clearing=smoothstep(-.36,.72,sin(.15*p.x+.083*p.y+.37*sin(a))+.42*cos(.19*p.y-a));
                    // See the sky through the refracted cone; outside it the water reflects the reef.
                    float2 drift=MarineDrift();
                    float2 small=p*float2(5.1,4.8);
                    float2 swell=float2(sin(p.x*1.56+p.y*.77+2*drift.x),cos(p.y*1.72-p.x*.57+2*drift.y));
                    swell+=.42*sin(small.yx+drift*2.8+.63*swell);
                    float2 wavelet=sin(p*float2(14,9.4)+small.yx-swell+drift.yx*2.4);
                    swell+=.18*wavelet*(1-saturate(fwidth(p)*4));
                    float3 viewDir=ray/max(.001,distanceToSurface);
                    float3 n=normalize(float3(.098*swell.x,1,.115*swell.y));
                    float cosI=saturate(dot(viewDir,n));
                    float cone=smoothstep(.57,.74,cosI);
                    float reflection=1-smoothstep(.018,.078,abs(cosI-.66));
                    float clarity=saturate(1-.66*_RainIntensity-.25*_CrownGust.x);
                    night+=half3(.002,.012,.019)*cone*(.5+.50*clearing)*clarity;
                    night+=half3(.021,.052,.058)*reflection*clarity*(.34+.66*clearing);
                    float refracted=MoonLace(p*1.22+.23*swell,drift);
                    night+=half3(.014,.055,.077)*refracted*clarity*(.12+.39*cone+.25*reflection);
                    night+=polarLight(p+.16*swell,up)*(.042+.108*clearing)*(.51+.49*cone);
                    night+=midnightCurrent(viewDir,swell,cone,clarity);
                    float3 alignment=normalize(viewDir+float3(.121*swell.x,0,.125*swell.y));
                    float spot=saturate(dot(alignment,UnderwaterSun()));
                    night+=half3(.115,.224,.269)*(.40*pow(spot,26)+.66*pow(spot,175))*clarity;
                    float3 moonRay=normalize(_CoastSun.xyz+float3(.045*ripple,0,.022*sin(p.x*.91+a)));
                    float glint=pow(saturate(dot(ray/max(.001,distanceToSurface),moonRay)),94);
                    night+=half3(.09,.145,.19)*glint*(.34+.66*smoothstep(-.36,.44,ripple))*(1-.77*_RainIntensity);
                }
                half3 surface = surfaceWeather(lerp(day,night,_Night),p,up);
                float lum = saturate(dot(_LightColor0.rgb,float3(.28,.57,.15))*.90+.17);
                half3 haze=ReefWaterTint(_Night,_CoastSun.w);
                float visibility=ReefTransmission(distanceToSurface)*lerp(1,.50+.50*smoothstep(.04,.34,up),_CoastSun.w);
                half3 water=lerp(haze,TideReefColor(surface,_Night),visibility);
                UNITY_BRANCH if(_CoastSun.w>.001) water+=WaterColumnLight(_WorldSpaceCameraPos,i.p);
                water+=_Night*MoonPath(_WorldSpaceCameraPos,i.p,1-.68*saturate(_RainIntensity));
                return fixed4(water,1);
            }
            ENDCG
        }
    }
}
