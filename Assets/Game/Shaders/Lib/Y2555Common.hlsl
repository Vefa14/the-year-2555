#ifndef Y2555_COMMON_INCLUDED
#define Y2555_COMMON_INCLUDED

// ---------------------------------------------------------------------------
// Gemeinsame Hilfsfunktionen: Hash, Rauschen, Triplanar.
// ---------------------------------------------------------------------------

float Hash11(float p)
{
    p = frac(p * 0.1031);
    p *= p + 33.33;
    p *= p + p;
    return frac(p);
}

float Hash21(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * 0.1031);
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.x + p3.y) * p3.z);
}

float2 Hash22(float2 p)
{
    float3 p3 = frac(float3(p.xyx) * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yzx + 33.33);
    return frac((p3.xx + p3.yz) * p3.zy);
}

float Hash31(float3 p3)
{
    p3 = frac(p3 * 0.1031);
    p3 += dot(p3, p3.zyx + 31.32);
    return frac((p3.x + p3.y) * p3.z);
}

float3 Hash33(float3 p3)
{
    p3 = frac(p3 * float3(0.1031, 0.1030, 0.0973));
    p3 += dot(p3, p3.yxz + 33.33);
    return frac((p3.xxy + p3.yxx) * p3.zyx);
}

float ValueNoise2(float2 p)
{
    float2 i = floor(p);
    float2 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float a = Hash21(i);
    float b = Hash21(i + float2(1, 0));
    float c = Hash21(i + float2(0, 1));
    float d = Hash21(i + float2(1, 1));
    return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
}

float ValueNoise3(float3 p)
{
    float3 i = floor(p);
    float3 f = frac(p);
    f = f * f * (3.0 - 2.0 * f);
    float n000 = Hash31(i);
    float n100 = Hash31(i + float3(1, 0, 0));
    float n010 = Hash31(i + float3(0, 1, 0));
    float n110 = Hash31(i + float3(1, 1, 0));
    float n001 = Hash31(i + float3(0, 0, 1));
    float n101 = Hash31(i + float3(1, 0, 1));
    float n011 = Hash31(i + float3(0, 1, 1));
    float n111 = Hash31(i + float3(1, 1, 1));
    return lerp(lerp(lerp(n000, n100, f.x), lerp(n010, n110, f.x), f.y),
                lerp(lerp(n001, n101, f.x), lerp(n011, n111, f.x), f.y), f.z);
}

float Fbm2(float2 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 4; i++)
    {
        s += a * ValueNoise2(p);
        p = p * 2.03 + 17.7;
        a *= 0.5;
    }
    return s;
}

float Fbm3(float3 p)
{
    float a = 0.5, s = 0.0;
    for (int i = 0; i < 3; i++)
    {
        s += a * ValueNoise3(p);
        p = p * 2.03 + 11.3;
        a *= 0.5;
    }
    return s;
}

// Globale, kachelbare Rauschtextur (R: fBm, G: Worley, B: feines Rauschen, A: grobe Flecken)
TEXTURE2D(_Y2555_NoiseTex);
SAMPLER(sampler_Y2555_NoiseTex);

float4 SampleNoise(float2 uv)
{
    return SAMPLE_TEXTURE2D(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, uv);
}

float4 SampleNoiseLod(float2 uv, float lod)
{
    return SAMPLE_TEXTURE2D_LOD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, uv, lod);
}

// Weiche Abtastung für stark vergrößerte Masken: vermeidet die Rautenmuster der bilinearen Filterung
float4 SampleNoiseSmooth(float2 uv)
{
    float2 t = uv * 512.0 + 0.5;
    float2 i = floor(t);
    float2 f = t - i;
    f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    return SAMPLE_TEXTURE2D(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, (i + f - 0.5) / 512.0);
}

float3 TriplanarWeights(float3 n, float sharp)
{
    float3 w = pow(abs(n), sharp);
    return w / max(w.x + w.y + w.z, 1e-4);
}

// Gewichte der drei Ebenen; Ebenen unter einem halben Prozent entfallen ganz (das Bild ändert sich nicht messbar,
// kantige Bauteile brauchen so eine Abtastung statt drei).
float3 TriplanarWeightsSparse(float3 n)
{
    float3 w = abs(n);
    w = w * w; w = w * w;
    w = max(w - 0.004, 0.0);
    return w / max(w.x + w.y + w.z, 1e-5);
}

float2 NoiseSmoothUV(float2 uv)
{
    float2 t = uv * 512.0 + 0.5;
    float2 i = floor(t);
    float2 f = t - i;
    f = f * f * f * (f * (f * 6.0 - 15.0) + 10.0);
    return (i + f - 0.5) / 512.0;
}

float4 TriplanarNoise(float3 p, float3 n, float scale)
{
    float3 w = TriplanarWeightsSparse(n);
    float3 q = p * scale;
    float3 dx = ddx(q), dy = ddy(q);
    float4 c = 0;
    UNITY_BRANCH if (w.x > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, q.zy, dx.zy, dy.zy) * w.x;
    UNITY_BRANCH if (w.y > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, q.xz, dx.xz, dy.xz) * w.y;
    UNITY_BRANCH if (w.z > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, q.xy, dx.xy, dy.xy) * w.z;
    return c;
}

float4 TriplanarNoiseSmooth(float3 p, float3 n, float scale)
{
    float3 w = TriplanarWeightsSparse(n);
    float3 q = p * scale;
    float3 dx = ddx(q), dy = ddy(q);
    float4 c = 0;
    UNITY_BRANCH if (w.x > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, NoiseSmoothUV(q.zy), dx.zy, dy.zy) * w.x;
    UNITY_BRANCH if (w.y > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, NoiseSmoothUV(q.xz), dx.xz, dy.xz) * w.y;
    UNITY_BRANCH if (w.z > 0.0) c += SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, NoiseSmoothUV(q.xy), dx.xy, dy.xy) * w.z;
    return c;
}

#define Y2555_TRIPLANAR(tex, smp, p, n, scale, outv) \
{ \
    float3 _w = TriplanarWeights(n, 6.0); \
    outv = SAMPLE_TEXTURE2D(tex, smp, (p).zy * (scale)) * _w.x \
         + SAMPLE_TEXTURE2D(tex, smp, (p).xz * (scale)) * _w.y \
         + SAMPLE_TEXTURE2D(tex, smp, (p).xy * (scale)) * _w.z; \
}

// Normale aus Höhenfeld-Ableitungen (für prozedurale Details ohne Normalmap)
float3 PerturbNormal(float3 n, float3 posWS, float height, float strength)
{
    float3 dpx = ddx(posWS);
    float3 dpy = ddy(posWS);
    float dhx = ddx(height);
    float dhy = ddy(height);
    float3 r1 = cross(dpy, n);
    float3 r2 = cross(n, dpx);
    float det = dot(dpx, r1);
    float3 grad = sign(det) * (dhx * r1 + dhy * r2);
    return normalize(abs(det) * n - strength * grad);
}

float InterleavedGradientNoiseY(float2 pixel)
{
    return frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715))));
}

#endif
