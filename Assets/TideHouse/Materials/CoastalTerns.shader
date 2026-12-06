Shader "Tide House/Coastal terns"
{
    Properties
    {
        [HideInInspector] _CoastSun ("Sun direction and daylight",Vector) = (0,1,0,0)
        [HideInInspector] _CoastClockOffset ("Instance clock",Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Transparent-40" "RenderType"="Transparent" }
        Pass
        {
            Cull Off ZWrite Off Blend SrcAlpha OneMinusSrcAlpha
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"
            #include "MarineDaylight.cginc"
            struct Input {float4 vertex:POSITION;float4 colour:COLOR;float2 motion:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct Output {float4 pos:SV_POSITION;float4 shade:COLOR;UNITY_VERTEX_OUTPUT_STEREO};
            Output vert(Input v)
            {
                UNITY_SETUP_INSTANCE_ID(v); Output o;UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float bird=v.motion.x;
                float phase=frac((_Time.y+_CoastClockOffset)/64.0)*6.2831853;
                float arc=phase+bird*.078;
                float3 origin=float3(-8+54*sin(arc)-bird*1.3,7.1+1.25*sin(2*arc+bird*.77)+bird*.24,-46+20*cos(arc)+bird*1.48);
                float3 forward=normalize(float3(54*cos(arc),2.5*cos(2*arc+bird*.77),-20*sin(arc)));
                float3 side=normalize(cross(float3(0,1,0),forward));
                float3 up=cross(forward,side);
                float3 p=v.vertex.xyz;
                float flapping=smoothstep(-.1,.67,sin(phase*5+bird*2.3));
                p.y+=.28*sin(phase*118+bird*3.4)*flapping*v.motion.y;
                p.y+=p.x*(.24*sin(arc+bird*.35));
                float3 birdPosition=origin+(side*p.x+up*p.y+forward*p.z)*(1+.08*bird);
                o.pos=UnityObjectToClipPos(float4(birdPosition,1));
                float diffuse=.39+.27*saturate(dot(side,_CoastSun.xyz))+.19*v.motion.y;
                o.shade=float4(v.colour.rgb*diffuse+float3(.07,.092,.117),.91*smoothstep(.27,.69,_CoastSun.w));
                return o;
            }
            half4 frag(Output i):SV_Target{return i.shade;}
            ENDCG
        }
    }
}
