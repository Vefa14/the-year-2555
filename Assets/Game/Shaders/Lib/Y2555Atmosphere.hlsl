#ifndef Y2555_ATMOSPHERE_INCLUDED
#define Y2555_ATMOSPHERE_INCLUDED

// ---------------------------------------------------------------------------
// Gemeinsame Atmosphäre für Himmel, Nebel-Pass und transparente Shader.
// Alle Werte werden von Y2555.World.Atmosphere gesetzt.
// ---------------------------------------------------------------------------

float4 _Y2555_SunDir;          // xyz: Richtung zur Sonne, w: Tagfaktor 0..1
float4 _Y2555_MoonDir;         // xyz: Richtung zum Mond, w: Nachtfaktor 0..1
float4 _Y2555_SunColor;        // rgb: Sonnenfarbe (HDR)
float4 _Y2555_SkyZenith;       // rgb
float4 _Y2555_SkyHorizon;      // rgb
float4 _Y2555_SkyGround;       // rgb
float4 _Y2555_FogColor;        // rgb: Umgebungsanteil des Nebels
float4 _Y2555_FogSunColor;     // rgb: Sonnenstreuung im Nebel
float4 _Y2555_FogParams;       // x: Dichte, y: Höhenabfall, z: Basishöhe, w: max. Deckung
float4 _Y2555_FogParams2;      // x: Mie g, y: Schachtstärke, z: Bodennebel-Dichte, w: Bodennebel-Höhe
float4 _Y2555_ZoneTint;        // rgb: Zonen-Tönung des Nebels, a: Stärke
float4 _Y2555_Weather;         // x: Regen, y: Sandsturm, z: Bewölkung, w: Nässe
float4 _Y2555_WindDir;         // xy: Richtung, z: Stärke, w: Zeit

float PhaseHG(float cosTheta, float g)
{
    float g2 = g * g;
    return (1.0 - g2) / (4.0 * 3.14159265 * pow(max(1.0 + g2 - 2.0 * g * cosTheta, 1e-4), 1.5));
}

// Dichte des Höhennebels an einer Weltposition
float FogDensityAt(float y)
{
    float d = _Y2555_FogParams.x * exp(-_Y2555_FogParams.y * max(y - _Y2555_FogParams.z, -40.0));
    // Bodennebelschicht
    d += _Y2555_FogParams2.z * saturate(1.0 - (y - _Y2555_FogParams.z) / max(_Y2555_FogParams2.w, 0.01));
    return d;
}

// Analytisches Integral des exponentiellen Höhennebels entlang eines Strahls
float FogOpticalDepth(float3 camPos, float3 dir, float dist)
{
    float k = _Y2555_FogParams.y;
    float h0 = camPos.y - _Y2555_FogParams.z;
    float dy = dir.y * dist;
    float kdy = k * dy;
    float f = abs(kdy) > 1e-3 ? (1.0 - exp(-kdy)) / kdy : 1.0 - 0.5 * kdy;
    float od = _Y2555_FogParams.x * exp(-k * max(h0, -40.0)) * f * dist;
    return max(od, 0.0);
}

float3 FogInscatterColor(float3 dir)
{
    float cosT = dot(dir, _Y2555_SunDir.xyz);
    float g = _Y2555_FogParams2.x;
    float sunAmount = saturate(PhaseHG(cosT, g) * 2.2 + pow(saturate(cosT), 6.0) * 0.35);
    float3 c = _Y2555_FogColor.rgb + _Y2555_FogSunColor.rgb * sunAmount;
    c = lerp(c, c * _Y2555_ZoneTint.rgb * 2.0, _Y2555_ZoneTint.a);
    return c;
}

// Einfache Variante für transparente Shader (ohne Schattenmarsch)
float3 ApplyAtmosphereSimple(float3 color, float3 posWS, float3 camPos)
{
    float3 ray = posWS - camPos;
    float dist = length(ray);
    float3 dir = ray / max(dist, 1e-4);
    float od = FogOpticalDepth(camPos, dir, dist);
    float t = max(exp(-od), 1.0 - _Y2555_FogParams.w);
    return color * t + FogInscatterColor(dir) * (1.0 - t);
}

float AtmosphereTransmittance(float3 posWS, float3 camPos)
{
    float3 ray = posWS - camPos;
    float dist = length(ray);
    float3 dir = ray / max(dist, 1e-4);
    return max(exp(-FogOpticalDepth(camPos, dir, dist)), 1.0 - _Y2555_FogParams.w);
}

#endif
