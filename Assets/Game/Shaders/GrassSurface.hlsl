#ifndef Y2555_GRASS_SURFACE_INCLUDED
#define Y2555_GRASS_SURFACE_INCLUDED

// Bodenbewuchs: Karten aus dem Bodenatlas. Jeder Flicken (Mesh) enthält nur Wurzelpunkte und Eckkennungen;
// Höhe, Dichte und Pflanzenart kommen aus den Weltkarten.
#define Y2555_CUSTOM_VERTEX
#define Y2555_GRASS
#define _ALPHATEST
#include "FoliageSurface.hlsl"

TEXTURE2D(_Y2555_TerrainHeight);
TEXTURE2D(_Y2555_Growth);
float4 _Y2555_GrassParams;

float GrassTerrainHeight(float2 xz)
{
    float2 uv = (xz + _Y2555_GrassParams.y) * _Y2555_GrassParams.x;
    return SAMPLE_TEXTURE2D_LOD(_Y2555_TerrainHeight, sampler_LinearClamp, uv, 0).r * _Y2555_GrassParams.w + _Y2555_GrassParams.z;
}

// Mesh: POSITION = Wurzel, NORMAL = Kartenrichtung (rechts), UV0 = Ecke (0/1), UV1 = Breite/Höhe,
// COLOR: R Dichte-Zufall, G Arten-Zufall, B Phase, A Farbvariation
void Y2555_Vertex(inout Attributes v, inout float3 positionWS)
{
    float3 root = positionWS;
    float2 corner = v.uv;
    float rnd = v.color.r, pick = v.color.g;
    float3 right = normalize(TransformObjectToWorldDir(v.normalOS));

    float h = GrassTerrainHeight(root.xz);
    float hx = GrassTerrainHeight(root.xz + float2(1.5, 0.0));
    float hz = GrassTerrainHeight(root.xz + float2(0.0, 1.5));
    float3 groundN = normalize(float3(h - hx, 1.5, h - hz));

    float2 guv = (root.xz + _Y2555_SkyMapParams.y) * _Y2555_SkyMapParams.x;
    float4 g = SAMPLE_TEXTURE2D_LOD(_Y2555_Growth, sampler_LinearClamp, guv, 0);
    // feines Rauschen bricht die Ränder der Bewuchskarte auf
    float fine = SampleNoiseLod(root.xz * 0.037, 0).r;
    float wGrass = g.r, wTall = g.g, wDry = g.b, wFern = g.a;
    float sum = wGrass + wTall + wDry + wFern;
    float cover = saturate(max(max(wGrass, wTall), max(wDry, wFern)) * 1.5 + (fine - 0.5) * 0.5);
    float keep = step(rnd, cover * cover * 1.15) * step(0.02, sum) * step(groundN.y, 2.0) * step(0.86, groundN.y);

    // Pflanzenart nach den Anteilen der Karte, dazu eingestreute Kräuter und Blüten
    float t = pick * max(sum, 1e-3);
    float tile = 0.0, size = 1.0, tall = 0.0;
    float sub = frac(pick * 37.7);
    float plantRnd = frac(rnd * 5.31 + pick * 11.7);
    if (t < wFern)
    {
        // Waldboden: Farn in Horsten, dazwischen Waldgras, Kräuter und offene Laubstreu
        float clump = SampleNoiseLod(root.xz * 0.09 + 0.61, 0).g;
        float fernHere = smoothstep(0.38, 0.62, clump + (sub - 0.5) * 0.5);
        if (sub < 0.62 * fernHere) { tile = frac(sub * 13.0) < 0.6 ? 7.0 : 8.0; size = lerp(0.95, 1.75, plantRnd); }
        else if (sub < 0.62 * fernHere + 0.2) { tile = frac(sub * 7.0) < 0.6 ? 1.0 : 0.0; size = lerp(0.7, 1.1, plantRnd); }
        else if (sub < 0.62 * fernHere + 0.27) { tile = 10.0; size = lerp(0.8, 1.2, plantRnd); }
        else keep = 0.0;
    }
    else if (t < wFern + wDry) { tile = sub < 0.6 ? 5.0 : (sub < 0.85 ? 6.0 : 4.0); size = 1.15; tall = 0.35; }
    else if (t < wFern + wDry + wTall) { tile = sub < 0.4 ? 2.0 : (sub < 0.75 ? 3.0 : 4.0); size = 1.35; tall = 1.0; }
    else
    {
        tile = sub < 0.5 ? 0.0 : 1.0;
        float herb = frac(pick * 91.3 + rnd * 13.1);
        float flowerField = SampleNoiseLod(root.xz * 0.011 + 0.37, 0).a;
        if (herb < 0.05) tile = 9.0;
        else if (herb < 0.085) tile = 10.0;
        else if (herb < 0.085 + 0.07 * flowerField) tile = frac(pick * 5.1) < 0.4 ? 11.0 : (frac(pick * 5.1) < 0.75 ? 12.0 : 15.0);
        else if (herb > 0.97) tile = 6.0;
    }

    // Aus- und Einblenden über die Entfernung, je Pflanze leicht versetzt
    float dist = distance(root.xz, _WorldSpaceCameraPos.xz);
    float jitter = frac(rnd * 7.31 + pick * 3.7);
    float fadeOut = saturate((_GrassFade.y - dist) / max(_GrassFade.y - _GrassFade.x, 0.01) - jitter * 0.35);
    float fadeIn = _GrassFade.w < 0.0 ? 1.0 : saturate((dist - _GrassFade.w) / 6.0 + jitter * 0.5);
    float scale = keep * smoothstep(0.0, 0.3, fadeOut) * fadeIn * size * _GrassFade.z;

    float width = v.uv2.x * scale;
    float height = v.uv2.y * scale * (1.0 + tall * 0.25);

    float3 pos = float3(root.x, h - 0.04, root.z);
    pos += right * (corner.x - 0.5) * width;
    pos += lerp(float3(0, 1, 0), groundN, 0.6) * corner.y * height;

    // Wind: die Spitzen neigen sich, Böen laufen über die Wiese
    float2 wdir = _Y2555_WindDir.xy;
    float time = _Time.y;
    float gust = sin(dot(root.xz, wdir) * 0.21 - time * 1.6) * 0.5 + 0.5;
    float sway = sin(time * 2.3 + root.x * 0.9 + root.z * 0.7 + v.color.b * 6.28) * 0.5 + gust;
    pos.xz += wdir * sway * _Y2555_WindDir.z * _WindAmount * 0.22 * corner.y * corner.y * height;

    positionWS = pos;

    // Kachel im Bodenatlas (4 × 4, Reihe 0 oben)
    float col = fmod(tile, 4.0), row = floor(tile / 4.0);
    float2 pad = float2(0.004, 0.004);
    float flip = frac(rnd * 17.3) < 0.5 ? corner.x : 1.0 - corner.x;
    v.uv = float2((col + lerp(pad.x * 4.0, 1.0 - pad.x * 4.0, flip)) * 0.25, (3.0 - row + lerp(pad.y * 4.0, 1.0 - pad.y * 4.0, corner.y)) * 0.25);

    // Beleuchtung folgt dem Boden; unten dunkler (Halme beschatten einander)
    v.normalOS = TransformWorldToObjectDir(normalize(groundN + float3(0, 0.6, 0)));
    // je Pflanze etwas heller oder dunkler, damit die Fläche nicht wie ein Teppich wirkt
    v.color = float4(corner.y, lerp(0.3, 1.0, corner.y) * lerp(0.62, 1.08, plantRnd), v.color.b, v.color.a);
}

#endif
