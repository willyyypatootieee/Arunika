Shader "Arunika/Alpine Ground"
{
    Properties
    {
        _BaseColor("Tint",Color)=(1,1,1,1)
        _GrassMap("Grass and moss detail",2D)="white"{}
        _RockMap("Rock detail",2D)="white"{}
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="Opaque"}
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "TrailLighting.hlsl"
            TEXTURE2D(_GrassMap);SAMPLER(sampler_GrassMap);
            TEXTURE2D(_RockMap);SAMPLER(sampler_RockMap);
            CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            CBUFFER_END
            struct A {float4 p:POSITION;float3 n:NORMAL;half4 c:COLOR;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;half4 color:COLOR;float fog:TEXCOORD2;UNITY_VERTEX_OUTPUT_STEREO};
            V Vert(A i){V o=(V)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.world=TransformObjectToWorld(i.p.xyz);o.p=TransformWorldToHClip(o.world);o.normal=TransformObjectToWorldNormal(i.n);o.color=i.c*_BaseColor;o.fog=ComputeFogFactor(o.p.z);return o;}
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(i.normal);half3 weights=pow(abs(n),4);weights/=max(dot(weights,1),.001);
                half3 grass=SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,i.world.xz*.22).rgb;
                half3 broad=SAMPLE_TEXTURE2D(_GrassMap,sampler_GrassMap,i.world.xz*.018).rgb;
                half3 rock=SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,i.world.zy*.16).rgb*weights.x+SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,i.world.xz*.16).rgb*weights.y+SAMPLE_TEXTURE2D(_RockMap,sampler_RockMap,i.world.xy*.16).rgb*weights.z;
                half slope=1-smoothstep(.48,.8,n.y);
                half3 albedo=lerp(i.color.rgb*grass*lerp(.85,1.2,broad.g),rock*half3(.40,.43,.37),slope);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half3 light=max(SampleSH(n),lerp(half3(.17,.21,.15),half3(.018,.026,.043),_ArunikaNight))+sun.color*saturate(dot(n,sun.direction))*lerp(.35,1,sun.shadowAttenuation);
                light+=TrailLampLight(i.world,n);
                return half4(MixFog(TrailHeightHaze(albedo*light,i.world),i.fog),1);
            }
            ENDHLSL
        }
        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
