Shader "Tide House/Marine fittings"
{
    Properties
    {
        _PortWork("Port lamp",Range(0,1))=1
        _StarWork("Starboard lamp",Range(0,1))=1
        _Wetness("Damp film", Range(0,1))=0
        _SnowAmount("Settling snow", Range(0,1))=0
        _RainIntensity("Rain", Range(0,1))=0
        _SkyTint("Sky light", Color)=(.12,.17,.29,1)
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        CGPROGRAM
        #pragma surface surf Standard noforwardadd addshadow
        #pragma target 3.0
        struct Input { float4 color : COLOR; float3 worldPos; float3 worldNormal; };
        half _PortWork,_StarWork;
        half _SnowAmount,_Wetness,_RainIntensity;
        half3 _SkyTint;
        void surf(Input IN,inout SurfaceOutputStandard o)
        {
            float3 p=IN.worldPos;
            half3 n=normalize(IN.worldNormal);
            half type=floor(IN.color.a*8+.5);
            half diode=step(6.5,type);
            half alloy=1-step(.4,abs(type-2.0));
            half rope=1-step(.4,abs(type-3.0));
            half rubber=1-step(.4,abs(type-4.0));
            half3 paint=IN.color.rgb;
            half shelter=smoothstep(3.58,4.02,abs(p.x));
            half wet=_Wetness*(.49+.51*shelter)*(1-diode);
            half snow=_SnowAmount*smoothstep(.48,.84,n.y)*shelter;
            float2 grain=(p.zy+float2(.9,-.35)*p.x)*1360;
            half2 resolve=1-smoothstep(1.1,3.0,fwidth(grain));
            half fibres=dot(resolve,sin(grain))*.058;
            paint*=1+fibres*(.18+.82*rope);
            // Diffuse reflected sky, then the small shielded task light below
            // the hood. Only the inset grille spins, behind the fixed guard.
            if(type==5)
            {
                float2 xy=p.zy-float2(2.370,1.191);
                float r=length(xy);
                float ph=5*atan2(xy.y,xy.x+.00001)+r*5.9+_Time.y*1.27;
                float band=smoothstep(-.36,.28,cos(ph));
                paint*=.68+.59*band*(1-smoothstep(.196,.256,r));
            }
            paint=lerp(paint*(1-wet*.09),half3(.61,.68,.78),snow*.91);
            float3 key=float3(abs(p.x)-3.56,p.y-2.402,p.z-lerp(3.63,3.904,step(0,p.x)));
            half falloff=1/(1+dot(key,key)*3.98);
            half lit=lerp(_PortWork,_StarWork,step(0,p.x));
            half lamp=step(1.94,p.y)*diode;
            diode*=lerp(1,lit,lamp);
            paint*=lerp(1,.24,lamp*(1-lit));
            half light=lit*falloff*smoothstep(-.08,.26,-key.y)*saturate(.55+.45*n.y+.3*abs(n.x));
            half footing=smoothstep(.64,.84,p.y);
            half occlude=.62+.38*smoothstep(3.36,3.58,abs(p.x));
            o.Albedo=paint*(.74+.26*footing)*occlude;
            o.Metallic=.36*alloy;
            o.Smoothness=saturate(.29+.19*alloy-.17*rope-.15*rubber+.2*wet-.17*snow);
            o.Emission=paint*((.068+.032*n.y+min(_SkyTint,.39)*.138)*occlude*(.73+.27*footing)
                +light*half3(.89,.56,.30)+diode*.84);
            o.Alpha=1;
        }
        ENDCG
    }
    Fallback "Diffuse"
}
