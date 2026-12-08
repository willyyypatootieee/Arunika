Shader "Arunika/Alpine Water"
{
    Properties
    {
        _BaseColor("Deep water",Color)=(.035,.20,.23,1)
        _ShallowColor("Shallows",Color)=(.16,.40,.36,1)
        _FlowSpeed("Flow",Float)=.45
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" "Queue"="Geometry+10"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TrailLighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor,_ShallowColor;float _FlowSpeed;
            CBUFFER_END
            struct A {float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float fog:TEXCOORD2;half depth:TEXCOORD3;UNITY_VERTEX_OUTPUT_STEREO};
            float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p){float2 i=floor(p),f=frac(p);f=f*f*(3-2*f);return lerp(lerp(Hash(i),Hash(i+float2(1,0)),f.x),lerp(Hash(i+float2(0,1)),Hash(i+1),f.x),f.y);}
            V Vert(A i){V o=(V)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(i.p.xyz);o.normal=TransformObjectToWorldNormal(i.n);o.p=TransformWorldToHClip(o.world);o.fog=ComputeFogFactor(o.p.z);o.depth=i.c.a;return o;}
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=_Time.y*_FlowSpeed;float falling=1-smoothstep(.5,.94,abs(normalize(i.normal).y));
                float2 uv=lerp(i.world.xz*.32,float2(i.world.x*2.7,i.world.y*.16+t*1.8),falling);
                float noise=Noise(uv+float2(t*.12,-t*.13));
                float rippleX=(Noise(i.world.xz*1.8+float2(t*.2,0))-.5)*.12;
                float rippleZ=(Noise(i.world.zx*2.3-float2(0,t*.17))-.5)*.12;
                float3 n=normalize(i.normal+float3(rippleX*.18,0,rippleZ*.18));
                float3 view=GetWorldSpaceNormalizeViewDir(i.world);Light sun=GetMainLight();
                float fresnel=pow(1-saturate(abs(dot(n,view))),4);
                float spec=pow(saturate(dot(n,normalize(view+sun.direction))),180)*.36;
                float3 color=lerp(_ShallowColor.rgb,_BaseColor.rgb,saturate(i.depth));
                color*=.95+noise*.1;
                color=lerp(color,float3(.48,.66,.75),fresnel*.72)+sun.color*spec;
                float filaments=smoothstep(.35,.85,Noise(float2(i.world.x*.8,i.world.y*.075+t*.35)));
                color=lerp(color,lerp(float3(.22,.40,.38),float3(.58,.73,.70),filaments),falling*.8);
                float shore=(1-smoothstep(.02,.13,i.depth))*smoothstep(.53,.72,noise)*.28;
                color=lerp(color,float3(.67,.77,.68),shore);
                color*=lerp(float3(1,1,1),float3(.075,.12,.23),_ArunikaNight);
                color+=sun.color*spec*_ArunikaNight+TrailLampLight(i.world,n)*color;
                return half4(MixFog(TrailHeightHaze(color,i.world),i.fog),1);
            }
            ENDHLSL
        }
    }
}
