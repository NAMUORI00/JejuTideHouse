Shader "Tide House/Mainland"
{
    Properties
    {
        [NoScaleOffset] _Survey("Mountain relief",2D)="gray"{}
        [HideInInspector] _LandChart("Survey projection",Vector)=(0,0,0,0)
        [HideInInspector] _RidgeClimate("Time and sky",Vector)=(0,0,0,1)
        [HideInInspector] _AlpineLight("Raking light",Vector)=(.6,.7,-.4,0)
        [HideInInspector] _RidgeWater("Moisture",Vector)=(0,0,0,0)
        [HideInInspector] _CrownCycle("Seasons",Vector)=(0,1,0,0)
        _VillageLight("Inlet light",2D)="black"{}
        [NoScaleOffset] _ShoreGrain ("Basalt cleave",2D)="gray"{}
        _Forest ("Jeju woodland", 2D) = "gray" {}
        _Seasons ("Spring summer autumn winter",Vector)=(0,1,0,0)
        _SkyTint ("Horizon", Color) = (.58,.70,.80,1)
        _RainIntensity ("Rain", Range(0,1)) = 0
        _Wetness ("Coastal wetness", Range(0,1)) = 0
        _SnowAmount ("Settled snow", Range(0,1)) = 0
        _Night ("World night", Range(0,1)) = 0
        _AlpineSnow ("Summit snow", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" }
        Pass
        {
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "TidePhotoColor.cginc"
            #include "Lighting.cginc"
            #include "Summit.cginc"
            sampler2D _VillageLight;
    half4 _SkyTint,_Seasons;
            sampler2D _Forest,_ShoreGrain;
            half _Night, _RainIntensity, _Wetness, _SnowAmount, _AlpineSnow;
            struct Attributes
            {
                float4 pos:POSITION; float3 normal:NORMAL;
                half4 color:COLOR; float4 profile:TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Interpolators
            {
                float4 pos:SV_POSITION; half4 color:COLOR;
                float3 land:TEXCOORD0; half3 light:TEXCOORD1;
                float distance:TEXCOORD2; UNITY_FOG_COORDS(3)
                float inland:TEXCOORD4;
                float3 porch:TEXCOORD5;
                UNITY_VERTEX_OUTPUT_STEREO
            };
            Interpolators vert(Attributes v)
            {
                Interpolators o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.pos=UnityObjectToClipPos(v.pos);
                o.land=v.pos.xyz;
                half direct=saturate(dot(UnityObjectToWorldNormal(v.normal),_WorldSpaceLightPos0.xyz));
                o.light=UNITY_LIGHTMODEL_AMBIENT.rgb*.85+_LightColor0.rgb*(.09+.61*direct);
                o.color=v.color;
                o.inland=v.profile.x;
                o.porch=v.profile.yzw;
                if(v.profile.x< -1400 && v.profile.x> -1500)o.porch.y=saturate(v.normal.y);
                o.distance=length(mul(UNITY_MATRIX_MV,v.pos).xyz);
                UNITY_TRANSFER_FOG(o,o.pos);
                return o;
            }
            // Very distant houses share the atmospheric pass. Their metrics are
            // in metres from a porch lantern and remain locked to its facade.
            half3 FarmLight(Interpolators i,half3 baseLight,half dusk)
            {
                float3 p=i.porch;
                float2 uv=float2(p.x+p.z*.716,p.y);
                half nearView=1-smoothstep(36,99,i.distance);
                half fade=1-smoothstep(.065,.237,max(fwidth(uv.x),fwidth(uv.y)));
                half relief=nearView*fade;
                half alpha=i.color.a;
                half3 paint=i.color.rgb;
                if(alpha<.15){
                    float curtain=sin(uv.x*21.6+sin(uv.y*.63))*.044+.938+.036*sin(uv.x*4.73);
                    half corners=.84+.16*smoothstep(.49,1.56,abs(p.y+.16));
                    return baseLight*lerp(.953,curtain*corners,relief);
                }
                half3 lit=baseLight;
                if(alpha>.25&&alpha<.303){
                    // Offset irregular basalt courses with soft mortar beds.
                    float2 stone=uv*float2(2.073,4.55);
                    stone.y+=.045*sin(stone.x*3.64)+.028*sin(uv.x*29);
                    float row=floor(stone.y);
                    stone.x+=row*.535+sin(row*12.812)*.41+.088*sin(uv.y*17.31);
                    float2 cell=floor(stone),f=frac(stone);
                    float seed=frac(dot(frac(cell*.1321),frac(cell.yx*.829)*9.749));
                    float2 d=abs(f-.5);
                    float border=max(d.x,d.y)+.076*pow(saturate(min(d.x,d.y)*2),4);
                    float mortar=smoothstep(.394,.505,border);
                    float top=(f.y-.5)*.141+.134*smoothstep(.775,.951,f.y);
                    lit*=lerp(1.01,1.025+seed*.382-.435*mortar+top,relief);
                }else if(alpha>.331&&alpha<.377){
                    half rib=pow(saturate(.5+.5*sin(uv.x*24.2)),7);
                    lit*=1+.191*relief*(rib-.441);
                    lit=lerp(lit,half3(.255,.292,.325),.316*_SnowAmount);
                }else if(alpha>.382&&alpha<.413){
                    half reflection=sin(uv.x*3.14+.379)*.5+.5;
                    lit+=half3(.009,.017,.027)*lerp(.565,reflection,nearView);
                }else{
                    half stucco=sin(uv.x*9.82+sin(uv.y*11.33))*sin(uv.y*15.78);
                    lit*=1+.048*stucco*relief;
                }
                float3 ray=p*float3(.986,.754,1.051);
                half shade=(1-smoothstep(.0,.245,p.y))*(1-smoothstep(.2,1.16,-p.z));
                half radius=1-smoothstep(1.23,2.687,length(ray));
                half glow=shade*radius*(i.inland< -3002?.186:.687)/(.427+dot(ray,ray));
                lit+=paint*half3(.53,.236,.068)*glow*dusk;
                return lit;
            }
            half4 frag(Interpolators i):SV_Target
            {
                half snow=smoothstep(55,81,i.land.y+2.7*sin(.12*i.land.x))*_AlpineSnow;
                float2 slopeUV=float2(i.land.x+.22*i.land.z,i.land.z-.58*i.land.y);
                half woods=dot(tex2D(_Forest,slopeUV*.024).rgb,half3(.24,.65,.11));
                half groves=dot(tex2D(_Forest,slopeUV*.0052+float2(.48,.23)).rgb,half3(.24,.65,.11));
                half textureTone=clamp(.53+2.45*woods+.90*groves,.57,1.48);
                half detail=1-step(.61,i.color.a);
                half3 pigment=i.color.rgb;
                float meadow=smoothstep(17,53,i.inland)*(1-smoothstep(83,145,i.inland));
                float bluff=(1-smoothstep(5,16,i.inland))*smoothstep(-2,2,i.land.y);
                float canopy=smoothstep(.17,.45,groves*2.9+woods*.75);
                pigment+= (1-detail)*(meadow*lerp(half3(.024,.059,.015),half3(.17,.16,.044),canopy)
                          +bluff*half3(.057,.051,.038)*(.65+.35*sin(i.land.y*5.2+i.land.x*.085)));
                pigment*=lerp(half3(.83,.96,.81),half3(1.13,1.13,.91),canopy)*(1-detail)+detail;
                float region=.5+.25*cos(i.land.x*.094+i.land.z*.137)+.25*sin(i.land.x*.22-i.land.z*.081);
                float grove=region*smoothstep(.06,.24,i.color.g)*smoothstep(-.018,.047,i.color.g-i.color.r);
                float alpine=smoothstep(10,72,i.land.y);
                pigment*=lerp(half3(1,1,1),half3(.78,.95,1.04),alpine*.66);
                pigment=lerp(pigment,pigment*half3(1.34,1.15,.86),grove*_Seasons.x);
                pigment=lerp(pigment,half3(.49,.219,.082),grove*_Seasons.z*.78);
                pigment*=1-_Seasons.w*(.105+.32*grove);
                half3 surface=lerp(pigment*lerp(textureTone,1,detail)*(1-.16*_Wetness),half3(.77,.80,.79),snow*.88);
                half mist=1-exp(-max(0,i.distance-105)*(.00105+.0038*_RainIntensity+.00095*_SnowAmount));
                half3 aerial=_SkyTint.rgb*half3(.86,.95,1.05);
                half3 lit=surface*i.light;
                float2 bayCoord=(i.land.xz+float2(288,275))/float2(576,144);
                half3 wash=tex2D(_VillageLight,bayCoord).rgb;
                half mask=(1-detail)*(1-smoothstep(65,90,i.inland))*smoothstep(1.5,4.8,i.inland)*smoothstep(.93,2.38,i.land.y);
                lit*=1-.71*wash.r*mask;
                lit+=mask*surface*(wash.g*half3(.485,.241,.084)+wash.b*half3(.194,.222,.241));
                float dusk=smoothstep(.20,.90,_Night);
                if(i.color.a<.15){
                    // The low-alpha band encodes the output of individual rooms. Adjacent
                    // muntins and the dimmer curtain edge are geometry, stable for both eyes.
                    half gain=saturate((i.color.a-.016)*7.68);
                    half3 lamp=i.color.rgb*half3(1,.68,.39)*(.108+.962*gain*gain);
                    lit=lerp(half3(.08,.15,.19)*i.light,lamp,dusk);
                }else if(detail>.5){
                    float2 pc=float2(i.land.x+i.land.y*.37,i.land.z+i.land.y*.62);
                    half leaf=smoothstep(.035,.097,i.color.g-i.color.r)*smoothstep(.029,.098,i.color.g-i.color.b);
                    half fleck=tex2D(_Forest,pc*.198).r;
                    half wisp=sin(.94*pc.x+1.27*pc.y)*sin(.73*pc.y-2.05*pc.x);
                    lit*=1+.061*wisp+leaf*(.16*wisp+.47*fleck-.094);
                    lit=lerp(lit,half3(.096,.113,.134),leaf*_SnowAmount*.36);
                }
                // d is measured inland from the real shoreline on both the rock
                // apron and the mountain skirt. Fade relief well before the roofs.
                float rockWeight=(1-smoothstep(4.5,9.7,i.inland))*step(-6,i.inland)*
                                 (1-smoothstep(3.62,5.37,i.land.y))*(1-detail);
                float3 gx=ddx(i.land),gy=ddy(i.land);
                UNITY_BRANCH if(rockWeight>.001){
                    float3 p=i.land;
                    float3 w=abs(cross(gx,gy));
                    w/=max(.00000001,max(w.x,max(w.y,w.z)));
                    w*=w;w*=w;w/=max(.001,w.x+w.y+w.z);
                    half fine=tex2Dgrad(_ShoreGrain,p.zy*.463+.317,gx.zy*.463,gy.zy*.463).g*w.x+
                              tex2Dgrad(_ShoreGrain,p.xz*.463,gx.xz*.463,gy.xz*.463).g*w.y+
                              tex2Dgrad(_ShoreGrain,p.xy*.463+.491,gx.xy*.463,gy.xy*.463).g*w.z;
                    float3 r=float3(.72,-.19,-.68),s=float3(.46,.86,.29);
                    half pits=tex2Dgrad(_ShoreGrain,float2(dot(p,r),dot(p,s))*1.31,
                            float2(dot(gx,r),dot(gx,s))*1.31,float2(dot(gy,r),dot(gy,s))*1.31).g;
                    half grain=lerp(fine,pits,.29);
                    half lava=smoothstep(.052,.237,grain);
                    half3 colour=lerp(half3(.064,.073,.078),half3(.242,.22,.19),lava);
                    half wet=smoothstep(.06,1.29,p.y+.69*(grain-.187));
                    half lichen=smoothstep(.262,.396,pits+groves*.44)*saturate(1-abs(p.y-.64)*1.66);
                    colour=lerp(colour,half3(.135,.158,.089),lichen*.54);
                    colour*=lerp(half3(.29,.44,.46),half3(.89,.91,.91),wet);
                    colour*=.62+.73*i.color.g+.72*grain;
                    half3 rock=colour*(i.light+half3(.012,.019,.032))*(1-.20*_Wetness);
                    rock+=half3(.004,.009,.015)*(1-wet);
                    rock+=colour*(wash.g*half3(.24,.129,.058)+wash.b*half3(.121,.142,.185));
                    lit=lerp(lit,rock,rockWeight);
                }
                // Static fittings share the terrain material. Profile carries the
                // lens output and the top-facing fraction of each pressed cap.
                UNITY_BRANCH if(i.inland< -1400 && i.inland> -1500){
                    half horizontal=saturate(i.porch.y);
                    half rime=smoothstep(.25,.96,_SnowAmount)*smoothstep(.49,.91,horizontal);
                    half3 enamel=lerp(i.color.rgb,half3(.62,.67,.71),rime)*(.9-.2*_Wetness);
                    half3 glow=wash.g*half3(.73,.46,.22)+wash.b*half3(.306,.426,.56);
                    half3 ambient=half3(.042,.06,.089)+i.light*.83+glow*.44;
                    lit=enamel*ambient*(.8+.2*horizontal)+dusk*i.color.rgb*i.porch.x;
                }
                UNITY_BRANCH if(i.inland< -3000)lit=FarmLight(i,lit,dusk);
                // Expose the shaded coastal ridge gently after dark, before the weather haze.
                half3 color=lerp(TidePhotoColor(lit*(1.035h+.05h*dusk),dusk),aerial,mist);
                UNITY_APPLY_FOG(i.fogCoord,color);
                UNITY_BRANCH if(_AlpineLight.w>.5 && i.inland>93){
                    float2 chart=i.land.xz*_LandChart.xy+_LandChart.zw;
                    float zone=smoothstep(93,178,i.inland)*smoothstep(.0,.083,min(chart.x,1-chart.x));
                    float2 slope=float2(i.land.x*.74+i.land.z*.63,.84*i.land.z-i.land.y*1.67);
                    float3 canopy=tex2D(_Forest,slope*.0112).rgb;
                    color=lerp(color,SummitColor(i.land,canopy,smoothstep(87,250,i.inland)),zone);
                }
                return half4(color,1);
            }
            ENDCG
        }
    }
}
