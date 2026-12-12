Shader "Tide House/Woven cloth"
{
    Properties {
        [NoScaleOffset] _MainTex ("Weft", 2D)="white" {}
        [NoScaleOffset] _TouchMap ("Fold slope", 2D)="gray" {}
        [NoScaleOffset] _ThreadNormal ("Warp relief", 2D)="bump" {}
        [NoScaleOffset] _ContactField ("Shelter", 3D)="black" {}
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        LOD 240
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityStandardUtils.cginc"
        sampler2D _MainTex,_TouchMap,_ThreadNormal;
        sampler3D _ContactField;
        struct Input { float3 worldPos;float3 worldNormal;float2 uv_MainTex;float4 color:COLOR;INTERNAL_DATA };
        half band(float x,float r,float blur){return 1-smoothstep(max(0,r-blur),r+blur,abs(x));}
        half stroke(float x,float r,float aa){return 1-smoothstep(0,r+aa,abs(x));}
        void surf(Input i,inout SurfaceOutputStandard o){
            float2 uv=i.uv_MainTex;
            float3 p=i.worldPos;
            float3 n=normalize(WorldNormalVector(i,half3(0,0,1)));
            float3 v=normalize(UnityWorldSpaceViewDir(p));
            float3 coord=(p+float3(7,-.125,8.5)+n*.072)*float3(1.0/14,1.0/7,1.0/14);
            half density=tex3D(_ContactField,coord).r;
            half contact=smoothstep(.085,.72,density);
            half3 thread=i.color.rgb;
            float2 edge=min(uv,1-uv);
            float hem=min(edge.x,edge.y);
            float aa=clamp(length(fwidth(uv)),.00045,.034);
            float2 weave=float2(p.x+.85*p.z,p.y-.68*p.z);
            half4 relief=tex2D(_TouchMap,weave*1.42)-.5;
            half3 scan=tex2D(_MainTex,weave*.87).rgb;
            float nearFade=1-smoothstep(1.08,5.36,distance(_WorldSpaceCameraPos,p));
            half nap=.92+.20*scan.g+.20*relief.g+.068*relief.r;
            half kind=floor(i.color.a*8+.5);
            half yarn=0;
            half3 flax=half3(.716,.625,.441);
            if(kind==1){
                // Hand-tacked navy. Fine stitches blend away at distance.
                float2 cell=frac(uv*float2(9,7));
                float quilt=min(abs(cell.x-.5),abs(cell.y-.5));
                half seam=band(quilt,.017,aa*8);
                half box=band(hem-.023,.003,aa);
                yarn=box*.54+seam*nearFade*.26;
                thread*=1-.118*seam;
                thread=lerp(thread,flax,.27*yarn);
            }else if(kind==2){
                // An indigo and ochre runner across the foot of the bed.
                float stripe=edge.y;
                half bandA=band(stripe-.144,.039,aa);
                half bandB=band(stripe-.222,.009,aa);
                half fine=band(stripe-.071,.005,aa);
                float zig=abs(frac(uv.x*32)-.5);
                half twill=stroke(stripe-.315-.082*zig,.019,aa);
                thread=lerp(thread,flax,.76*bandA+.68*bandB+.54*fine+.23*twill*nearFade);
                yarn=bandA+.5*bandB;
            }else if(kind==3||kind==4){
                half welt=band(hem-.033,.005,aa);
                half border=band(hem-.054,.003,aa);
                thread=lerp(thread,flax,(.42*welt+.18*border)*nearFade);
                if(kind==3){
                    float u=abs(uv.x-.51);
                    half ribbon=band(u-.31,.024,aa)+band(u-.244,.008,aa);
                    thread=lerp(thread,flax,.371*ribbon);
                }
                yarn=welt;
            }else if(kind==5){
                float2 off=edge*float2(3.55,1.8);
                float w=min(off.x,off.y);
                half binding=band(w-.096,.034,aa*2)+band(w-.176,.012,aa*2);
                float chevron=abs(frac(uv.x*57)-.5);
                half sprig=stroke(off.y-.255-.113*chevron,.044,aa*1.95);
                thread*=.91+.19*relief.r;
                thread=lerp(thread,half3(.068,.128,.157),.84*binding+.39*sprig);
                yarn=binding;
            }else if(kind==6){
                // Original woven panel. The horizon, island and beacon match the view from the deck.
                float u=uv.x,y=uv.y;
                float island=.406+.201*exp(-45*(u-.627)*(u-.627))+.046*exp(-400*(u-.745)*(u-.745));
                island+=.007*sin(94*u)+.003*sin(161*u+.4);
                half head=1-smoothstep(island-aa,island+aa,y);
                float moon=length((uv-float2(.255,.68))*float2(2.42,1));
                half disc=1-smoothstep(.094-aa,.094+aa,moon);
                half water=1-smoothstep(.398-aa,.4+aa,y);
                half shine=exp(-43*(u-.243)*(u-.243));
                float ripples=sin(y*124+sin(47*u+y*12)*1.9);
                half ripple=smoothstep(.59,.96,ripples);
                half3 art=lerp(half3(.49,.365,.246),half3(.068,.163,.215),smoothstep(.23,.99,y));
                art=lerp(art,half3(.872,.633,.29),disc);
                art=lerp(art,half3(.028,.069,.081),head);
                half3 bay=lerp(half3(.034,.087,.147),half3(.090,.236,.279),y*2);
                bay+=ripple*(.051+.367*shine)*half3(.98,.82,.56);
                art=lerp(art,bay,water);
                half tower=band(u-.78,.008,aa)*band(y-.532,.087,aa);
                half beacon=band(u-.78,.017,aa)*band(y-.612,.016,aa);
                art=lerp(art,half3(.69,.63,.45),tower);
                art=lerp(art,half3(.892,.354,.094),beacon);
                float mat=min(edge.x*2.42,edge.y);
                thread=lerp(flax,art,smoothstep(.075,.078,mat));
                yarn=.12;
            }
            half rim=pow(1-abs(dot(n,v)),3);
            float warp=tex2D(_MainTex,weave*3.54).g;
            half3 cloth=thread*(.16+.84*nap)*(1-.23*nearFade+.41*warp*nearFade)*(1-.48*contact);
            o.Albedo=cloth*(.98+.065*rim);
            half3 napN=UnpackScaleNormal(tex2D(_ThreadNormal,weave*1.65),.19*nearFade);
            napN.xy+=relief.ba*(.14+.035*yarn)*nearFade;
            o.Normal=normalize(napN);
            o.Metallic=0;
            o.Smoothness=.097+.04*yarn;
            o.Occlusion=1-.53*contact;
            o.Emission=cloth*half3(.018,.023,.029)*(kind==6?1.91:.81);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}

