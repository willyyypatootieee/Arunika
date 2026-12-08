Shader "MountainForest/Flowing Water"
{
    Properties
    {
        _BaseColor("Water colour", Color) = (.025,.32,.40,1)
        _Foam("Whitewater", Range(0,1)) = 0
        _FlowSpeed("Current speed", Float) = 1.5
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
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            CBUFFER_START(UnityPerMaterial)
                float4 _BaseColor; float _Foam, _FlowSpeed;
            CBUFFER_END
            struct A {float4 p:POSITION; float3 n:NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;float3 normal:TEXCOORD1;float fog:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
            V Vert(A i)
            {
                V o=(V)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);
                o.normal=TransformObjectToWorldNormal(i.n);o.fog=ComputeFogFactor(o.p.z);return o;
            }
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float t=_Time.y*_FlowSpeed;
                float ripple=sin(i.world.x*1.8+i.world.z*2.5+t*2.5+sin(i.world.x*.5+t))*sin(i.world.z*.65+t+i.world.x*.32);
                float streak=pow(saturate(sin(i.world.z*5+t*7+i.world.x*.6)),12);
                float3 n=normalize(i.normal+float3(ripple*.035,0,cos(i.world.x+i.world.z*2+t)*.025));
                Light sun=GetMainLight();float3 v=GetWorldSpaceNormalizeViewDir(i.world);
                float spec=pow(saturate(dot(n,normalize(sun.direction+v))),90);
                float fresnel=pow(1-saturate(dot(n,v)),4);
                float3 c=_BaseColor.rgb*(.94+ripple*.025)+float3(.10,.19,.19)*fresnel+sun.color*spec*.16;
                c=lerp(c,_BaseColor.rgb*(.7+.3*streak),_Foam);
                return half4(MixFog(c,i.fog),1);
            }
            ENDHLSL
        }
    }
}
