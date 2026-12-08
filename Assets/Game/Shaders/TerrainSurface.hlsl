#ifndef Y2555_TERRAIN_SURFACE_INCLUDED
#define Y2555_TERRAIN_SURFACE_INCLUDED

// Gelände: neun Bodenschichten aus zwei Texturstapeln, nach Höhenkarte überblendet (Gras wächst zuerst in den Fugen,
// Sand liegt in den Senken), Fels dreiseitig abgebildet, Pfützen bei Nässe. Schichtfolge wie TerrainForge.Defs.
#define Y2555_PRE_VERTEX
#define Y2555_DETAIL_NORMALS
#include "Lib/Y2555LitCore.hlsl"
#include "Lib/Y2555Triplanar.hlsl"

TEXTURE2D_ARRAY(_LayerAlbedo); SAMPLER(sampler_LayerAlbedo);
TEXTURE2D_ARRAY(_LayerNormal);
TEXTURE2D(_Control0); SAMPLER(sampler_Control0);
TEXTURE2D(_Control1);
TEXTURE2D(_Y2555_Streets);
float4 _Y2555_SkyMapParams;   // x: 1/Weltgröße, y: halbe Weltgröße

CBUFFER_START(UnityPerMaterial)
float4 _Control0_TexelSize;
float _FarTile;
CBUFFER_END

#ifdef UNITY_INSTANCING_ENABLED
TEXTURE2D(_TerrainHeightmapTexture);
TEXTURE2D(_TerrainNormalmapTexture);
SAMPLER(sampler_TerrainNormalmapTexture);
float4 _TerrainHeightmapRecipSize;
float4 _TerrainHeightmapScale;
#endif

UNITY_INSTANCING_BUFFER_START(Terrain)
    UNITY_DEFINE_INSTANCED_PROP(float4, _TerrainPatchInstanceData)
UNITY_INSTANCING_BUFFER_END(Terrain)

#define LAYERS 9
//                                   Gras   Waldb. Fels   Geröll Rosts. Strand Asph.  Schl.  Pflaster
static const float LayerTile[LAYERS]   = { 3.4,   3.2,   6.5,   4.6,   5.0,   4.2,   4.6,   5.2,   3.2 };
static const float LayerBump[LAYERS]   = { 1.1,   1.1,   1.3,   1.2,   0.8,   0.9,   1.2,   0.9,   1.1 };
static const float LayerGloss[LAYERS]  = { 0.7,   0.7,   1.0,   0.9,   0.9,   1.1,   1.1,   0.8,   1.0 };
static const float LayerPuddle[LAYERS] = { 0.0,   0.05,  0.0,   0.1,   0.0,   0.3,   1.0,   0.5,   0.8 };
static const float LayerTri[LAYERS]    = { 0.0,   0.0,   1.0,   1.0,   0.0,   0.0,   0.0,   0.0,   0.0 };
// Entsättigung: manche Scans sind für ihre Rolle zu bunt (rötlicher Schotter, rosa Küstensand)
static const float LayerDesat[LAYERS]  = { 0.0,   0.0,   0.62,  0.7,   0.0,   0.55,  0.0,   0.3,   0.0 };
static const float3 LayerTint[LAYERS] =
{
    float3(0.46, 0.52, 0.30), float3(0.56, 0.52, 0.40), float3(0.80, 0.81, 0.84), float3(0.98, 0.97, 0.95), float3(1.00, 0.62, 0.36),
    float3(1.55, 1.42, 1.15), float3(0.80, 0.80, 0.82), float3(0.62, 0.56, 0.53), float3(0.56, 0.57, 0.54)
};

void Y2555_PreVertex(inout Attributes v)
{
#ifdef UNITY_INSTANCING_ENABLED
    float2 patchVertex = v.positionOS.xy;
    float4 instanceData = UNITY_ACCESS_INSTANCED_PROP(Terrain, _TerrainPatchInstanceData);
    float2 sampleCoords = (patchVertex.xy + instanceData.xy) * instanceData.z;
    float height = UnpackHeightmap(_TerrainHeightmapTexture.Load(int3(sampleCoords, 0)));
    v.positionOS.xz = sampleCoords * _TerrainHeightmapScale.xz;
    v.positionOS.y = height * _TerrainHeightmapScale.y;
    v.normalOS = _TerrainNormalmapTexture.Load(int3(sampleCoords, 0)).rgb * 2.0 - 1.0;
    v.uv = sampleCoords * _TerrainHeightmapRecipSize.zw;
#endif
}

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

