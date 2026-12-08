#ifndef Y2555_DECAL_SURFACE_INCLUDED
#define Y2555_DECAL_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
float _Wear;
float _Smoothness;
CBUFFER_END

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

// Schablonenschrift: Deckkraft aus dem Atlas, Farbe aus der Eckenfarbe; Körnung frisst die Farbe an
void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float a = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy).a;
    float3 p = i.positionOS;
    float4 fine = SampleNoise(p.xy * 9.0 + p.z * 7.3);
    float4 coarse = SampleNoise(p.zy * 2.3 + p.x * 1.7 + 0.37);
    float worn = smoothstep(0.3, 0.8, fine.r * 0.55 + coarse.g * 0.75 - (1.0 - _Wear) * 0.7);
    s.alpha = saturate(a * 1.25) * (1.0 - worn * 0.9);
    s.albedo = i.color.rgb * (0.82 + 0.3 * fine.b);
    s.metallic = 0.0;
    s.smoothness = _Smoothness;
    s.occlusion = 1.0;
}

#endif
