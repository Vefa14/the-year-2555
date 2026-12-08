#ifndef Y2555_STRUCTURE_SURFACE_INCLUDED
#define Y2555_STRUCTURE_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"
#include "Lib/Y2555Triplanar.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
TEXTURE2D(_NormalTex);
TEXTURE2D(_MaskTex);
TEXTURE2D(_RustTex); SAMPLER(sampler_RustTex);
TEXTURE2D(_MossTex); SAMPLER(sampler_MossTex);

CBUFFER_START(UnityPerMaterial)
float4 _BaseColor;
float4 _SecondColor;
float4 _RustColor;
float4 _MossColor;
float4 _EmissionColor;
float4 _TexMean;
float _Metallic;
float _Smoothness;
float _RustAmount;
float _MossAmount;
float _DirtAmount;
float _PanelSize;
float _PanelStrength;
float _DetailScale;
float _BumpStrength;
float _EmissionMask;
float _ObjectSpace;
float _Glitch;
float _Tile;
float _NormalStrength;
float _TexTint;
float _PaintOnly;
float _Puddles;
float _Cutoff;
float _EdgeMetal;
CBUFFER_END

void Y2555_Vertex(inout Attributes v, inout float3 positionWS)
{
    // Störeffekt außer Kontrolle geratener Maschinen: kurze Versätze
    if (_Glitch > 0.001)
    {
        float t = floor(_Time.y * 14.0);
        float band = step(0.93 - _Glitch * 0.25, Hash21(float2(floor(positionWS.y * 9.0), t)));
        positionWS.xz += (Hash22(float2(t, floor(positionWS.y * 9.0))) - 0.5) * 0.09 * band * _Glitch;
    }
}

void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
#if defined(_OBJECT_SPACE)
    float3 p = i.positionOS + i.uv.w * 37.0;
    float3 n = normalize(i.normalOS);
#else
    float3 p = i.positionWS;
    float3 n = s.normalWS;
#endif
    float3 nWS = s.normalWS;
    float3 nGeo = nWS;
    float wear = i.color.r;
    float ao = i.color.g;
    float grime = i.color.b;
    float growth = i.color.a;

    float4 detail = TriplanarNoise(p, n, _DetailScale);
    float4 macro = TriplanarNoiseSmooth(p, n, _DetailScale * 0.13);

    // Paneelraster entlang der dominanten Achse
    float3 an = abs(n);
    float2 puv = an.x > max(an.y, an.z) ? p.zy : (an.y > an.z ? p.xz : p.xy);
    float seam = 0.0;
    float rnd2 = 0.5;
    if (_PanelStrength > 0.001)
    {
        float2 cell = puv / max(_PanelSize, 0.01);
        float2 cid = floor(cell);
        float cellRnd = Hash21(cid + 3.7);
        // manche Paneele sind halbiert
        float2 sub = cellRnd > 0.6 ? float2(2.0, 1.0) : (cellRnd < 0.2 ? float2(1.0, 2.0) : float2(1.0, 1.0));
        float2 cell2 = cell * sub;
        float2 cid2 = floor(cell2);
        rnd2 = Hash21(cid2 + sub * 11.0);
        float2 g = abs(frac(cell2) - 0.5);
        float2 fw = fwidth(cell2) * 1.5 + 0.012;
        seam = saturate(max(smoothstep(0.5 - fw.x, 0.5, g.x), smoothstep(0.5 - fw.y, 0.5, g.y)));
        seam *= _PanelStrength;
        seam *= saturate(1.0 - length(fwidth(cell2)) * 2.5);
    }

    float3 base;
    float texAO = 1.0, height = 0.5, baseMetal, baseSmooth;
