Shader "MountainForest/Vegetation Wind"
{
    Properties
    {
        _BaseMap("Innerverse texture", 2D) = "white" {}
        _BaseColor("Tint", Color) = (1,1,1,1)
        _Cutoff("Alpha cutoff", Range(0,1)) = 0.3
        _Amplitude("Wind displacement (metres)", Float) = 0.25
        _BendHeight("Local bend height", Float) = 5
    }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest" "DisableBatching"="True" }
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST, _BaseColor;
            float _Cutoff, _Amplitude, _BendHeight;
        CBUFFER_END
        struct Attributes { float4 positionOS:POSITION; float3 normalOS:NORMAL; float2 uv:TEXCOORD0; UNITY_VERTEX_INPUT_INSTANCE_ID };
        struct Varyings { float4 positionCS:SV_POSITION; float2 uv:TEXCOORD0; float3 normalWS:TEXCOORD1; float3 positionWS:TEXCOORD2; float fog:TEXCOORD3; UNITY_VERTEX_OUTPUT_STEREO };
        float3 WindPosition(float3 p)
        {
            float3 world=TransformObjectToWorld(p);
            float3 pivot=TransformObjectToWorld(float3(0,0,0));
            float bend=saturate(max(0,p.y)/max(.01,_BendHeight));
            float phase=dot(pivot.xz,float2(.071,.053));
            float gust=.65+.35*sin(_Time.y*.37+phase*.2);
            float wave=sin(_Time.y*1.5+phase)+.23*sin(_Time.y*3.2+world.x*.7+world.z*.4);
            world.xz+=float2(.86,.5)*wave*gust*bend*bend*_Amplitude;
            return world;
        }
        Varyings Vert(Attributes input)
        {
            Varyings o=(Varyings)0; UNITY_SETUP_INSTANCE_ID(input); UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS=WindPosition(input.positionOS.xyz);o.positionCS=TransformWorldToHClip(o.positionWS);
            o.normalWS=TransformObjectToWorldNormal(input.normalOS);o.uv=TRANSFORM_TEX(input.uv,_BaseMap);
            o.fog=ComputeFogFactor(o.positionCS.z);return o;
        }
        half4 Surface(Varyings i)
        {
            half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;clip(c.a-_Cutoff);return c;
        }
        ENDHLSL
        Pass
        {
            Name "Forward" Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(Varyings i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half4 c=Surface(i);half3 normal=normalize(i.normalWS);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half diffuse=.25+.75*saturate(dot(normal,sun.direction));
                c.rgb*=SampleSH(normal)+sun.color*diffuse*lerp(.45,1,sun.shadowAttenuation);
                c.rgb=MixFog(c.rgb,i.fog);return half4(c.rgb,1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags {"LightMode"="ShadowCaster"}
            ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Shadow
            #pragma multi_compile_instancing
            half4 Shadow(Varyings i):SV_Target { Surface(i);return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags {"LightMode"="DepthOnly"}
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(Varyings i):SV_Target {Surface(i);return i.positionCS.z;}
            ENDHLSL
        }
    }
}
