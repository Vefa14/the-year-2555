#ifndef Y2555_LIT_CORE_INCLUDED
#define Y2555_LIT_CORE_INCLUDED

// ---------------------------------------------------------------------------
// Gemeinsamer Unterbau für alle beleuchteten Shader des Spiels.
// Ein Shader bindet diese Datei ein, deklariert sein UnityPerMaterial,
// definiert Y2555_Vertex() und Y2555_Surface() und bindet danach
// Y2555LitPasses.hlsl ein.
// ---------------------------------------------------------------------------

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
#include "Y2555Common.hlsl"
#include "Y2555Atmosphere.hlsl"

struct Attributes
{
    float4 positionOS : POSITION;
    float3 normalOS   : NORMAL;
    float4 tangentOS  : TANGENT;
    float2 uv         : TEXCOORD0;
    float2 uv2        : TEXCOORD1;
    float4 color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

struct Varyings
{
    float4 positionCS : SV_POSITION;
    float3 positionWS : TEXCOORD0;
    float3 normalWS   : TEXCOORD1;
    float4 tangentWS  : TEXCOORD2;
    float4 uv         : TEXCOORD3;
    float3 positionOS : TEXCOORD4;
    float3 normalOS   : TEXCOORD5;
    float4 color      : COLOR;
    UNITY_VERTEX_INPUT_INSTANCE_ID
    UNITY_VERTEX_OUTPUT_STEREO
};

struct Y2555Surface
{
    float3 albedo;
    float3 normalWS;
    float  metallic;
    float  smoothness;
    float  occlusion;
    float3 emission;
    float  alpha;
    float  clipThreshold;   // < 0: kein Ausschnitt
};

Y2555Surface DefaultSurface(Varyings i)
{
    Y2555Surface s;
    s.albedo = float3(0.5, 0.5, 0.5);
    s.normalWS = normalize(i.normalWS);
    s.metallic = 0.0;
    s.smoothness = 0.3;
    s.occlusion = 1.0;
    s.emission = float3(0, 0, 0);
    s.alpha = 1.0;
    s.clipThreshold = -1.0;
    return s;
}

// Ein einzelner Schattenabgriff der Sonne (ohne weiche Kante) – für Nebeneffekte wie das Durchleuchten von Laub.
// Den weichen Schatten rechnet die Beleuchtung ohnehin; ihn dafür ein zweites Mal zu filtern, verdoppelt nur die Arbeit.
half Y2555MainShadowOneTap(float3 positionWS)
{
#if defined(MAIN_LIGHT_CALCULATE_SHADOWS)
    float4 sc = TransformWorldToShadowCoord(positionWS);
    half a = SAMPLE_TEXTURE2D_SHADOW(_MainLightShadowmapTexture, sampler_LinearClampCompare, sc.xyz);
    a = LerpWhiteTo(a, GetMainLightShadowParams().x);
    a = BEYOND_SHADOW_FAR(sc) ? half(1.0) : a;
    return lerp(a, half(1.0), GetMainLightShadowFade(positionWS));
#else
    return half(1.0);
#endif
}

// Wind für Vegetation: sanftes Schwingen plus Böen. amount = Biegsamkeit (0..1)
float3 ApplyWind(float3 positionWS, float amount, float phase)
{
    float t = _Time.y;
    float2 dir = _Y2555_WindDir.xy;
    float strength = _Y2555_WindDir.z;
    float gust = sin(dot(positionWS.xz, dir) * 0.045 + t * 0.9) * 0.5 + 0.5;
    float sway = sin(t * 1.7 + phase * 6.283 + positionWS.x * 0.31 + positionWS.z * 0.27);
    float flutter = sin(t * 5.3 + positionWS.x * 2.1 + positionWS.y * 1.7 + phase * 20.0) * 0.18;
    float d = (sway * 0.55 + flutter) * (0.35 + gust * 0.9) * strength * amount;
    positionWS.xz += dir * d;
    positionWS.y -= abs(d) * 0.18;
    return positionWS;
}

// Ganzer Baum wiegt sich: Auslenkung wächst mit der Höhe über der Wurzel (Ursprung des Objekts).
// Stamm und Laub rufen dieselbe Funktion, damit nichts auseinanderreißt.
float3 ApplyTreeSway(float3 positionWS, float amount)
{
    float3 root = float3(UNITY_MATRIX_M._m03, UNITY_MATRIX_M._m13, UNITY_MATRIX_M._m23);
    float hgt = max(positionWS.y - root.y, 0.0);
    float t = _Time.y;
    float2 dir = _Y2555_WindDir.xy;
    float strength = _Y2555_WindDir.z;
    float phase = dot(root.xz, float2(0.131, 0.173));
    float gust = sin(dot(root.xz, dir) * 0.045 + t * 0.9) * 0.5 + 0.5;
    float bend = min(hgt * hgt * 0.0011, 0.35 + hgt * 0.012);
    float sway = (sin(t * 0.83 + phase) * 0.62 + sin(t * 1.97 + phase * 1.7) * 0.24 + 0.35) * (0.3 + gust * 0.9);
    float2 cross2 = float2(-dir.y, dir.x);
    float side = sin(t * 0.61 + phase * 2.3) * 0.3;
    positionWS.xz += (dir * sway + cross2 * side) * bend * strength * amount;
    return positionWS;
}

#endif