#if defined(_PBR_TEX)
    TriUV tri = TriSetup(p, n, _Tile);
    float4 texA = TriSample(TEXTURE2D_ARGS(_MainTex, sampler_MainTex), tri);
    float4 texM = TriSample(TEXTURE2D_ARGS(_MaskTex, sampler_MainTex), tri);
    float3 texN = TriNormal(TEXTURE2D_ARGS(_NormalTex, sampler_MainTex), tri, n, _NormalStrength);
    #if defined(_OBJECT_SPACE)
        nWS = normalize(TransformObjectToWorldNormal(texN));
    #else
        nWS = texN;
    #endif
    #if defined(_ALPHATEST_ON)
        s.alpha = texA.a;
        s.clipThreshold = _Cutoff;
    #endif
    // auf die Grundfarbe umfärben; bei lackierten Blechen nur den Lack, nicht den freiliegenden Rost
    float3 tint = _BaseColor.rgb / max(_TexMean.rgb, 0.03);
    float mx = max(texA.r, max(texA.g, texA.b)), mn = min(texA.r, min(texA.g, texA.b));
    float paint = saturate(1.0 - (mx - mn) / max(mx, 0.02) * 2.6) * smoothstep(0.1, 0.3, mx);
    float tintAmount = _TexTint * lerp(1.0, paint, _PaintOnly);
    float3 second = lerp(_BaseColor.rgb, _SecondColor.rgb, step(0.62, rnd2) * _PanelStrength) / max(_BaseColor.rgb, 0.02);
    base = texA.rgb * lerp(float3(1, 1, 1), tint * second, tintAmount);
    base *= 0.9 + 0.2 * macro.r;
    texAO = texM.g;
    height = texM.b;
    baseMetal = saturate(texM.r * _Metallic);
    baseSmooth = saturate(texM.a * _Smoothness);
#else
    base = lerp(_BaseColor.rgb, _SecondColor.rgb, step(0.62, rnd2) * _PanelStrength);
    base *= 0.86 + 0.28 * macro.r;
    base *= 0.93 + 0.14 * rnd2;
    baseMetal = _Metallic;
    baseSmooth = _Smoothness * (0.75 + 0.5 * macro.b);
#endif

    float cavity = (1.0 - ao) + (1.0 - texAO) * 0.6 + saturate(0.5 - height) * 0.5;
    float wall = 1.0 - saturate(abs(nGeo.y) * 1.6);

    // Rost: Flecken, bevorzugt in Fugen, an Kanten und wo es herunterläuft
    float streak = SampleNoise(float2(puv.x * 0.9, puv.y * 0.07) * _DetailScale * 2.0).r;
    float rustField = macro.a * 0.55 + detail.r * 0.3 + streak * 0.35 + seam * 0.25 + cavity * 0.35 + grime * 0.5 + (0.5 - height) * 0.35;
    float rust = smoothstep(1.02 - _RustAmount * 0.75, 1.18 - _RustAmount * 0.6, rustField + _RustAmount * 0.35);
    rust *= saturate(_RustAmount * 10.0);          // ohne Rostanteil bleibt der Werkstoff rostfrei, auch in tiefen Fugen
    float3 rustCol = _RustColor.rgb * (0.55 + 0.9 * detail.g) * lerp(float3(1, 1, 1), float3(1.5, 0.95, 0.6), detail.b);
#if defined(_PBR_TEX)
    UNITY_BRANCH if (rust > 0.002)
    {
        float3 rt = TriSample(TEXTURE2D_ARGS(_RustTex, sampler_RustTex), tri).rgb;
        rustCol = rt * (0.75 + 0.5 * detail.g);
    }
