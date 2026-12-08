#ifndef Y2555_FOLIAGE_SURFACE_INCLUDED
#define Y2555_FOLIAGE_SURFACE_INCLUDED

#if defined(_ALPHATEST)
    #define Y2555_ALPHACLIP
#endif
#define Y2555_NO_BACKFACE_FLIP
#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_MainTex);
SAMPLER(sampler_MainTex);
TEXTURE2D(_NormalTex);

CBUFFER_START(UnityPerMaterial)
float4 _MainTex_ST;
float4 _ColorDark;
float4 _ColorLight;
float4 _ColorVar;
float4 _Tint;
float4 _EmissionColor;
float _Cutoff;
float _WindAmount;
float _Translucency;
float _Smoothness;
float _AlphaTest;
float _TexStrength;
float _Photo;
float _NormalStrength;
float _Spherical;
float _TreeSway;
float4 _GrassFade;
float _ShadowThin;
float _SkyGlow;
CBUFFER_END

#include "Lib/Y2555SkyMap.hlsl"

#if !defined(Y2555_CUSTOM_VERTEX)
void Y2555_Vertex(inout Attributes v, inout float3 positionWS)
{
    if (_TreeSway > 0.001) positionWS = ApplyTreeSway(positionWS, _TreeSway);
    positionWS = ApplyWind(positionWS, v.color.r * _WindAmount, v.color.b);
}
#else
void Y2555_Vertex(inout Attributes v, inout float3 positionWS);
#endif

float _Y2555_NightLights;

void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float4 tex = float4(1, 1, 1, 1);
#if defined(_ALPHATEST)
    tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy);
    float a = tex.a;
    s.alpha = saturate((a - _Cutoff) / max(fwidth(a), 1e-4) + 0.5);
    s.clipThreshold = 0.02;
    // Tiefen- und Schattenpässe schneiden hart
    #if !defined(Y2555_PASS_FORWARD)
    s.alpha = a;
    s.clipThreshold = _Cutoff;
    #endif
    // Laub lässt Licht durch: ein Teil der Schattenpunkte entfällt, der Filter macht daraus lichte Schatten mit Sonnenflecken
    #if defined(Y2555_PASS_SHADOW)
    if (InterleavedGradientNoiseY(i.positionCS.xy) < _ShadowThin) s.alpha = 0.0;
    #endif
#endif
#if defined(Y2555_PASS_FORWARD)
    float shade = i.color.g;
    float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
    float3 nSphere = normalize(i.normalWS);
    float3 col;
    float varN = SampleNoise(i.positionWS.xz * 0.013).a;
    #if defined(_ALPHATEST)
    if (_Photo > 0.5)
    {
        // gescannte Blätter: Farbe aus dem Atlas, Ton je Karte und über die Landschaft leicht verschoben
        col = tex.rgb * _Tint.rgb;
        float v = saturate(i.color.a * 0.8 + varN * 0.45 - 0.25);
        col = lerp(col, col * _ColorVar.rgb * 2.0, v * 0.65);
        col *= lerp(0.62, 1.0, shade);
    #if defined(Y2555_GRASS)
        // Bodenbewuchs: gedecktere Töne, vereinzelt welke Wedel und Halme
        float lum = dot(col, float3(0.3, 0.59, 0.11));
        col = lerp(float3(lum, lum, lum), col, 0.74);
        col = lerp(col, float3(0.5, 0.36, 0.16) * lum * 2.4, smoothstep(0.84, 0.96, i.color.a));
    #endif

        // Blattnormale aus dem Atlas; die Kartenebene ergibt sich aus den Bildschirmableitungen
        float3 flatN = normalize(cross(ddy(i.positionWS), ddx(i.positionWS)));
        if (dot(flatN, V) < 0.0) flatN = -flatN;
        float3 T = i.tangentWS.xyz - flatN * dot(i.tangentWS.xyz, flatN);
        T = T * rsqrt(max(dot(T, T), 1e-6));
        float3 B = cross(flatN, T) * (i.tangentWS.w < 0.0 ? -1.0 : 1.0);
        float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D(_NormalTex, sampler_MainTex, i.uv.xy), _NormalStrength);
        float3 nd = normalize(T * tn.x + B * tn.y + flatN * tn.z);
        // Blätter streuen Licht: die Normale neigt sich der Sonne zu, damit abgewandte Zweige nicht schwarz werden
        // … und dem Betrachter, sonst spiegeln flach gesehene Karten den Himmel und wirken milchig
        s.normalWS = normalize(lerp(nd, nSphere, _Spherical) + _MainLightPosition.xyz * 0.45 + V * 0.45);
    }
    else
    #endif
    {
        #if !defined(_ALPHATEST)
        if (_TexStrength > 0.001)
        {
            float3 bark = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy * _MainTex_ST.xy).rgb;
            tex.rgb = lerp(float3(1, 1, 1), bark * 2.4, _TexStrength);
            tex.g = 1.0;
        }
        #endif
        col = lerp(_ColorDark.rgb, _ColorLight.rgb, saturate(shade * tex.g * 1.25));
        col = lerp(col, _ColorVar.rgb * (0.4 + 0.6 * shade), saturate(i.color.a * 0.7 + varN * 0.35 - 0.2));
        #if defined(_ALPHATEST)
        col *= 0.8 + 0.4 * tex.r;
        #else
        col *= tex.rgb;
        #endif
    }

    s.albedo = col;
    s.metallic = 0.0;
    s.smoothness = _Smoothness + _Y2555_Weather.w * 0.35;
    s.occlusion = lerp(0.55, 1.0, shade);

    // Durchleuchten im Gegenlicht
    Light mainLight = GetMainLight();
    mainLight.shadowAttenuation = Y2555MainShadowOneTap(i.positionWS);
    float back = pow(saturate(dot(V, -mainLight.direction)), 3.0);
    float wrap = saturate(dot(s.normalWS, mainLight.direction) * 0.5 + 0.5);
    float3 transCol = col * float3(1.05, 1.15, 0.55);
    float3 trans = mainLight.color * mainLight.shadowAttenuation * transCol * (back * 1.3 + wrap * 0.1 + saturate(-dot(s.normalWS, mainLight.direction)) * 0.35) * _Translucency * shade;
    // Blätter leuchten auch im Schatten etwas: durchscheinendes Himmelslicht
    trans += transCol * SampleSH(float3(0.0, 1.0, 0.0)) * _SkyGlow * shade;
    // Eigenleuchten (Pilze): am Tag ein Schimmer, nachts trägt es den Wald
    s.emission = trans + _EmissionColor.rgb * tex.g * (0.6 + 0.4 * sin(_Time.y * 1.3 + i.color.b * 40.0)) * lerp(0.14, 1.7, _Y2555_NightLights);
#endif
}

#endif
