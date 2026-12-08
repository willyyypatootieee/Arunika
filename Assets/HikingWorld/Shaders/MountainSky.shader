Shader "Arunika/Mountain Cloud Sky"
{
    Properties { _SkyTop("Zenith",Color)=(.25,.48,.67,1) _SkyHorizon("Horizon",Color)=(.7,.79,.79,1) _CloudColor("Cloud light",Color)=(.96,.94,.85,1) }
    SubShader
    {
        Tags {"Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox"}
        Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            half4 _SkyTop,_SkyHorizon,_CloudColor;
            float _ArunikaNight;
            float3 _ArunikaMoonDirection, _ArunikaSunDirection;
            struct A {float4 vertex:POSITION;UNITY_VERTEX_INPUT_INSTANCE_ID};
            struct V {float4 position:SV_POSITION;float3 ray:TEXCOORD0;UNITY_VERTEX_OUTPUT_STEREO};
            V Vert(A i){V o;UNITY_SETUP_INSTANCE_ID(i);UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);o.position=TransformObjectToHClip(i.vertex.xyz);o.ray=i.vertex.xyz;return o;}
            float Hash(float2 p){return frac(sin(dot(p,float2(127.1,311.7)))*43758.5453);}
            float Noise(float2 p){float2 a=floor(p),b=frac(p);b=b*b*(3-2*b);return lerp(lerp(Hash(a),Hash(a+float2(1,0)),b.x),lerp(Hash(a+float2(0,1)),Hash(a+1),b.x),b.y);}
            float Cloud(float2 p){return Noise(p)*.57+Noise(p*2.03)*.28+Noise(p*4.1)*.15;}
            half4 Frag(V i):SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float3 ray=normalize(i.ray);float up=saturate(ray.y);
                float3 sky=lerp(_SkyHorizon.rgb,_SkyTop.rgb,pow(up,.45));
                float2 uv=ray.xz/max(.12,ray.y)*1.7+float2(_Time.y*.003,3.4);
                float density=Cloud(uv),edge=smoothstep(.48,.69,density)*smoothstep(.10,.32,ray.y);
                float shade=saturate((Cloud(uv+float2(.09,.06))-density)*6+.64);
                float3 cloud=lerp(float3(.29,.36,.42),_CloudColor.rgb*.88,shade);
                float wisps=smoothstep(.63,.78,Cloud(uv*.42+8))*smoothstep(.12,.5,ray.y)*.4;
                sky=lerp(sky,_CloudColor.rgb,wisps);sky=lerp(sky,cloud,edge);
                float3 night=lerp(float3(.009,.017,.033),float3(.0015,.003,.010),pow(up,.4));
                // Analytic moon disc and halo: no mesh, transparent layers, or extra camera.
                float moonDot=dot(ray,normalize(_ArunikaMoonDirection+float3(0,.0001,0)));
                float disc=smoothstep(.99962,.99972,moonDot);
                float halo=pow(saturate(moonDot),180)*.18+pow(saturate(moonDot),28)*.022;
                float3 moonDir=normalize(_ArunikaMoonDirection+float3(0,.0001,0));
                float3 tangent=normalize(cross(moonDir,float3(0,1,.001)));
                float3 bitangent=cross(moonDir,tangent);
                float2 moonUV=float2(dot(ray,tangent),dot(ray,bitangent))*42;
                float crater=Noise(moonUV*18)*.22+Noise(moonUV*37)*.12;
                float limb=sqrt(saturate(1-dot(moonUV,moonUV)));
                float2 starUV=float2(atan2(ray.z,ray.x),asin(clamp(ray.y,-1,1)))*180;
                float2 starCell=floor(starUV),starPoint=frac(starUV)-.5;
                float stars=step(.991,Hash(starCell))*exp(-dot(starPoint,starPoint)*100)*smoothstep(.03,.25,ray.y);
                night+=stars*.42*(1-edge)+float3(.58,.70,1)*halo;
                night=lerp(night,float3(.83,.88,.98)*(1-crater)*lerp(.55,1,limb),disc);
                // Optically thick cloud hides moon/stars rather than painting
                // bright blue clouds across a dark mountain night.
                night=lerp(night,float3(.008,.012,.021)*lerp(.6,1.1,shade),saturate(edge*1.35+wisps));
                sky=lerp(sky,night,_ArunikaNight);
                float sunDot=dot(ray,normalize(_ArunikaSunDirection+float3(0,.0001,0)));
                // Single-scattering approximation in the sky pass, not a costly
                // fullscreen raymarch. Clouds modulate the forward-scattering halo.
                float haze=exp(-up*7)*smoothstep(-.08,.15,ray.y);
                float forwardScatter=pow(saturate(sunDot),24)*(1-edge*.8);
                sky+=float3(.72,.54,.33)*haze*forwardScatter*(1-_ArunikaNight)*.16;
                night=float3(.16,.23,.38)*pow(saturate(moonDot),48)*haze*(1-edge)*.08;
                sky+=night*_ArunikaNight;
                float dawn=(1-smoothstep(.02,.40,abs(_ArunikaSunDirection.y)))*(1-_ArunikaNight);
                sky+=float3(1,.28,.08)*pow(saturate(sunDot),10)*dawn*.5;
                sky+=float3(1,.76,.43)*smoothstep(.99955,.99975,sunDot)*(1-_ArunikaNight);
                return half4(sky,1);
            }
            ENDHLSL
        }
    }
}