#endif

    // Schmutz in Vertiefungen, Laufspuren an senkrechten Flächen
    float dirt = saturate(cavity * 1.2 + macro.g * 0.5 - 0.25) * _DirtAmount;
    float drip = smoothstep(0.5, 0.95, streak * 0.75 + macro.r * 0.35) * wall * _DirtAmount;

    // Kantenabrieb legt blankes Metall frei
    float chip = smoothstep(0.35, 0.8, wear * (0.72 + 0.5 * macro.b) + detail.b * 0.55 - 0.3 + (height - 0.5) * 0.3);
    // lackierte Teile: an den Kanten ist der Lack bis auf den Stahl durchgescheuert
    float bare = chip * _EdgeMetal;

    float3 albedo = base;
    albedo = lerp(albedo, albedo * 0.42, dirt);
    albedo = lerp(albedo, albedo * float3(0.46, 0.43, 0.37), drip * 0.7);
    albedo = lerp(albedo, rustCol, rust);
    albedo = lerp(albedo, float3(0.62, 0.63, 0.65), chip * baseMetal);
    albedo = lerp(albedo, albedo * 1.3 + 0.02, chip * (1.0 - baseMetal) * 0.55 * (1.0 - _EdgeMetal));
    albedo = lerp(albedo, float3(0.5, 0.5, 0.51) * (0.8 + 0.45 * detail.g), bare);
    albedo *= 1.0 - seam * 0.55;

    float metallic = baseMetal * (1.0 - rust * 0.9) * (1.0 - dirt * 0.5);
    float smooth = baseSmooth * (1.0 - rust * 0.75) * (1.0 - dirt * 0.5);
    smooth = lerp(smooth, 0.72, chip * 0.6 * baseMetal);
    metallic = lerp(metallic, 0.95, bare);
    smooth = lerp(smooth, 0.58, bare);

    // Bewuchs: Moos sitzt zuerst in den Senken der Oberfläche, auf Oberseiten und wo es feucht bleibt
    float up = smoothstep(0.15, 0.8, nGeo.y);
    float mossField = macro.a * 0.5 + macro.r * 0.3 + detail.r * 0.15 + cavity * 0.3 + seam * 0.2 + (0.5 - height) * 0.9 + growth * 0.9;
    float mossEdge = (mossField - (1.02 - _MossAmount * 0.9)) * saturate(up + growth * 1.6) * step(0.001, _MossAmount + growth);
    float mossLum = detail.g;
    float3 mossCol = _MossColor.rgb * (0.55 + 0.75 * detail.g);
    float moss = smoothstep(0.0, 0.2, mossEdge);
#if defined(_PBR_TEX)
    UNITY_BRANCH if (mossEdge > -0.12)
    {
        float3 mt = TriSample(TEXTURE2D_ARGS(_MossTex, sampler_MossTex), tri).rgb;
        mossLum = saturate(dot(mt, float3(0.3, 0.6, 0.1)) * 3.0);
        mossCol = mt * _MossColor.rgb;
        moss = smoothstep(0.0, 0.2, mossEdge + (mossLum - 0.5) * 0.22);
    }
#endif
    albedo = lerp(albedo, mossCol, moss);
    metallic *= 1.0 - moss;
    smooth = lerp(smooth, 0.1, moss);

    // Nässe und Pfützen: Wasser steht in den Senken der Höhenkarte
    float wetAll = _Y2555_Weather.w;
    float wet = wetAll * saturate(nGeo.y * 0.6 + 0.55);
    float level = wetAll * _Puddles * (0.15 + 0.95 * macro.a);
    float puddle = saturate((level - height) * 9.0) * smoothstep(0.92, 0.995, nGeo.y) * (1.0 - moss);
    albedo *= 1.0 - wet * 0.25;
    albedo *= 1.0 - puddle * 0.35;
    smooth = lerp(smooth, 0.86, wet * 0.8 * (1.0 - moss));
    smooth = lerp(smooth, 0.97, puddle);
    metallic *= 1.0 - puddle;

    // Relief
    float h = detail.b * 0.12 + macro.b * 0.1 - seam * 1.6 + rust * detail.g * 0.7 + moss * mossLum * 1.1 + dirt * detail.r * 0.3;
#if defined(_PBR_TEX)
    h *= 0.5;
#endif
    nWS = PerturbNormal(nWS, i.positionWS, h, _BumpStrength * 0.022);
    nWS = normalize(lerp(nWS, nGeo, puddle * 0.96));
    s.normalWS = nWS;

    s.albedo = albedo;
    s.metallic = metallic;
    s.smoothness = saturate(smooth);
    s.occlusion = saturate(ao * lerp(1.0, texAO, 0.85) * (1.0 - seam * 0.4));
    float emMask = lerp(1.0, i.uv.z, _EmissionMask);
    s.emission = _EmissionColor.rgb * emMask;
}

#endif
