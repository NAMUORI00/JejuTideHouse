Shader "Tide House/Subsea"
{
    Properties {
        _Night("Night",Float)=0 _Kelp("Kelp",Float)=0 _Tint("Material tint",Color)=(.65,.74,.64,1) _Backdrop("Distant water",Float)=0 _Fish("Silver fish",Float)=0
        [HideInInspector] _ReefCurrent ("Water movement", Range(0,1)) = 0
        [HideInInspector] _DiverHead("Local diver",Vector)=(0,0,0,0)
        _Seabed("Tidal bank",Float)=0
        [NoScaleOffset] _Wash("Refracted light",2D)="black"{}
        _Gravel("Tidal gravel",2D)="white"{}
        _GravelBump("Tidal gravel relief",2D)="bump"{}
        _Lava("Weathered rock",2D)="white"{}
        _KelpBlade("Photographed brown kelp",2D)="gray"{}
        _Coralline("Jeju crustose coralline algae",2D)="gray"{}
        _LavaBump("Weathered rock relief",2D)="bump"{}
        _Guide ("Photoluminescent enamel", Float) = 0
        [HideInInspector] _CoastSun ("Sun direction and daylight",Vector) = (0,1,0,0)
        [HideInInspector] _CoastClockOffset ("Instance clock", Float) = 0
    }
    SubShader {Tags {"RenderType"="Opaque" "DisableBatching"="True"} Cull Off
        Pass {
        Tags {"LightMode"="ForwardBase"}
        CGPROGRAM
        #pragma target 3.0
        #pragma vertex vert
        #pragma fragment frag
        #pragma multi_compile_instancing
        #include "UnityCG.cginc"
        #include "Lighting.cginc"
        #include "MarineDaylight.cginc"
        #include "ReefCurrent.cginc"
        #include "TideSandlight.cginc"
        float _Seabed;float4 _DiverHead;
        sampler2D _Gravel,_GravelBump,_Lava,_LavaBump,_Coralline,_KelpBlade;
        half4 _Tint;float _Backdrop,_Fish,_Night,_Kelp,_Guide;
        struct MeshIn {float4 vertex:POSITION;float3 normal:NORMAL;float4 color:COLOR;float2 body:TEXCOORD0;float4 individual:TEXCOORD1;float2 route:TEXCOORD2;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct P {float4 pos:SV_POSITION;float3 w:TEXCOORD0;float3 n:TEXCOORD1;float4 color:COLOR;float2 body:TEXCOORD2;float species:TEXCOORD3;float3 eye:TEXCOORD4;UNITY_VERTEX_OUTPUT_STEREO};
        // Wide markings survive mip scale without crawling. Values are
        // scene-linear: no dependence on a bloom stack or eye-specific UV.
        half3 lacquer(float4 uv,float kind,float sheen,float up,float fleck)
        {
            float part=uv.w*8;
            float x=uv.x,y=uv.y;
            float2 footprint=fwidth(uv.xy);
            float ink=1-smoothstep(.032,.18,footprint.x+footprint.y);
            float warm=1-step(1.5,kind),amethyst=step(2.5,kind);
            half3 dark=lerp(half3(.009,.026,.071),half3(.018,.017,.071),warm);
            half3 silk=lerp(half3(.017,.292,.251),half3(.025,.195,.377),warm);
            half3 light=lerp(half3(.085,.454,.61),half3(.06,.426,.681),warm);
            half3 spice=lerp(half3(.353,.22,.053),half3(.651,.14,.019),warm);
            silk=lerp(silk,half3(.204,.056,.263),amethyst);
            light=lerp(light,half3(.522,.285,.49),amethyst);
            spice=lerp(spice,half3(.536,.19,.153),amethyst);
            if(part>3.5){
                float iris=length(uv.xy-.5);
                half3 lens=lerp(dark*.42,half3(.55,.348,.085),smoothstep(.23,.32,iris));
                lens=lerp(lens,dark,smoothstep(.38,.48,iris));
                lens+=half3(.56,.65,.61)*(1-smoothstep(.048,.125,length(uv.xy-float2(.659,.66))));
                return lerp(dark,lens,1-smoothstep(.24,.74,footprint.x));
            }
            if(part>.5){
                float bar=sin(x*40.55+.74*sin(5*y));
                float trim=smoothstep(.72,.96,y);
                float quill=.25+.75*(.54+.46*bar)*uv.z;
                half3 fin=lerp(lerp(dark,spice,.39),silk,smoothstep(.12,.83,y));
                fin*=.64+.36*lerp(.48,quill,ink);
                fin+=light*(.78*trim+.30*smoothstep(.52,.98,bar)*ink*uv.z);
                fin+=spice*(.29+.48*ink)*(1-smoothstep(.04,.13,abs(y-.65-.06*sin(x*9))));
                return fin*(part>2.5?.71:1);
            }
            float bend=.12*sin(x*12)+.039*cos(x*23);
            float wave=sin(x*17+.72*sin(y*8)+sin(x*7-y*14));
            float streak=abs(y-.52+.11*wave+bend);
            float medial=1-smoothstep(.014,.063+footprint.y*.31,streak);
            float gill=abs(x-.74-.053*sin(.26+y*2.63));
            float height=.34+.46*(1-abs(y-.47))+.18*sheen;
            float swirl=.55*sin(y*13.2+2.24*cos(x*9.51)+wave)+.43*cos(y*5.46-x*22+1.23*wave);
            float seal=smoothstep(-.36,.39,swirl);
            float ribbon=smoothstep(.025,.92,.5+.5*cos(x*31+bend*15+sin(y*3.9)));
            float scale=lerp(ribbon,seal,warm);
            half3 c=lerp(dark,silk,.48*height+.48*scale);
            c=lerp(c,spice,(.6+.28*warm)*(1-scale)*smoothstep(.08,.78,height));
            c=lerp(c,light,(.07+.73*medial)*(.61+.39*ink));
            c+=.26*light*(1-smoothstep(.052,.26,abs(swirl)))*ink;
            c+=half3(.06,.076,.084)*(1-smoothstep(.06,.34,y));
            c*=1-.73*smoothstep(.81,1,y);
            c*=1-.71*ink*(1-smoothstep(.007,.024,gill));
            float2 diamonds=uv.xy*float2(15,6);
            diamonds.x+=.5*floor(diamonds.y);
            float dots=1-smoothstep(.037,.209,length(frac(diamonds)-.5));
            c+=light*(ink*dots*.45*smoothstep(.53,.82,y));
            c+=half3(.035,.069,.077)*(sheen+fleck*.35);
            float lip=abs(y-.41-.185*(1-x));
            c*=1-.82*smoothstep(.878,.984,x)*(1-smoothstep(.014,.045+footprint.y*.41,lip));
            c+=light*.20*sheen*ink*pow(saturate(swirl+.19),3);
            return c*(.56+.39*saturate(.54+up*.56)+.205*fleck);
        }
        P vert(MeshIn v){P o;UNITY_SETUP_INSTANCE_ID(v);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            float a=ReefAngle(_CoastClockOffset);
            o.species=0;o.eye=_WorldSpaceCameraPos;
            float3 fishCenter=v.individual.xyz;
            if(_Fish>.5){
                float seed=v.individual.w;
                float turn=.15*sin(5*a+seed)+.085*sin(3*a-seed*.7);
                float2 heading=float2(cos(turn),sin(turn));
                float3 body=v.vertex.xyz-v.individual.xyz;
                float flex=saturate((.075-v.body.x)/.27);
                float tail=(.047+.014*_ReefCurrent)*flex*flex*sin((94+floor(seed)*2)*a+seed*3.3+v.body.x*12);
                body.z+=tail;
                float2 slip=float2(.058*sin(3*a+seed),.058*cos(4*a+seed));
                float bob=.042*sin(4*a+seed*.83);
                if(v.route.y>.5){
                    // Skinny fold along the rail of a lobe, opposed pectoral strokes.
                    float fan=saturate(1-abs(v.color.a*8-3));
                    float flutter=v.color.y*sin(42*a+seed+v.color.x*1.163);
                    body.y+=.014*fan*flutter;
                    body.z+=.019*fan*flutter*sign(body.z);
                    o.species=v.route.y;
                }
                float2 rotated=float2(heading.x*body.x-heading.y*body.z,heading.y*body.x+heading.x*body.z);
                v.vertex.xz=v.individual.xz+rotated+slip;
                v.vertex.y=v.individual.y+body.y+bob;
                fishCenter+=float3(slip.x,bob,slip.y);
                v.normal.xz=float2(heading.x*v.normal.x-heading.y*v.normal.z,heading.y*v.normal.x+heading.x*v.normal.z);
                if(v.route.x>.5){
                    float2 anchor=mul(unity_ObjectToWorld,float4(0,0,0,1)).xz;
                    float loop=2*a+dot(anchor,float2(.24,.41));
                    float2 radius=v.route.x>1.5?float2(1.38,.82):float2(1.94,.89);
                    // Swim along nested ellipses so even the inside fish
                    // keeps moving forwards around the tightest bend.
                    loop+=fishCenter.x/(.73*radius.x);
                    radius+=float2(.66,.73)*fishCenter.z;
                    float2 drift=radius*float2(sin(loop),cos(loop));
                    float2 forward=normalize(radius*float2(cos(loop),-sin(loop)));
                    float2 side=float2(-forward.y,forward.x);
                    v.vertex.xz=drift+rotated.x*forward+rotated.y*side;
                    fishCenter.xz=drift;
                    v.normal.xz=v.normal.x*forward+v.normal.z*side;
                    float lift=(v.route.x>1.5?.12:.16)*sin(2*loop);
                    v.vertex.y+=lift;fishCenter.y+=lift;
                }
            }
            o.w=mul(unity_ObjectToWorld,v.vertex).xyz;
            o.n=UnityObjectToWorldNormal(v.normal);o.body=v.body;
            if(_Fish>.5){
                float2 school=mul(unity_ObjectToWorld,float4(0,0,0,1)).xz;
                float2 surge=.29*ReefSurge(school,a);
                o.w.xz+=surge;
                float3 center=mul(unity_ObjectToWorld,float4(fishCenter,1)).xyz;
                center.xz+=surge;
                // Turn the whole animal away from the diver, including its
                // fins. Shared head data keeps a coherent silhouette in both
                // eyes. The last few centimetres contract into the pivot.
                float3 viewer=_WorldSpaceCameraPos.xyz;
                #if defined(USING_STEREO_MATRICES)
                    viewer=(unity_StereoWorldSpaceCameraPos[0]+unity_StereoWorldSpaceCameraPos[1])*.5;
                #endif
                viewer=lerp(viewer,_DiverHead.xyz,_DiverHead.w);
                float3 delta=center-viewer;
                float d=length(delta);
                float3 away=delta/max(.09,d);
                float dive=1-smoothstep(.09,1.82,d);
                float2 turnOut=float2(away.z,-away.x);
                float3 escape=float3(away.x,.42*away.y,away.z)*(.94*dive);
                escape.xz+=turnOut*(.39*dive);
                escape.y=clamp(escape.y,-.31,max(0,-.48-center.y));
                float k=smoothstep(.035,.40,ReefViewerDistance(center,_DiverHead));
                o.w=center+escape+(o.w-center)*k;
            }
            if(_Kelp>.5){
                o.species=v.individual.w;
                if(o.species>1.5){
                    float h=v.individual.z;
                    float2 flow=ReefSurge(v.individual.xy,a-.32*h);
                    float flex=h*h/(1+.62*h);
                    o.w.xz+=flex*(.43*flow+.073*float2(sin(8*a+o.w.z*2-h*3),cos(6*a+o.w.x-h*2)));
                    o.w.y-=.042*flex*dot(flow,flow);
                    o.n.y-=dot(o.n.xz,flow)*h*.22;
                }else{
                float h=max(0,v.vertex.y);
                float3 foot=mul(unity_ObjectToWorld,float4(0,0,0,1)).xyz;
                float2 flow=ReefSurge(foot.xz,a-.35*h);
                float along=sin(9*a+dot(foot.xz,float2(.5,.8))+v.vertex.x*4-h*4);
                float scale=length(mul((float3x3)unity_ObjectToWorld,float3(0,1,0)));
                float2 bend=h*h*scale*(.41*flow+.075*float2(along,-along));
                o.w.xz+=bend;o.w.y-=h*dot(bend,bend)*.21;
                o.n.y-=dot(o.n.xz,flow)*h*.30;
                }
            }
            o.pos=mul(UNITY_MATRIX_VP,float4(o.w,1));o.color=v.color;return o;}
        half4 frag(P i):SV_Target{
            if(_Guide>.5){
                float range=length(i.w-i.eye);
                float3 enamel=lerp(float3(.18,.31,.29),float3(.70,.52,.24),i.color.r);
                float shading=.84+.16*abs(dot(normalize(i.n+float3(.0001,0,0)),float3(.42,.82,.38)));
                return half4(lerp(ReefWaterTint(_Night,_CoastSun.w),enamel*shading*lerp(1,.48,_Night),ReefTransmission(range)),1);
            }
            float lum=saturate(dot(_LightColor0.rgb,float3(.28,.57,.15))*.90+.17);
            half3 haze=ReefWaterTint(_Night,_CoastSun.w);
            if(_Backdrop>.5){
                clip(-i.eye.y-.04);
                UNITY_BRANCH if(_CoastSun.w>.001) haze+=WaterColumnLight(i.eye,i.w);
                return half4(haze+_Night*MoonPath(i.eye,i.w,1-.72*_ReefCurrent),1);
            }
            float2 p=i.w.xz;float t=_Time.y;p+=float2(sin(p.y*.91+t*.09),sin(p.x*1.7-t*.12))*.16;
            float s=sin(p.x*6.4+sin(p.y*3.65+t*.71)+sin(p.y*2.0-p.x*.65+t*.52))*.46
                    +sin(p.y*4.11+sin(p.x*3.61-t*.39)-p.x*1.3+t*.46)*.42;
            float sandRipple=sin(p.y*35+sin(p.x*1.37+p.y*.84)*3.6+sin(p.x*4.2)*.64);
            half3 col=_Tint.rgb*(.62+.43*lum)*(.91+.056*sandRipple);
            col+=float3(.12,.17,.13)*pow(saturate(1-abs(s)*5.5),4)*lum;
            UNITY_BRANCH if(_Seabed>.5){
                float2 pos=i.w.xz;
                float bands=sin(pos.x*.64+pos.y*.34+.86*sin(pos.y*.53))+.54*cos(pos.y*.82-pos.x*.21);
                float stone=max(i.color.r,smoothstep(.22,1.16,bands)*.88);
                float2 gravelUV=pos*.46+float2(.13*sin(pos.y*.49),.10*cos(pos.x*.41));
                float2 lavaUV=float2(.83*pos.x+.55*pos.y,-.55*pos.x+.83*pos.y)*.39;
                float3 g=tex2D(_Gravel,gravelUV).rgb, b=tex2D(_Lava,lavaUV).rgb;
                float3 gn=UnpackNormal(tex2D(_GravelBump,gravelUV)), bn=UnpackNormal(tex2D(_LavaBump,lavaUV));
                float2 bnWorld=float2(.83*bn.x-.55*bn.y,.55*bn.x+.83*bn.y);
                float3 geometric=normalize(i.n);
                float3 rockDetail=float3(bnWorld.x,0,bnWorld.y);
                UNITY_BRANCH if(i.color.r>.5){
                    float3 weight=pow(abs(geometric),4);
                    weight/=max(.001,weight.x+weight.y+weight.z);
                    float2 ux=i.w.zy*.39+float2(.37,.14), uz=i.w.xy*.39+float2(.17,.61);
                    b=b*weight.y+tex2D(_Lava,ux).rgb*weight.x+tex2D(_Lava,uz).rgb*weight.z;
                    float2 nx=UnpackNormal(tex2D(_LavaBump,ux)).xy, nz=UnpackNormal(tex2D(_LavaBump,uz)).xy;
                    rockDetail=rockDetail*weight.y+float3(0,nx.y,nx.x)*weight.x+float3(nz.x,nz.y,0)*weight.z;
                }
                float3 relief=lerp(float3(gn.x,0,gn.y),rockDetail,stone);
                float3 normal=normalize(geometric+(relief-geometric*dot(relief,geometric))*.76);
                float reliefLight=.71+.35*saturate(dot(normal,normalize(float3(-.56,.79,.34))));
                float3 shell=lerp(g,dot(g,float3(.28,.57,.15)).xxx,.47)*float3(.87,1.02,.90);
                float3 lava=lerp(b,dot(b,float3(.28,.57,.15)).xxx,.77)*float3(.31,.39,.38);
                float patina=saturate((i.w.y+4.3)*.74 + .24*sin(pos.y*.89+pos.x*.52));
                lava*=lerp(float3(.62,.76,.67),float3(.90,.94,.94),patina);
                UNITY_BRANCH if(i.color.r>.5){
                    // Pink crust lives on patches of exposed rock. Oblique projection keeps the
                    // field photograph legible on both ledges and vertically fractured faces.
                    float2 rockUV=float2(dot(i.w,float3(.84,.13,.51)),dot(i.w,float3(-.22,.88,.38)));
                    float3 encrusted=tex2D(_Coralline,rockUV*1.69+.12*sin(rockUV.yx*2.71)).rgb;
                    float cover=b.r*.66+.32*sin(rockUV.x*1.18+sin(rockUV.y*.87))+.21*cos(rockUV.y*2.31-rockUV.x);
                    float patch=smoothstep(.38,.68,cover)*smoothstep(-.31,.25,geometric.y+.35);
                    float3 crust=lerp(dot(encrusted,float3(.28,.57,.15)).xxx,encrusted,.61)*float3(.49,.55,.56);
                    lava=lerp(lava,crust,patch*.55);
                }
                col=lerp(shell,lava,stone)*reliefLight*(.72+.49*lum);
                i.n=normal;
            }
            if(_Fish>.5){
                float3 n=i.n*rsqrt(max(.0001,dot(i.n,i.n)));
                float sheen=pow(saturate(1-abs(dot(normalize(i.eye-i.w),n))),3);
                float stripe=(1-smoothstep(.045,.23,abs(i.body.y-.02)))*smoothstep(-.17,-.09,i.body.x)*(1-smoothstep(.09,.15,i.body.x));
                float current=.5+.5*cos(ReefAngle(_CoastClockOffset)*4+i.w.x*1.8+i.w.z*.51);
                if(i.species>.5){
                    col=lacquer(i.color,i.species,sheen,n.y,current);
                }else{
                    half3 pearl=lerp(half3(.22,.84,.83),half3(.49,.41,.84),current);
                    col=i.color.rgb*pearl*(.52+.38*lum);
                    col+=half3(.093,.151,.174)*sheen+half3(.13,.31,.36)*stripe;
                    col+=half3(.092,.074,.016)*smoothstep(.11,.207,-i.body.x);
                }
            }
            if(_Kelp>.5){
                float rib=1-smoothstep(.02,.19,abs(i.body.x));
                col=lerp(half3(.050,.15,.115),_Tint.rgb*half3(1.15,.96,.69),i.body.y)*(.80+.20*lum);
                col+=half3(.043,.064,.031)*rib*smoothstep(.0,.22,i.body.y);
            }
            col*=lerp(float3(1,1,1),_Fish>.5?(i.species>.5?float3(.70,.62,.72):float3(.237,.34,.43)):float3(.042,.081,.145),_Night);
            col+=_Night*_Tint.rgb*half3(.008,.021,.039)*(1-saturate(_Fish));
            if(_Kelp>.5 && i.species>1.5){
                float3 N=normalize(i.n+1e-6);
                float edge=1-saturate(abs(dot(N,normalize(i.eye-i.w))));
                float directional=.64+.36*abs(dot(N,normalize(float3(-.47,.79,.38))));
                float leaf=1-step(3.5,i.species);
                float rib=1-smoothstep(.025,.16,abs(i.body.x));
                float veins=.5+.5*cos(i.body.y*53+abs(i.body.x)*7);
                float grain=.5+.5*sin(i.w.x*16+i.w.y*29+sin(i.w.z*23));
                col=i.color.rgb*directional*(.70+.40*lum)*lerp(.93+.07*grain,.91+.10*veins+.13*rib,leaf);
                UNITY_BRANCH if(i.species>2.5 && i.species<3.5){
                    float3 skin=tex2D(_KelpBlade,float2(.5+.49*i.body.x,.01+.98*i.body.y)).rgb;
                    float tone=saturate(dot(skin,float3(.30,.59,.11))*2.2);
                    col*=lerp(float3(.58,.55,.39),float3(.99,.91,.65),tone);
                }
                col+=leaf*i.color.rgb*.15*edge*smoothstep(.25,1,i.body.y);
                float polyp=step(3.5,i.species)*(1-step(5.5,i.species));
                float tissue=(polyp+.62*step(6.5,i.species))*smoothstep(.70,1,i.body.y);
                float3 nocturnal=i.color.rgb*float3(.107,.191,.261)*(.53+.43*directional);
                nocturnal+=tissue*(.16+.24*edge)*lerp(float3(.41,.34,.24),float3(.28,.49,.40),step(4.5,i.species)*(1-step(6.5,i.species)));
                // Sparse polyp tips stay legible after dusk across the middle reef.
                float polypBand=cos(i.body.x*38+sin(i.w.y*3));
                float pin=smoothstep(.63,.90,polypBand)/(1+1.8*fwidth(polypBand));
                float glint=tissue*pin*smoothstep(.80,.97,i.body.y);
                nocturnal+=glint*float3(.11,.25,.22);
                // Distinguish amber blades, cool eelgrass and living coral margins in moonlight.
                float lip=smoothstep(.63,.99,i.body.y);
                float3 leafSkin=col*(.12+.23*edge)*smoothstep(.06,.81,i.body.y);
                nocturnal=lerp(nocturnal,.65*nocturnal+leafSkin,leaf);
                nocturnal+=float3(.004,.029,.034)*leaf*(.25+.75*edge)*(.32+.68*lip);
                nocturnal+=float3(.074,.021,.048)*step(6.5,i.species)*(.3+.7*lip);
                col=lerp(col,nocturnal,_Night);
            }
            UNITY_BRANCH if(_CoastSun.w>.001) {
                float3 sun=UnderwaterSun();
                float2 drift=MarineDrift();
                float2 footprint=i.w.xz-i.w.y*sun.xz/sun.y;
                float2 uv=footprint*3.25;
                uv+=.88*float2(sin(uv.y*.53+drift.x),sin(uv.x*.63+drift.y));
                float lattice=cos(uv.x+drift.y)+cos(uv.y-drift.x)+.62*cos(uv.x+uv.y+drift.y);
                float caustic=1-smoothstep(.07,.25+min(.45,fwidth(lattice)),abs(lattice));
                float beam=ShaftField(footprint,drift);
                half3 light=half3(.77,.89,.55)*caustic*beam*saturate(i.n.y+.28);
                col+=_CoastSun.w*(light*lerp(.16,.072,_Seabed)+col*half3(.05,.075,.075)*beam)*lerp(1,.67,step(1.5,i.species));
                haze+=WaterColumnLight(i.eye,i.w);
            }
            float trans=ReefTransmission(length(i.w-i.eye));
            half3 path=0;
            UNITY_BRANCH if(_Night>.001){
                float3 moon=UnderwaterSun();
                float2 drift=MarineDrift();
                float2 plane=i.w.xz-i.w.y*moon.xz/moon.y;
                float pool=ShaftField(plane,drift);
                float clarity=1-.72*saturate(_ReefCurrent);
                float intensity=saturate(.25+.75*dot(i.n,moon));
                float dusk=clarity*(.35+.65*pool)*intensity;
                float lace=MoonLace(plane,drift);
                float3 wash=half3(.017,.063,.101)*(.06+1.013*lace);
                float sandBoost=lerp(.62,1,_Seabed);
                UNITY_BRANCH if(_Seabed>.5){
                    col+=_Night*SandLine(i.w,i.n,lace,ReefAngle(_CoastClockOffset))*(1-.29*_ReefCurrent);
                }
                // Teal transmitted light with pockets of reflected violet under ledges.
                float pigment=.5+.5*cos(.67*i.w.x+.72*i.w.z+drift.y);
                float3 fill=lerp(half3(.001,.005,.009),half3(.007,.002,.012),pigment);
                col+=_Night*(sandBoost*wash*dusk+col*half3(.28,.37,.49)*dusk+fill);
                // Fluorescent sun coral along the shelf catches both the moon and nearby plankton.
                if(i.species>6.5 && i.species<7.5){
                    float edge=1-saturate(abs(dot(i.n,normalize(i.eye-i.w))));
                    float ruffle=.5+.5*cos(i.body.x*56+i.body.y*1.17);
                    float lip=smoothstep(.44,.97,i.body.y);
                    col+=_Night*half3(.088,.047,.065)*(.24+.76*ruffle)*lip*(.37+.63*edge);
                }
                path=MoonPath(i.eye,i.w,clarity)*_Night;
            }
            return half4(lerp(haze,TideReefColor(col,_Night),trans)+path,1);}
        ENDCG}
    }
}
