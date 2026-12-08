#ifndef Y2555_BARK_SURFACE_INCLUDED
#define Y2555_BARK_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"
#include "Lib/Y2555Triplanar.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_NormalTex);
TEXTURE2D(_MaskTex);
TEXTURE2D(_MossTex); SAMPLER(sampler_MossTex);
TEXTURE2D(_DetailTex); SAMPLER(sampler_DetailTex);
TEXTURE2D(_DetailNormal);

CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
float4 _Tint;
float4 _MossColor;
float _NormalStrength;
float _MossAmount;
float _WindAmount;
float _TreeSway;
float _Smoothness;
float _DetailAmount;
float _DetailTile;
CBUFFER_END

void Y2555_Vertex(inout Attributes v, inout float3 positionWS)
{
#if defined(Y2555_NO_VERTEX_COLOR)
    v.color = float4(0.0, 1.0, 0.0, 0.0);
#else
    if (_TreeSway > 0.001) positionWS = ApplyTreeSway(positionWS, _TreeSway);
    positionWS = ApplyWind(positionWS, v.color.r * _WindAmount, v.color.b);
#endif
}

// Vertexfarben: R Biegsamkeit, G Verdeckung, B Phase, A Moosneigung
void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float2 uv = i.uv.xy * _MainTex_ST.xy;
    float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);
    float4 mask = SAMPLE_TEXTURE2D(_MaskTex, sampler_MainTex, uv);
    float3 n = normalize(i.normalWS);
    float3 T = i.tangentWS.xyz - n * dot(i.tangentWS.xyz, n);
    T = T * rsqrt(max(dot(T, T), 1e-6));
    float3 B = cross(n, T) * (i.tangentWS.w < 0.0 ? -1.0 : 1.0);
    float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalTex, sampler_MainTex, uv), _NormalStrength);
    float3 nWS = normalize(T * tn.x + B * tn.y + n * tn.z);

    float3 albedo = tex.rgb * _Tint.rgb;
    // feine, im Weltraum gekachelte Gesteinsschicht (nur wo gesetzt): hält vergrößerte Scans aus der Nähe scharf
    UNITY_BRANCH if (_DetailAmount > 0.001)
    {
        TriUV dt = TriSetup(i.positionWS, n, _DetailTile);
        float3 d = TriSample(TEXTURE2D_ARGS(_DetailTex, sampler_DetailTex), dt).rgb;
        float lum = dot(d, float3(0.3, 0.6, 0.1));
        albedo *= lerp(1.0, saturate(lum * 2.4 + 0.1), _DetailAmount);
        float3 dn = TriNormal(TEXTURE2D_ARGS(_DetailNormal, sampler_DetailTex), dt, nWS, _DetailAmount * 1.2);
        nWS = dn;
    }
    float ao = i.color.g * lerp(1.0, mask.g, 0.8);
    float metallic = mask.r;

    // Moos: Wetterseite und Oberseiten, zuerst in den Furchen der Rinde
    float4 noise = SampleNoise(i.positionWS.xz * 0.09 + i.positionWS.y * 0.05);
    float side = saturate(dot(n.xz, float2(-0.6, 0.8)) * 0.5 + 0.5);
    float up = saturate(n.y);
    float field = i.color.a * 0.9 + side * 0.35 + up * 0.7 + noise.r * 0.45 + (0.5 - mask.b) * 0.7;
    float edge = field - (1.25 - _MossAmount);
    float moss = 0.0;
    UNITY_BRANCH if (edge > -0.15)
    {
        float2 muv = float2(uv.x * 0.7, uv.y * 0.7);
        float3 mt = SAMPLE_TEXTURE2D(_MossTex, sampler_MossTex, muv).rgb;
        float lum = saturate(dot(mt, float3(0.3, 0.6, 0.1)) * 3.0);
        moss = smoothstep(0.0, 0.22, edge + (lum - 0.5) * 0.25);
        albedo = lerp(albedo, mt * _MossColor.rgb, moss);
    }

    float wet = _Y2555_Weather.w;
    albedo *= 1.0 - wet * 0.3;
    s.albedo = albedo;
    s.normalWS = normalize(lerp(nWS, n, moss * 0.5));
    s.metallic = metallic * (1.0 - moss);
    s.smoothness = saturate(lerp(mask.a * _Smoothness, 0.08, moss) + wet * 0.4);
    s.occlusion = saturate(ao);
}

#endif
