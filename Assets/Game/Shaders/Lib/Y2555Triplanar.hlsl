#ifndef Y2555_TRIPLANAR_INCLUDED
#define Y2555_TRIPLANAR_INCLUDED

// Triplanare Abtastung echter Textursätze. Ebenen ohne Gewicht werden übersprungen (dynamische Verzweigung
// mit vorab berechneten Gradienten) – bei kantigen Bauteilen kostet das meist nur eine Abtastung je Textur.

struct TriUV
{
    float2 x, y, z;
    float2 dxX, dyX, dxY, dyY, dxZ, dyZ;
    float3 w;
};

TriUV TriSetup(float3 p, float3 n, float tile)
{
    TriUV t;
    float inv = 1.0 / max(tile, 0.001);
    t.x = p.zy * inv;
    t.y = p.xz * inv;
    t.z = p.xy * inv;
    t.dxX = ddx(t.x); t.dyX = ddy(t.x);
    t.dxY = ddx(t.y); t.dyY = ddy(t.y);
    t.dxZ = ddx(t.z); t.dyZ = ddy(t.z);
    float3 w = abs(n);
    w = w * w; w = w * w; w = w * w;
    w = max(w - 0.004, 0.0);
    t.w = w / max(w.x + w.y + w.z, 1e-5);
    return t;
}

float4 TriSample(TEXTURE2D_PARAM(tex, smp), TriUV t)
{
    float4 c = 0;
    UNITY_BRANCH if (t.w.x > 0.0) c += SAMPLE_TEXTURE2D_GRAD(tex, smp, t.x, t.dxX, t.dyX) * t.w.x;
    UNITY_BRANCH if (t.w.y > 0.0) c += SAMPLE_TEXTURE2D_GRAD(tex, smp, t.y, t.dxY, t.dyY) * t.w.y;
    UNITY_BRANCH if (t.w.z > 0.0) c += SAMPLE_TEXTURE2D_GRAD(tex, smp, t.z, t.dxZ, t.dyZ) * t.w.z;
    return c;
}

// Normale im Raum von n (Welt- oder Objektraum), "Whiteout"-Mischung
float3 TriNormal(TEXTURE2D_PARAM(tex, smp), TriUV t, float3 n, float strength)
{
    float3 r = 0;
    UNITY_BRANCH if (t.w.x > 0.0)
    {
        float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, smp, t.x, t.dxX, t.dyX), strength);
        r += float3(abs(tn.z) * n.x, tn.y + n.y, tn.x + n.z) * t.w.x;
    }
    UNITY_BRANCH if (t.w.y > 0.0)
    {
        float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, smp, t.y, t.dxY, t.dyY), strength);
        r += float3(tn.x + n.x, abs(tn.z) * n.y, tn.y + n.z) * t.w.y;
    }
    UNITY_BRANCH if (t.w.z > 0.0)
    {
        float3 tn = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(tex, smp, t.z, t.dxZ, t.dyZ), strength);
        r += float3(tn.x + n.x, tn.y + n.y, abs(tn.z) * n.z) * t.w.z;
    }
    return normalize(r);
}

// Eine einzelne Ebene (für Flächen mit bekannter Ausrichtung, z. B. Böden)
float3 PlanarNormalY(float4 packed, float3 n, float strength)
{
    float3 tn = UnpackNormalScale(packed, strength);
    return normalize(float3(tn.x + n.x, abs(tn.z) * n.y, tn.y + n.z));
}

#endif
