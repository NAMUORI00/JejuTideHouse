Shader "Tide House/Interior finish"
{
    Properties
    {
        _Color ("World palette", Color) = (1,1,1,1)
        _MainTex ("Base texture", 2D) = "white" {}
        [Normal] _BumpMap ("Surface normal", 2D) = "bump" {}
        _BumpScale ("Normal strength", Range(0,1)) = .35
        _MetallicGlossMap ("Metallic R, smoothness A", 2D) = "white" {}
        _GlossMapScale ("Mapped smoothness", Range(0,1)) = 1
        _Glossiness ("Smoothness", Range(0,1)) = .35
        _Metallic ("Metalness", Range(0,1)) = 0
        _OcclusionMap ("Ambient occlusion", 2D) = "white" {}
        _OcclusionStrength ("Occlusion strength", Range(0,1)) = 1
        [NoScaleOffset] _TouchMap ("Grain, folds, fold slope XY", 2D) = "gray" {}
        [NoScaleOffset] _ContactField ("Room contact field", 3D) = "black" {}
        _Finish ("Grain, folds, fine variation XY", Vector) = (0,0,0,0)
        _Balance ("RGB balance and roughness variation", Vector) = (1,1,1,.03)
        _Woven ("Textile finish",Range(0,1)) = 0
        _Settings ("Contact, texture scale, sheen ceiling, relief", Vector) = (.5,1,.48,.06)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 300
        CGPROGRAM
        #pragma target 3.0
        #pragma surface surf Standard fullforwardshadows
        #pragma shader_feature_local _NORMALMAP
        #pragma shader_feature_local _METALLICGLOSSMAP
        #pragma shader_feature_local _OCCLUSIONMAP
        #include "UnityStandardUtils.cginc"

        sampler2D _MainTex, _BumpMap, _MetallicGlossMap, _OcclusionMap, _TouchMap;
        sampler3D _ContactField;
        half4 _Color, _Finish, _Balance, _Settings;
        half _BumpScale, _Glossiness, _Metallic, _GlossMapScale, _OcclusionStrength;

        half _Woven;

        struct Input
        {
            float2 uv_MainTex;
            float3 worldPos;
            float3 worldNormal;
            INTERNAL_DATA
        };

        void surf(Input IN, inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            float3 n=normalize(WorldNormalVector(IN,half3(0,0,1)));
            float2 uv=IN.uv_MainTex;
            half4 albedo=tex2D(_MainTex,uv);
            half3 tint=_Color.rgb*_Balance.rgb;
            half falloff=1-smoothstep(1.0,4.5,length(UnityWorldSpaceViewDir(p)));

            // A single continuous world projection avoids changing the size of
            // the grain between two boards. Never quantize or swap axes in VR.
            float2 st=float2(p.x+.61*p.z,p.y+.89*p.z)*_Settings.y;
            half4 detail=tex2D(_TouchMap,st)-.5h;
            half textureTone=dot(_Finish,detail);
            half depth=textureTone*falloff;
            half shadow=1;
            #if defined(_OCCLUSIONMAP)
                shadow=lerp(1,tex2D(_OcclusionMap,uv).g,_OcclusionStrength);
            #endif

            // Probe the free space just above the surface. The cached field is
            // shared across the rooms, with no camera texture or screen effect.
            float3 coord=(p+float3(7,-.125,8.5)+n*.081)*float3(1.0/14,1.0/7,1.0/14);
            float3 edge=min(coord,1-coord)*float3(14,7,14);
            float inside=smoothstep(.02,.22,min(edge.x,min(edge.y,edge.z)));
            half density=tex3D(_ContactField,coord).r;
            half contact=inside*smoothstep(.047h,.69h,density)*_Settings.x;
            o.Albedo=albedo.rgb*tint*max(.65h,1+depth)*(1-.48h*contact);
            if(_Woven>.5h){
                half facing=abs(dot(normalize(UnityWorldSpaceViewDir(p)),n));
                half fuzz=.055h*(1-facing)*(1-facing);
                o.Albedo*=1+fuzz;
                // A dim, cool return from open water keeps navy fabric legible at night.
                o.Emission=min(o.Albedo,half3(.63,.7,.79))*half3(.011,.015,.021)*(1-.72*contact);
            }
            o.Occlusion=shadow*(1-.62h*contact);
            #if defined(_METALLICGLOSSMAP)
                half4 mg=tex2D(_MetallicGlossMap,uv);
                o.Metallic=mg.r;
                half gloss=mg.a*_GlossMapScale;
            #else
                o.Metallic=_Metallic;
                half gloss=_Glossiness;
            #endif
            o.Smoothness=clamp(gloss+depth*_Balance.w,0,_Settings.z);
            half3 b=half3(0,0,1);
            #if defined(_NORMALMAP)
                b=UnpackScaleNormal(tex2D(_BumpMap,uv),_BumpScale*lerp(.24h,.64h,falloff));
            #endif
            // The last two channels carry a low-amplitude wrinkle gradient.
            // The weave fades out at seating distance and cannot glint.
            b.xy+=detail.ba*_Settings.w*falloff;
            o.Normal=normalize(b);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
