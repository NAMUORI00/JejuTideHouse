Shader "Tide House/Celadon"
{
    Properties {
        _TeaSeat ("Table origin",Vector)=(0,0,0,0)
        _Grain ("Glaze and rind",2D)="gray"{}
        [NoScaleOffset] _ContactField ("Cabin",3D)="black"{}
    }
    SubShader {
        Tags {"RenderType"="Opaque"}
        CGPROGRAM
        #pragma surface surf Standard fullforwardshadows
        #pragma target 3.0
        #include "UnityCG.cginc"
        sampler2D _Grain;
        float4 _TeaSeat;
        inline half contactSpot(float2 p,float2 c,float reach){
            float2 v=(p-c)/reach;
            return exp2(-1.65*dot(v,v));
        }
        sampler3D _ContactField;
        struct Input {float3 worldPos; float3 worldNormal; float4 color:COLOR; float2 uv_Grain; INTERNAL_DATA};
        void surf(Input i,inout SurfaceOutputStandard o){
            half key=floor(i.color.a*8+.5);
            float3 p=i.worldPos;
            float3 N=normalize(WorldNormalVector(i,half3(0,0,1)));
            float2 st=float2(p.x-.56*p.z,p.y+.86*p.z);
            float2 uv=i.uv_Grain;
            half closeUp=1-smoothstep(.56,2.93,distance(p,_WorldSpaceCameraPos));
            float4 micro=tex2D(_Grain,st*16.18);
            float4 grain=tex2D(_Grain,st*4.48);
            float3 coord=(p+float3(7,-.125,8.5)+N*.047)*float3(1.0/14,1.0/7,1.0/14);
            half density=tex3D(_ContactField,coord).r;
            half shade=smoothstep(.14,.71,density);
            half3 pigment=i.color.rgb;
            half3 emit=0;
            float3 localPos=p-_TeaSeat.xyz;
            half gloss=.25;
            half metal=0;
            half relief=.032;
            if(key==1){
                // Tinged celadon slip turns translucent at the lip.
                float lathe=.5+.5*sin(uv.y*51+grain.g*.54);
                float patina=smoothstep(.23,.79,grain.g*.71+micro.r*.29);
                pigment*=.83+.22*grain.r+.174*patina+.038*lathe;
                pigment=lerp(pigment,half3(.71,.705,.585),smoothstep(.966,.995,uv.y)*.22);
                pigment*=1-.22*smoothstep(.80,.946,micro.g)*closeUp;
                gloss=.57+.066*patina;
                float2 fruit=localPos.xz-float2(.19,-.034);
                half beds=contactSpot(fruit,float2(-.048,.009),.041)+contactSpot(fruit,float2(.046,.02),.038)+contactSpot(fruit,float2(.008,-.058),.031);
                half lipShade=contactSpot(localPos.xz,float2(-.202,.234),.039)+contactSpot(localPos.xz,float2(0,.234),.039)+contactSpot(localPos.xz,float2(.202,.234),.039);
                half low=1-smoothstep(.028,.042,localPos.y);
                pigment*=1-.54*saturate(.98*beds+.76*lipShade)*low;
                relief=.046;
            }else if(key==2){
                half fresnel=pow(1-saturate(dot(N,normalize(UnityWorldSpaceViewDir(p)))),3);
                pigment*=lerp(.50,1.1,uv.y);
                emit=half3(.053,.021,.008)*(.67+fresnel*.89);
                gloss=.83;
                relief=.008;
            }else if(key==3){
                // Orange rind. Pores are filtered out at arm's length.
                half pulp=smoothstep(.42,.79,micro.g);
                pigment*=.84+.27*micro.r+.14*grain.b;
                pigment.g*=.80+.28*grain.r+.14*pulp;
                relief=.197;
                gloss=.25+.086*pulp;
                half crescent=saturate(.34-.65*N.y);
                pigment*=1-.21*crescent;
                emit=pigment*.044;
            }else if(key==4){
                pigment*=.91+.19*grain.g;
                gloss=.419;metal=.53;
            }else if(key==5){
                pigment*=.76+.251*micro.g+.31*grain.r;
                half beds=contactSpot(localPos.xz,float2(-.202,.234),.083)+contactSpot(localPos.xz,float2(0,.234),.083)+contactSpot(localPos.xz,float2(.202,.234),.083);
                pigment*=1-.46*saturate(beds+contactSpot(localPos.xz,float2(-.16,-.08),.129));
                gloss=.214;relief=.045;
            }else if(key==6){
                float vein=1-smoothstep(.005,.067,abs(uv.x-.5));
                pigment*=.84+.17*micro.g+.28*vein;
                gloss=.32;
            }
            o.Albedo=pigment*(1-.29*shade);
            o.Metallic=metal;
            o.Occlusion=1-.47*shade;
            o.Smoothness=gloss;
            o.Normal=normalize(half3((micro.ba-.5)*closeUp*relief,1));
            o.Emission=emit;
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}

