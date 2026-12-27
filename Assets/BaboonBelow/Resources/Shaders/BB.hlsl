#ifndef BB_INCLUDED
#define BB_INCLUDED
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
// values shared by every material, set once per frame from Look.cs
float4 _BBFog;      // rgb colour, a density
float4 _BBFog2;     // x start, y ground height, z ground thickness, w brightness
float4 _BBDynP[6];  // xyz position, w 1/range
float4 _BBDynC[6];  // rgb colour
half3 DynLight(float3 wp, half3 n, half wrap)
{
    half3 r = 0;
    for (int i = 0; i < 6; i++)
    {
        float3 d = _BBDynP[i].xyz - wp; float l = length(d); half a = saturate(1 - l * _BBDynP[i].w);
        r += _BBDynC[i].rgb * (a * a * saturate(dot(n, d / max(l, .001)) * (1 - wrap) + wrap));
    }
    return r;
}
half FogAmt(float3 wp)
{
    float d = max(0, distance(wp, _WorldSpaceCameraPos) - _BBFog2.x);
    half f = 1 - exp2(-d * _BBFog.a); half g = saturate((_BBFog2.y - wp.y) * _BBFog2.z); return saturate(f + g * saturate(d * .12));
}
half3 Dec(half3 c) { return c * c * 4; } // vertex light is stored as sqrt(light / 4)
half Hash(float2 p) { return frac(sin(dot(p, float2(12.9898, 78.233))) * 43758.5453); }
#endif
