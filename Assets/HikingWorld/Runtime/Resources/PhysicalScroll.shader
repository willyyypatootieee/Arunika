Shader "Arunika/PhysicalScroll"
{
    Properties { _BaseMap("Map", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            struct A { float4 p:POSITION; float3 n:NORMAL; float2 uv:TEXCOORD0; };
            struct V { float4 p:SV_POSITION; float3 n:TEXCOORD1; float2 uv:TEXCOORD0; };
            V vert(A i) { V o; o.p=TransformObjectToHClip(i.p.xyz); o.n=TransformObjectToWorldNormal(i.n); o.uv=i.uv; return o; }
            half4 frag(V i):SV_Target
            {
                Light l=GetMainLight();
                half3 lighting=max(SampleSH(normalize(i.n)),half3(.28,.26,.22))+l.color*abs(dot(normalize(i.n),l.direction))*.65;
                return half4(SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,1-i.uv).rgb*min(lighting,1.3),1);
            }
            ENDHLSL
        }
    }
}
