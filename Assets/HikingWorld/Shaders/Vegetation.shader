Shader "Arunika/Vegetation"
{
    Properties
    {
        _BaseMap("Albedo and alpha",2D)="white" {}
        _BaseColor("Tint",Color)=(1,1,1,1)
        _Cutoff("Alpha clip",Range(0,1))=.35
        _Amplitude("Wind metres",Float)=.17
        _BendHeight("Local canopy height",Float)=5
        _AlphaToMask("MSAA foliage coverage",Float)=0
        _BakedLighting("Baked distant canopy",Range(0,1))=0
    }
    SubShader
    {
        Tags {"RenderPipeline"="UniversalPipeline" "RenderType"="TransparentCutout" "Queue"="AlphaTest"}
        Cull Off
        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "TrailLighting.hlsl"
        TEXTURE2D(_BaseMap);SAMPLER(sampler_BaseMap);
        CBUFFER_START(UnityPerMaterial)
        float4 _BaseMap_ST;half4 _BaseColor;float _Cutoff,_Amplitude,_BendHeight,_BakedLighting,_AlphaToMask;
        CBUFFER_END
        float _MountainWind;
        float3 _LightDirection;
        struct A {float4 p:POSITION;float3 n:NORMAL;float2 uv:TEXCOORD0;UNITY_VERTEX_INPUT_INSTANCE_ID};
        struct V {float4 p:SV_POSITION;float3 world:TEXCOORD0;half3 normal:TEXCOORD1;float2 uv:TEXCOORD2;float fog:TEXCOORD3;half2 canopy:TEXCOORD4;UNITY_VERTEX_OUTPUT_STEREO};
        V Vert(A i)
        {
            V o=(V)0;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.world=TransformObjectToWorld(i.p.xyz);float3 pivot=TransformObjectToWorld(float3(0,0,0));
            float bend=saturate(i.p.y/max(.1,_BendHeight));float phase=dot(pivot.xz,float2(.071,.053));
            o.canopy=half2(bend,frac(sin(dot(pivot.xz,float2(12.9898,78.233)))*43758.5453));
            float altitude=lerp(.7,1.4,saturate(pivot.y/530));
            float gust=sin(_Time.y*.63+phase*.37)*.25;
            float sway=sin(_Time.y*1.35+phase)+sin(_Time.y*2.7+phase*1.9)*.16;
            o.world.xz+=float2(.86,.5)*(sway+gust)*bend*bend*_Amplitude*altitude*(.65+_MountainWind);
            o.normal=TransformObjectToWorldNormal(i.n);o.p=TransformWorldToHClip(o.world);
            o.uv=TRANSFORM_TEX(i.uv,_BaseMap);o.fog=ComputeFogFactor(o.p.z);return o;
        }
        half4 Surface(V i){half4 c=SAMPLE_TEXTURE2D(_BaseMap,sampler_BaseMap,i.uv)*_BaseColor;clip(c.a-_Cutoff);return c;}
        ENDHLSL
        Pass
        {
            Tags {"LightMode"="UniversalForward"}
            AlphaToMask [_AlphaToMask]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile_instancing
            #pragma multi_compile_fog
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            half4 Frag(V i,FRONT_FACE_TYPE face:FRONT_FACE_SEMANTIC):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                half3 n=normalize(lerp(normalize(i.normal)*IS_FRONT_VFACE(face,1,-1),half3(0,1,0),.18));half4 c=Surface(i);
                Light sun=GetMainLight(TransformWorldToShadowCoord(i.world));
                half wrapped=saturate((dot(n,sun.direction)+.25)/1.25);
                // Instanced vegetation has no light probes; provide a skylight floor rather than black SH.
                half3 ambient=clamp(SampleSH(n),lerp(half3(.18,.22,.19),half3(.018,.026,.043),_ArunikaNight),half3(.48,.52,.48));
                half3 light=ambient+sun.color*wrapped*.65*lerp(.4,1,sun.shadowAttenuation);
                light*=lerp(.8,1.02,i.canopy.x)*lerp(.92,1.05,i.canopy.y);
                light=lerp(light,lerp(half3(1,1,1),half3(.06,.085,.14),_ArunikaNight),_BakedLighting);
                light+=TrailLampLight(i.world,n);
                // Alpha was already clipped by Surface. Applying sample coverage
                // again to surviving pixels punches a moving stipple into fine
                // needles, especially with scaled rendering. Keep survivors opaque.
                return half4(MixFog(TrailHeightHaze(c.rgb*light,i.world),i.fog),1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="ShadowCaster"} ZWrite On ColorMask 0
            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            V ShadowVert(A i)
            {
                V o=Vert(i);o.p=TransformWorldToHClip(ApplyShadowBias(o.world,o.normal,_LightDirection));
                #if UNITY_REVERSED_Z
                o.p.z=min(o.p.z,UNITY_NEAR_CLIP_VALUE*o.p.w);
                #else
                o.p.z=max(o.p.z,UNITY_NEAR_CLIP_VALUE*o.p.w);
                #endif
                return o;
            }
            half4 Depth(V i):SV_Target{Surface(i);return 0;}
            ENDHLSL
        }
        Pass
        {
            Tags {"LightMode"="DepthOnly"} ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Depth
            #pragma multi_compile_instancing
            half4 Depth(V i):SV_Target{Surface(i);return i.p.z;}
            ENDHLSL
        }
    }
}
