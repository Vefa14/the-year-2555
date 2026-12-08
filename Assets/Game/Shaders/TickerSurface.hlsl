#ifndef Y2555_TICKER_SURFACE_INCLUDED
#define Y2555_TICKER_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
float _Intensity;
float _DayPart;
float _Flicker;
float _Scroll;
float _Dots;
CBUFFER_END

float _Y2555_NightLights;

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

// UV0: x läuft über die Breite der Wand (in Schriftzuglängen), y über die Höhe. Eckenfarbe = Kachelrechteck im Schilder-Atlas.
// UV2: x = 1 leuchtet, y = Zufallswert der Wand.
void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float4 rect = i.color;
    float alive = i.uv.z, seed = i.uv.w;
    float t = _Time.y;
    float2 local = i.uv.xy;
    // Leuchtpunktraster: Farbe wird je Punkt abgetastet, zwischen den Punkten bleibt es dunkel
    float aspect = rect.z / max(rect.w, 1e-4) * 0.25;
    float2 grid = float2(_Dots * 4.0, _Dots);
    float2 cell = floor(local * grid) + 0.5;
    float2 q = cell / grid;
    float u = frac(q.x + t * _Scroll * (0.7 + 0.6 * frac(seed * 7.3)));
    float2 tuv = rect.xy + float2(u, q.y) * rect.zw;
    float4 tex = SAMPLE_TEXTURE2D_LOD(_MainTex, sampler_MainTex, tuv, 0);
    float2 d = frac(local * grid) - 0.5;
    float dotMask = smoothstep(0.48, 0.3, length(d));
    // tote Felder und flackernde Spalten
    float block = Hash21(floor(local * float2(8.0, 2.0)) + seed * 31.0);
    float dead = step(0.93, block);
    float glitch = step(0.985, Hash21(float2(floor(local.y * 6.0), floor(t * 9.0) + seed * 50.0)));
    float lit = alive * (1.0 - dead) * (1.0 - glitch * 0.7) * (0.9 + 0.1 * sin(t * 47.0 + seed * 30.0));
    float night = _Y2555_NightLights;
    s.albedo = float3(0.02, 0.02, 0.025) + tex.rgb * 0.05 * dotMask;
    s.metallic = 0.0;
    s.smoothness = 0.35;
    s.emission = tex.rgb * tex.a * dotMask * lit * _Intensity * lerp(_DayPart, 1.0, night);
}

#endif
