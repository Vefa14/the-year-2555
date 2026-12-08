#ifndef Y2555_SKYMAP_INCLUDED
#define Y2555_SKYMAP_INCLUDED

// Himmelskarte: höchste Oberkante je Geländepunkt (Gelände, Bauten, Baumkronen), vorgefiltert in Mip-Stufen.
// Daraus ergibt sich, wie viel Himmel ein Ort sieht – Straßenschluchten, Hallen und Wald werden dunkler.
TEXTURE2D(_Y2555_SkyMap);
SAMPLER(sampler_Y2555_SkyMap);
float4 _Y2555_SkyMapParams;   // x: 1/Weltgröße, y: halbe Weltgröße, z: Grundhöhe, w: Höhenbereich
float4 _Y2555_SkyMapParams2;  // x: Mindesthelligkeit, y: Stärke (0 = aus)

float SkyMapHeight(float2 xz, float lod)
{
    float2 uv = (xz + _Y2555_SkyMapParams.y) * _Y2555_SkyMapParams.x;
    return SAMPLE_TEXTURE2D_LOD(_Y2555_SkyMap, sampler_Y2555_SkyMap, uv, lod).r * _Y2555_SkyMapParams.w + _Y2555_SkyMapParams.z;
}

// Anteil des sichtbaren Himmels (0..1) am Punkt p, kosinusgewichtet über den Horizont in sechs Richtungen.
// n: Flächennormale – eine Wand zählt nur die Richtungen, in die sie blickt (den Rest erledigt das Umgebungslicht selbst).
float SkyVisibility(float3 p, float3 n)
{
    static const float radius[4] = { 5.0, 14.0, 38.0, 96.0 };
    static const float lods[4] = { 0.6, 2.0, 3.4, 4.8 };
    float lenH = length(n.xz);
    float2 nh = n.xz / max(lenH, 1e-4);
    float vis = 0.0, total = 0.0;
    for (int d = 0; d < 6; d++)
    {
        float maxS = 0.0;
        float a0 = d * 1.0471976;
        float2 dir0 = float2(cos(a0 + 0.3), sin(a0 + 0.3));
        float w = lerp(1.0, saturate(dot(dir0, nh) * 1.6 + 0.2), saturate(lenH * 1.3));
        for (int r = 0; r < 4; r++)
        {
            float a = (d + r * 0.37) * 1.0471976;
            float2 dir = float2(cos(a), sin(a));
            float h = SkyMapHeight(p.xz + dir * radius[r], lods[r]);
            float e = (h - p.y) / radius[r];
            maxS = max(maxS, e * rsqrt(1.0 + e * e));
        }
        vis += (1.0 - maxS * maxS) * w;
        total += w;
    }
    return vis / max(total, 1e-3);
}

#endif
