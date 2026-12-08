#ifndef Y2555_SIGN_SURFACE_INCLUDED
#define Y2555_SIGN_SURFACE_INCLUDED

#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);

CBUFFER_START(UnityPerMaterial)
float _Intensity;
float _DayPart;
float _Flicker;
CBUFFER_END

float _Y2555_NightLights;

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

// UV2: x = 1 leuchtet, 0 erloschen; y = Zufallswert des Schilds
void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv.xy);
    float alive = i.uv.z;
    float seed = i.uv.w;
    // Verschmutzung und abgeblätterte Stellen
    float4 n = SampleNoise(i.positionWS.xy * 0.31 + i.positionWS.z * 0.17 + seed * 7.0);
    float dirt = smoothstep(0.45, 0.85, n.r * 0.7 + n.a * 0.5);
    s.albedo = lerp(tex.rgb * 0.55, float3(0.12, 0.1, 0.08), dirt * 0.5);
    s.metallic = 0.0;
    s.smoothness = lerp(0.55, 0.15, dirt);
    float t = _Time.y;
    float flick = 1.0;
    // manche Schilder flackern oder fallen kurz aus
    float nervous = step(0.72, frac(seed * 13.7));
    flick -= nervous * _Flicker * step(0.86, frac(sin(floor(t * 11.0 + seed * 50.0) * 12.9898) * 43758.5453));
    flick *= 0.92 + 0.08 * sin(t * 50.0 + seed * 30.0);
    float night = _Y2555_NightLights;
    s.emission = tex.rgb * tex.a * alive * flick * _Intensity * lerp(_DayPart, 1.0, night) * (1.0 - dirt * 0.4);
}

#endif