// Normale + Höhe + Glätte einer Schicht; Fels und Geröll an Steilhängen von der Seite abgebildet
float4 LayerNH(int k, TriUV t, float inv, float tri, out float3 offset)
{
    float4 r = 0;
    offset = 0;
    float3 w = lerp(float3(0, 1, 0), t.w, tri);
    UNITY_BRANCH if (w.y > 0.0)
    {
        float4 s = SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerNormal, sampler_LayerAlbedo, t.y * inv, k, t.dxY * inv, t.dyY * inv);
        float2 n = s.rg * 2.0 - 1.0;
        offset += float3(n.x, 0.0, n.y) * w.y;
        r += s * w.y;
    }
    UNITY_BRANCH if (w.x > 0.0)
    {
        float4 s = SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerNormal, sampler_LayerAlbedo, t.x * inv, k, t.dxX * inv, t.dyX * inv);
        float2 n = s.rg * 2.0 - 1.0;
        offset += float3(0.0, n.y, n.x) * w.x;
        r += s * w.x;
    }
    UNITY_BRANCH if (w.z > 0.0)
    {
        float4 s = SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerNormal, sampler_LayerAlbedo, t.z * inv, k, t.dxZ * inv, t.dyZ * inv);
        float2 n = s.rg * 2.0 - 1.0;
        offset += float3(n.x, n.y, 0.0) * w.z;
        r += s * w.z;
    }
    return r;
}

float4 LayerAlbedo(int k, TriUV t, float inv, float tri)
{
    float4 r = 0;
    float3 w = lerp(float3(0, 1, 0), t.w, tri);
    UNITY_BRANCH if (w.y > 0.0) r += SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerAlbedo, sampler_LayerAlbedo, t.y * inv, k, t.dxY * inv, t.dyY * inv) * w.y;
    UNITY_BRANCH if (w.x > 0.0) r += SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerAlbedo, sampler_LayerAlbedo, t.x * inv, k, t.dxX * inv, t.dyX * inv) * w.x;
    UNITY_BRANCH if (w.z > 0.0) r += SAMPLE_TEXTURE2D_ARRAY_GRAD(_LayerAlbedo, sampler_LayerAlbedo, t.z * inv, k, t.dxZ * inv, t.dyZ * inv) * w.z;
    return r;
}

void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float3 N = normalize(i.normalWS);
#ifdef UNITY_INSTANCING_ENABLED
    float2 nuv = (i.uv.xy / _TerrainHeightmapRecipSize.zw + 0.5) * _TerrainHeightmapRecipSize.xy;
    N = normalize(SAMPLE_TEXTURE2D(_TerrainNormalmapTexture, sampler_TerrainNormalmapTexture, nuv).rgb * 2.0 - 1.0);
#endif
    s.normalWS = N;
