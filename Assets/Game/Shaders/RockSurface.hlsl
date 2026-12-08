#ifndef Y2555_ROCK_SURFACE_INCLUDED
#define Y2555_ROCK_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
float4 _Tint;
float4 _TopColor;
float _TopAmount;
float _Scale;
float _Smoothness;
float _Bump;
CBUFFER_END

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float3 p = i.positionWS;
    float3 n = s.normalWS;
    float4 tex;
    Y2555_TRIPLANAR(_MainTex, sampler_MainTex, p, n, _Scale, tex);
    float4 macro = TriplanarNoise(p, n, _Scale * 0.11);
    float3 albedo = tex.rgb * _Tint.rgb * (0.75 + 0.5 * macro.r);
    float lum = dot(tex.rgb, float3(0.3, 0.5, 0.2));

    float ao = i.color.g;
    // Auflage auf den Oberseiten und in Spalten
    float top = smoothstep(0.35, 0.8, n.y + (macro.a - 0.5) * 0.5 + i.color.a * 0.6);
    float cover = top * smoothstep(1.0 - _TopAmount, 1.12 - _TopAmount * 0.8, macro.r * 0.7 + lum * 0.5 + (1.0 - ao) * 0.4 + i.color.a * 0.5);
    float3 topCol = _TopColor.rgb * (0.6 + 0.8 * SampleNoise(p.xz * 0.9).g);
    albedo = lerp(albedo, topCol, cover);

    float wet = _Y2555_Weather.w * saturate(n.y * 0.6 + 0.5);
    albedo *= 1.0 - wet * 0.3;

    s.albedo = albedo;
    s.metallic = 0.0;
    s.smoothness = lerp(_Smoothness * (0.6 + lum), 0.75, wet * 0.7) * (1.0 - cover * 0.6);
    s.occlusion = ao * (0.75 + 0.25 * lum);
    s.normalWS = PerturbNormal(n, p, lum * (1.0 - cover * 0.6) + cover * 0.3, _Bump * 0.06);
}

#endif
