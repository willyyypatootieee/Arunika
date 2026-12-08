#ifndef ARUNIKA_TRAIL_LIGHTING
#define ARUNIKA_TRAIL_LIGHTING
float _ArunikaNight;
// Analytic integration of an exponential height-density layer along the
// camera-to-surface segment. Surface depth bounds the fog; no fullscreen pass.
// This is participating haze, not shadow-map raymarched forest light shafts.
half3 TrailHeightHaze(half3 color, float3 world)
{
    float3 eye=GetCameraPositionWS();
    float distanceToEye=length(world-eye);
    float startDensity=exp(-clamp((eye.y-55)*.012,-2,12));
    float heightDelta=clamp((world.y-eye.y)*.012,-12,12);
    float integral=abs(heightDelta)<.01 ? 1-heightDelta*.5 : (1-exp(-heightDelta))/heightDelta;
    float opticalDepth=min(3,distanceToEye*.00065*startDensity*integral);
    half3 haze=lerp(half3(.30,.38,.43),half3(.009,.016,.027),_ArunikaNight);
    return lerp(color,haze,1-exp(-opticalDepth));
}
half3 TrailLampLight(float3 world, half3 normal)
{
    half3 result = 0;
    #if defined(_ADDITIONAL_LIGHTS)
    uint count = GetAdditionalLightsCount();
    // Forward renderer caps per-object lights; campsite lights are also distance culled.
    for (uint index = 0; index < count; index++)
    {
        Light lamp = GetAdditionalLight(index, world);
        result += lamp.color * lamp.distanceAttenuation * saturate(dot(normal, lamp.direction));
    }
    #endif
    return result;
}
#endif