#if defined(Y2555_PASS_FORWARD)
    float3 p = i.positionWS;
    float4 c0 = SAMPLE_TEXTURE2D(_Control0, sampler_Control0, i.uv.xy);
    float4 c1 = SAMPLE_TEXTURE2D(_Control1, sampler_Control0, i.uv.xy);
    float w[LAYERS];
    w[0] = c0.r; w[1] = c0.g; w[2] = c0.b; w[3] = c0.a;
    w[4] = c1.r; w[5] = c1.g; w[6] = c1.b; w[7] = c1.a;
    w[8] = saturate(1.0 - dot(c0, float4(1, 1, 1, 1)) - dot(c1, float4(1, 1, 1, 1)));

    float dist = distance(p, _WorldSpaceCameraPos);
    float farMix = smoothstep(30.0, 130.0, dist);
    TriUV t = TriSetup(p, N, 1.0);
    float4 macro = SampleNoise(p.xz * 0.0031);
    float4 fine = SampleNoise(p.xz * 0.043);

    // 1) Höhen lesen: wer oben liegt, gewinnt die Überblendung
    float4 nh[LAYERS];
    float3 off[LAYERS];
    float hb[LAYERS];
    float top = 0.0;
    int k;
    for (k = 0; k < LAYERS; k++)
    {
        nh[k] = float4(0.5, 0.5, 0.5, 0.2);
        off[k] = float3(0, 0, 0);
        hb[k] = 0.0;
        UNITY_BRANCH if (w[k] > 0.004)
        {
            float inv = 1.0 / LayerTile[k];
            nh[k] = LayerNH(k, t, inv, LayerTri[k], off[k]);
            hb[k] = w[k] + nh[k].b * 0.55 + (fine.r - 0.5) * 0.12;
            top = max(top, hb[k]);
        }
    }
    float depth = lerp(0.1, 0.28, farMix);
    float total = 0.0;
    float b[LAYERS];
    for (k = 0; k < LAYERS; k++)
    {
        b[k] = w[k] > 0.004 ? max(hb[k] - (top - depth), 0.0) : 0.0;
        total += b[k];
    }
    total = max(total, 1e-4);

    // 2) Farbe der beteiligten Schichten, aus der Nähe fein, in der Ferne grob gekachelt (keine sichtbare Wiederholung)
    float3 albedo = 0.0;
    float ao = 0.0, smooth = 0.0, height = 0.0, puddleW = 0.0;
    float3 nOff = 0.0;
    for (k = 0; k < LAYERS; k++)
    {
        UNITY_BRANCH if (b[k] > 0.0)
        {
            float bk = b[k] / total;
            float inv = 1.0 / LayerTile[k];
            float4 a = 0.0;
            UNITY_BRANCH if (farMix < 0.995) a += LayerAlbedo(k, t, inv, LayerTri[k]) * (1.0 - farMix);
            UNITY_BRANCH if (farMix > 0.005)
            {
                // in der Ferne grob gekachelt und weichgezeichnet: das Muster der Kachel verschwindet, der Farbton bleibt
                TriUV tf = t;
                tf.dxX *= 3.0; tf.dyX *= 3.0; tf.dxY *= 3.0; tf.dyY *= 3.0; tf.dxZ *= 3.0; tf.dyZ *= 3.0;
                a += LayerAlbedo(k, tf, inv / _FarTile, LayerTri[k]) * farMix;
            }
            float3 rgb = lerp(a.rgb, dot(a.rgb, float3(0.3, 0.59, 0.11)).xxx, LayerDesat[k]);
            albedo += rgb * LayerTint[k] * bk;
            ao += a.a * bk;
            smooth += nh[k].a * LayerGloss[k] * bk;
            height += nh[k].b * bk;
            puddleW += LayerPuddle[k] * bk;
            nOff += off[k] * LayerBump[k] * bk;
        }
    }
    albedo *= 0.86 + 0.28 * macro.r;
    albedo = lerp(albedo, albedo * float3(1.06, 1.0, 0.9), macro.a * 0.5);

    float3 n = normalize(N + nOff * lerp(1.0, 0.35, farMix));

    // Fahrbahnmarkierung auf Asphalt: Leitlinie, Fahrstreifen, Randlinien, Zebrastreifen vor Kreuzungen – abgefahren und lückenhaft
    float asphaltW = b[6] / total;
    UNITY_BRANCH if (asphaltW > 0.3 && dist < 240.0)
    {
        float2 suv = (p.xz + _Y2555_SkyMapParams.y) * _Y2555_SkyMapParams.x;
        float4 sm = SAMPLE_TEXTURE2D_LOD(_Y2555_Streets, sampler_LinearClamp, suv, 0);
        bool onA = abs(sm.r) < sm.g, onB = abs(sm.b) < sm.a;
        float lateral = 0.0, along = 0.0, hw = 0.0, crossing = 99.0;
        if (onA && !onB) { lateral = sm.r; along = p.z; hw = sm.g; crossing = abs(sm.b) - sm.a; }
        else if (onB && !onA) { lateral = sm.b; along = p.x; hw = sm.a; crossing = abs(sm.r) - sm.g; }
        if (hw > 5.0)
        {
            float road = hw - 3.9;                         // Fahrbahn zwischen den Gehwegen
            float aa = dist * 0.0014 + 0.012;
            bool avenue = hw > 12.0;
            float dash = step(frac(along / 9.0), 0.42);
            float away = step(7.5, crossing);              // vor der Kreuzung enden die Linien
            float mark = 0.0;
            if (avenue)
            {
                mark = max(mark, smoothstep(0.08 + aa, 0.08, abs(abs(lateral) - 0.2)) * away);
                mark = max(mark, smoothstep(0.07 + aa, 0.07, abs(abs(lateral) - road * 0.5)) * dash * away);
            }
            else mark = max(mark, smoothstep(0.075 + aa, 0.075, abs(lateral)) * dash * away);
            mark = max(mark, smoothstep(0.07 + aa, 0.07, abs(abs(lateral) - (road - 0.35))) * away);
            float zebra = step(2.2, crossing) * step(crossing, 6.2) * step(frac(lateral * 0.9), 0.5) * step(abs(lateral), road - 0.6);
            mark = max(mark, zebra);
            float stop = step(6.9, crossing) * step(crossing, 7.4) * step(lateral, 0.0) * step(-road + 0.4, lateral);
            mark = max(mark, stop);
            float wearN = SampleNoise(p.xz * 0.19).g * 0.55 + fine.b * 0.5 + height * 0.45;
            mark *= smoothstep(0.42, 0.78, wearN);
            float3 paint = avenue && abs(lateral) < 0.6 ? float3(0.72, 0.56, 0.16) : float3(0.72, 0.71, 0.66);
            float k2 = mark * 0.85 * saturate((asphaltW - 0.3) * 3.0) * saturate((240.0 - dist) / 70.0);
            albedo = lerp(albedo, paint, k2);
            smooth = lerp(smooth, 0.3, k2 * 0.5);
        }
    }

    // Nässe und Pfützen in den Senken
    float wetAll = _Y2555_Weather.w;
    float level = wetAll * puddleW * (0.2 + 0.9 * macro.g);
    float puddle = saturate((level - height) * 8.0) * smoothstep(0.93, 0.995, N.y);
    albedo *= 1.0 - wetAll * 0.22;
    albedo *= 1.0 - puddle * 0.4;
    smooth = lerp(smooth, 0.8, wetAll * 0.6);
    smooth = lerp(smooth, 0.97, puddle);
    n = normalize(lerp(n, N, puddle * 0.96));

    s.albedo = albedo;
    s.normalWS = n;
    s.metallic = 0.0;
    s.smoothness = saturate(smooth);
    s.occlusion = saturate(lerp(1.0, ao, 0.9));
#endif
}

#endif
