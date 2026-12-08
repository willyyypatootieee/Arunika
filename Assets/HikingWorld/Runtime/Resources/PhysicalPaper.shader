Shader "Arunika/PhysicalPaper"
{
    Properties { _BaseMap("Printed spread", 2D) = "white" {} _BackMap("Reverse print", 2D) = "white" {} _Turning("Separate reverse print", Float) = 0 _RightPage("Right page", Float) = 0 _BackRightPage("Reverse page", Float) = 0 }
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" "RenderType"="Opaque" }
        Pass
        {
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BaseMap); SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BackMap); SAMPLER(sampler_BackMap);
            CBUFFER_START(UnityPerMaterial)
            float _RightPage;
            float _Turning;
            float _BackRightPage;
            CBUFFER_END
            struct A { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
            struct V { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD1; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD2; };
            V vert(A i) { V o; o.positionWS=TransformObjectToWorld(i.positionOS.xyz); o.positionCS=TransformWorldToHClip(o.positionWS); o.normalWS=TransformObjectToWorldNormal(i.normalOS); o.uv=i.uv; return o; }
            half4 frag(V i, FRONT_FACE_TYPE face : FRONT_FACE_SEMANTIC) : SV_Target
            {
                float2 uv=float2(lerp((1-i.uv.x)*.5,.5+i.uv.x*.5,_RightPage),i.uv.y);
                // Imported leaves have mixed triangle winding. Face semantics
                // alone cannot identify the readable side during a turn.
                if(ddx(uv.x)<0) uv.x=(_RightPage>.5?1.5:.5)-uv.x;
                half3 ink=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,uv).rgb;
                if(_Turning>.5 && !IS_FRONT_VFACE(face,true,false))
                {
                    // The reverse face is viewed from the opposite side of the
                    // same UV sheet. Mirror within its half, not the whole spread.
                    float2 reverseUV=float2(lerp(i.uv.x*.5,1-i.uv.x*.5,_BackRightPage),i.uv.y);
                    if(ddx(reverseUV.x)<0) reverseUV.x=(_BackRightPage>.5?1.5:.5)-reverseUV.x;
                    ink=SAMPLE_TEXTURE2D(_BackMap,sampler_BackMap,reverseUV).rgb;
                }
                half3 normal=normalize(i.normalWS)*IS_FRONT_VFACE(face,1,-1);
                Light light=GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                half3 illumination=max(SampleSH(normal),half3(.20,.19,.17));
                illumination+=light.color*saturate(dot(normal,light.direction))*light.shadowAttenuation;
                #if defined(_ADDITIONAL_LIGHTS)
                uint count=GetAdditionalLightsCount();
                for(uint index=0;index<min(count,4u);index++)
                {
                    Light local=GetAdditionalLight(index,i.positionWS);
                    illumination+=local.color*saturate(dot(normal,local.direction))*local.distanceAttenuation;
                }
                #endif
                half spine=lerp(.88,1,smoothstep(0,.06,min(i.uv.x,1-i.uv.x)));
                return half4(ink*min(illumination,half3(1.5,1.5,1.5))*spine,1);
            }
            ENDHLSL
        }
    }
}
