#ifndef Y2555_FACADE_SURFACE_INCLUDED
#define Y2555_FACADE_SURFACE_INCLUDED

// Fassaden der Türme. UV0 = Meter entlang der Wand / Höhe, UV2 = (Zufallswert, Gebäudehöhe).
// Die Fenster haben Tiefe: Laibung, Rahmen, Glas mit Spiegelung, dahinter Räume (Innenraum-Abbildung ohne Geometrie).
// Wand aus einem echten Textursatz, Laufspuren unter den Brüstungen, Efeu aus gescannten Blättern.
#include "Lib/Y2555LitCore.hlsl"

TEXTURE2D(_WallTex); SAMPLER(sampler_WallTex);
TEXTURE2D(_WallNormal);
TEXTURE2D(_WallMask);
TEXTURE2D(_LeakTex); SAMPLER(sampler_LeakTex);
TEXTURE2D(_IvyTex); SAMPLER(sampler_IvyTex);
TEXTURE2D(_IvyNormal);

CBUFFER_START(UnityPerMaterial)
float4 _WallColor;
float4 _WallColor2;
float4 _GlassColor;
float4 _MossColor;
float4 _MossColor2;
float4 _LitColorA;
float4 _LitColorB;
float4 _NeonColor;
float4 _WallMean;
float4 _FrameColor;
float _FloorHeight;
float _BayWidth;
float _Growth;
float _Broken;
float _Lit;
float _Neon;
float _Style;
float _WallTile;
float _WallTint;
CBUFFER_END

float _Y2555_NightLights;   // 0 Tag .. 1 Nacht

void Y2555_Vertex(inout Attributes v, inout float3 positionWS) { }

// Raum hinter einem Fenster: p = Ort im Fensterfeld (0..1), r = Sichtstrahl in Raumkoordinaten (z < 0 nach innen).
// Liefert die Farbe der getroffenen Fläche (ohne Licht) und wie tief der Blick reicht.
float3 Room(float2 p, float3 r, float2 id, float seed, out float depth)
{
    float h0 = Hash21(id * 1.31 + seed * 17.0), h1 = Hash21(id * 2.17 + seed * 5.0 + 3.0), h2 = Hash21(id * 0.73 + seed * 29.0 + 7.0);
    float tx = ((r.x > 0.0 ? 1.0 : 0.0) - p.x) / (abs(r.x) < 1e-4 ? 1e-4 : r.x);
    float ty = ((r.y > 0.0 ? 1.0 : 0.0) - p.y) / (abs(r.y) < 1e-4 ? 1e-4 : r.y);
    float tz = -1.0 / min(r.z, -1e-4);
    float t = min(tx, min(ty, tz));
    float3 hit = float3(p, 0.0) + r * t;
    depth = saturate(-hit.z);
    // Farben des Raums: Wandton je Raum, dunkler Boden, helle Decke
    float3 wallTone = lerp(float3(0.62, 0.6, 0.55), float3(0.45, 0.52, 0.56), h0);
    wallTone = lerp(wallTone, float3(0.66, 0.5, 0.4), step(0.7, h1));
    float3 col;
    if (t == tz)
    {
        // Rückwand mit Tür, Regal oder Bild
        col = wallTone;
        float door = step(abs(hit.x - (0.25 + 0.5 * h2)), 0.09) * step(hit.y, 0.68);
        col = lerp(col, wallTone * 0.42, door);
        float shelf = step(abs(hit.x - (0.75 - 0.5 * h2)), 0.14) * step(abs(hit.y - 0.42), 0.26) * step(0.5, h0);
        col = lerp(col, wallTone * (0.5 + 0.3 * step(0.5, frac(hit.y * 9.0))), shelf);
        float pic = step(abs(hit.x - 0.5), 0.08) * step(abs(hit.y - 0.62), 0.07) * step(h0, 0.5);
        col = lerp(col, float3(0.3, 0.26, 0.2) + h1 * 0.2, pic);
    }
    else if (t == ty)
    {
        col = r.y > 0.0 ? float3(0.78, 0.78, 0.76) : lerp(float3(0.2, 0.16, 0.12), float3(0.26, 0.27, 0.3), h1);
        // Leuchte an der Decke
        if (r.y > 0.0) col += float3(0.6, 0.6, 0.55) * smoothstep(0.12, 0.02, length(float2(hit.x - 0.5, (-hit.z - 0.45) * 0.7)));
    }
    else col = wallTone * 0.86;
    // Ecken dunkler
    float corner = min(min(hit.x, 1.0 - hit.x), min(hit.y, 1.0 - hit.y));
    col *= 0.62 + 0.38 * smoothstep(0.0, 0.18, corner + (1.0 - depth) * 0.2);
    return col;
}

void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s)
{
    float2 uv = i.uv.xy;
    float seed = i.uv.z;
    float bHeight = max(i.uv.w, 1.0);
    float3 N = s.normalWS;
    float ao = i.color.g;

    float r0 = Hash11(seed * 91.7 + 0.13);
    float r1 = Hash11(seed * 37.3 + 4.1);
    float r2 = Hash11(seed * 13.9 + 7.7);
    float style = floor(frac(seed * 7.31 + _Style) * 4.0);

    float fh = _FloorHeight * (0.92 + 0.3 * r0);
    float bw = _BayWidth * (0.8 + 0.7 * r1);
    float2 cuv = float2(uv.x / bw, uv.y / fh);
    float2 id = floor(cuv);
    float2 f = frac(cuv);
    float2 fw = fwidth(cuv) + 1e-4;
    float lodFade = saturate(1.0 - max(fw.x, fw.y) * 0.9);
    float nearFade = saturate(1.0 - max(fw.x, fw.y) * 4.0);
    // Entfernung in Metern: Räume hinter den Fenstern, Scherben und feine Körnung gibt es nur, solange man sie erkennen kann.
    // (Die Maße oben hängen an der Bildauflösung – in 4K reichten Innenräume sonst über einen Kilometer weit.)
    float camDist = distance(i.positionWS, _WorldSpaceCameraPos);
    nearFade *= saturate((260.0 - camDist) / 110.0);
    float fine = saturate((420.0 - camDist) / 140.0);

    // Fensteröffnung je Stil: (links, unten, rechts, oben)
    float4 rect = float4(0.16, 0.30, 0.84, 0.88);
    float2 panes = float2(2.0, 1.0);
    if (style > 0.5) { rect = float4(0.03, 0.36, 0.97, 0.90); panes = float2(3.0, 1.0); }     // Fensterbänder
    if (style > 1.5) { rect = float4(0.035, 0.05, 0.965, 0.965); panes = float2(2.0, 2.0); }  // Vorhangfassade
    if (style > 2.5) { rect = float4(0.30, 0.04, 0.70, 0.96); panes = float2(1.0, 3.0); }     // schmale Schlitze

    float techFloor = step(0.93, Hash21(float2(id.y, seed * 50.0)));
    float ground = step(uv.y, fh * 0.15);
    float hasWin = (1.0 - techFloor) * (1.0 - ground);

    // Blickrichtung im Bezug der Wand (T entlang, B nach oben, N nach außen); z < 0 zeigt ins Gebäude
    float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
    float3 T = cross(N, float3(0.0, 1.0, 0.0));
    T = T * rsqrt(max(dot(T, T), 1e-5));
    float3 d = float3(dot(-V, T), -V.y, dot(-V, N));
    float invZ = 1.0 / max(-d.z, 0.12);
    float2 shift = d.xy * invZ;                          // seitlicher Versatz je Meter Tiefe

    // Laibung: das Glas liegt zurückgesetzt; wo der Blick die Laibung trifft, sieht man deren Seitenfläche
    const float recess = 0.16;
    float2 fr = f + shift * recess / float2(bw, fh) * nearFade;
    float2 dlo = (f - rect.xy) / fw, dhi = (rect.zw - f) / fw;
    float winS = saturate(min(min(dlo.x, dhi.x), min(dlo.y, dhi.y)) * 0.7 + 0.5) * hasWin;
    float2 rlo = (fr - rect.xy) / fw, rhi = (rect.zw - fr) / fw;
    float winR = saturate(min(min(rlo.x, rhi.x), min(rlo.y, rhi.y)) * 0.7 + 0.5);
    float glass = winS * winR;
    float reveal = winS * (1.0 - winR);

    // Rahmen und Sprossen auf der Glasebene (in Metern gemessen)
    float2 q = (fr - rect.xy) / (rect.zw - rect.xy);                 // 0..1 im Fenster
    float2 sizeM = (rect.zw - rect.xy) * float2(bw, fh);
    float2 edgeM = min(q, 1.0 - q) * sizeM;
    float frame = 1.0 - smoothstep(0.05, 0.075, min(edgeM.x, edgeM.y));
    float2 pq = frac(q * panes);
    float2 paneM = min(pq, 1.0 - pq) * sizeM / panes;
    float mullion = 1.0 - smoothstep(0.022, 0.04, min(paneM.x, paneM.y));
    frame = saturate(max(frame, mullion)) * glass * nearFade;

    float4 macro = SampleNoise(uv * 0.011 + seed * 3.0);
    float2 duv = uv * 0.21 + seed;
    float2 ddxUV = ddx(uv), ddyUV = ddy(uv);
    float4 detail = float4(0.5, 0.5, 0.5, 0.5);
    UNITY_BRANCH if (fine > 0.0)
        detail = lerp(detail, SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, duv, ddxUV * 0.21, ddyUV * 0.21), fine);

    // ---------------------------------------------------------------- Wand
    float2 wuv = uv / max(_WallTile, 0.1) + seed * 3.7;
    float4 wtex = SAMPLE_TEXTURE2D(_WallTex, sampler_WallTex, wuv);
    float4 wmask = SAMPLE_TEXTURE2D(_WallMask, sampler_WallTex, wuv);
    float3 wn = UnpackNormalScale(SAMPLE_TEXTURE2D(_WallNormal, sampler_WallTex, wuv), 1.0);
    float3 wallBase = lerp(_WallColor.rgb, _WallColor2.rgb, r2);
    float3 wall = wtex.rgb * lerp(float3(1, 1, 1), wallBase / max(_WallMean.rgb, 0.03), _WallTint);
    wall *= 0.82 + 0.36 * macro.r;
    // Brüstungsfelder zwischen den Geschossen leicht abgesetzt
    float spandrel = step(f.y, rect.y - 0.02) * step(rect.x, f.x) * step(f.x, rect.z) * hasWin;
    wall *= 1.0 - spandrel * 0.14 * step(0.5, r1);
    // Geschossbänder und Lisenen
    float ledge = smoothstep(0.06, 0.0, f.y) + smoothstep(0.95, 1.0, f.y) * 0.5;
    float pil = smoothstep(0.05, 0.0, f.x) + smoothstep(0.95, 1.0, f.x);
    wall *= 1.0 - saturate(ledge * 0.26 + pil * 0.1) * lodFade;
    // Laufspuren: unter jeder Fensterbank und jedem Geschossband rinnt Schmutz herab
    float below = rect.y - f.y;                                    // Abstand unter der Fensterbank (in Geschosshöhen)
    float2 luv = float2(uv.x / 5.5 + id.y * 0.37 + seed * 9.0, 1.0 - saturate(below / max(rect.y, 0.05)) * 0.92 - 0.04);
    float leak = SAMPLE_TEXTURE2D(_LeakTex, sampler_LeakTex, luv).a * step(0.0, below) * step(rect.x - 0.04, f.x) * step(f.x, rect.z + 0.04) * hasWin;
    float streak = 0.5;
    UNITY_BRANCH if (fine > 0.0)
        streak = lerp(streak, SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, float2(uv.x * 0.37, uv.y * 0.022) + seed * 9.0, ddxUV * float2(0.37, 0.022), ddyUV * float2(0.37, 0.022)).r, fine);
    float drip = saturate(leak * 0.9 + smoothstep(0.5, 0.92, streak) * 0.45);
    wall = lerp(wall, wall * float3(0.4, 0.36, 0.3), drip * 0.7);
    // Sockel dunkler und feuchter
    float baseDark = exp(-uv.y / 9.0);
    wall *= 1.0 - baseDark * 0.35;
    float wallSmooth = wmask.a * (1.0 - drip * 0.3);
    float wallAO = wmask.g;
    // Laibungsfläche: dieselbe Wand, verschattet
    wall = lerp(wall, wall * 0.42, reveal);

    // ---------------------------------------------------------------- Glas und Raum
    float cellRnd = Hash21(id + seed * 77.0);
    float cellRnd2 = Hash21(id * 1.7 + seed * 31.0 + 5.0);
    float night = _Y2555_NightLights;
    float litRnd = Hash21(id * 3.1 + seed * 19.0);
    // ganze Geschosse sind dunkel oder hell (Büroetagen), dazwischen einzelne Wohnungen
    float floorRnd = Hash21(float2(id.y * 0.613, seed * 41.0));
    float floorLit = lerp(0.25, 2.1, floorRnd * floorRnd);
    float litOn = step(litRnd, _Lit * (0.25 + 0.75 * night) * (0.4 + 1.6 * macro.a) * floorLit);
    // Lichtfarbe je Fenster: meist warmweiß, dazu kaltweiße Röhren, bläuliches Bildschirmflimmern, vereinzelt Farbe
    float tone = Hash21(id * 2.9 + seed * 53.0 + 11.0);
    float3 litCol = _LitColorA.rgb;
    litCol = lerp(litCol, _LitColorA.rgb * float3(0.86, 1.0, 1.25), step(0.42, tone));
    litCol = lerp(litCol, _LitColorB.rgb, step(0.7, tone));
    litCol = lerp(litCol, float3(2.2, 0.5, 1.6), step(0.93, tone));
    litCol = lerp(litCol, float3(0.6, 2.0, 0.9), step(0.975, tone));
    float screen = step(0.7, tone) * step(tone, 0.8);
    // Helligkeit streut stark: Leselampe bis Flutlicht
    float bright = Hash21(id * 4.3 + seed * 7.0 + 2.0);
    litCol *= lerp(0.28, 1.25, bright * bright) * (1.0 + screen * 0.25 * sin(_Time.y * (5.0 + bright * 9.0) + tone * 60.0));

    float broken = step(cellRnd, _Broken * (0.6 + 0.8 * macro.g));
    // Scherbenrand eingeschlagener Scheiben: nur bei zerbrochenen Fenstern und nur aus der Nähe gezackt
    float shard = 0.5;
    float2 ddxQ = ddx(q), ddyQ = ddy(q);
    UNITY_BRANCH if (broken > 0.5 && fine > 0.0)
        shard = lerp(shard, SAMPLE_TEXTURE2D_GRAD(_Y2555_NoiseTex, sampler_Y2555_NoiseTex, q * 0.9 + id * 0.37, ddxQ * 0.9, ddyQ * 0.9).g, fine);
    float hole = broken * smoothstep(0.25, 0.45, shard + (1.0 - 2.0 * abs(q.y - 0.55)) * 0.35);

    // Jalousie von oben, je Fenster verschieden weit herabgelassen
    float blindLen = step(0.5, cellRnd2) * (0.15 + 0.6 * cellRnd);
    float blind = step(1.0 - blindLen, q.y) * (1.0 - hole);
    float slat = 0.75 + 0.25 * step(0.5, frac(q.y * sizeM.y * 14.0));

    float3 interior = float3(0, 0, 0);
    float depth = 0.0;
    UNITY_BRANCH if (glass > 0.01 && nearFade > 0.02)
    {
        float3 r = float3(d.x / bw, d.y / fh, d.z / 4.6);
        interior = Room(fr, r, id, seed, depth);
    }
    else interior = float3(0.3, 0.3, 0.3);
    // Licht im Raum: nachts aus den eigenen Lampen, am Tag durch das Fenster hereinfallend
    float3 sky = SampleSH(N) + _MainLightColor.rgb * saturate(dot(N, _MainLightPosition.xyz)) * 0.25;
    float3 roomLight = sky * (0.55 * exp(-depth * 2.2)) + litCol * litOn * (0.9 - depth * 0.35);
    float flick = 0.85 + 0.15 * sin(_Time.y * (2.0 + cellRnd * 9.0) + cellRnd2 * 30.0);
    flick *= step(0.04, frac(_Time.y * 0.37 + cellRnd * 13.0)) * 0.3 + 0.7;
    // aus der Ferne: oben hell von der Deckenlampe, unten dunkle Umrisse von Möbeln und Menschen
    float column = Hash21(float2(floor(q.x * 5.0) + id.x * 7.0, id.y + seed * 3.0));
    float sil = step(q.y, 0.18 + 0.34 * column * step(0.45, column)) * step(0.3, bright);
    float3 farLight = litCol * litOn * lerp(0.5, 1.0, smoothstep(0.1, 0.95, q.y)) * (1.0 - sil * 0.72);
    roomLight = lerp(sky * 0.25 + farLight * 0.8, roomLight, nearFade) * lerp(1.0, flick, litOn);
    float3 blindCol = float3(0.62, 0.6, 0.55) * slat;
    float3 through = lerp(interior * roomLight, blindCol * (sky * 0.35 + litCol * litOn * 0.55), blind);
    float dust = saturate(macro.b * 1.1 - 0.25);
    through *= 1.0 - dust * 0.5;
    through = lerp(through, interior * roomLight * 0.5, hole);

    // ---------------------------------------------------------------- zusammensetzen
    float3 frameCol = _FrameColor.rgb * (0.8 + 0.4 * detail.b);
    float3 albedo = wall;
    float metallic = wmask.r * (1.0 - glass);
    float smooth = wallSmooth;
    float3 glassAlb = lerp(_GlassColor.rgb * 0.5, float3(0.2, 0.19, 0.17), dust * 0.6);
    albedo = lerp(albedo, glassAlb, glass);
    smooth = lerp(smooth, lerp(0.94, 0.3, dust * 0.8), glass * (1.0 - hole));
    smooth = lerp(smooth, 0.1, hole * glass);
    albedo = lerp(albedo, frameCol, frame);
    metallic = lerp(metallic, 0.7, frame);
    smooth = lerp(smooth, 0.45, frame);
    float3 emission = through * glass * (1.0 - frame);

    // Neonbänder entlang einzelner Geschosse
    float neonFloor = step(1.0 - _Neon * 0.35, Hash21(float2(id.y * 0.37, seed * 23.0)));
    float neonLine = smoothstep(0.075, 0.03, abs(f.y - 0.05)) * neonFloor * (1.0 - winS);
    float neonFlick = 0.8 + 0.2 * step(0.1, frac(_Time.y * 1.3 + id.y * 0.17 + seed * 5.0));
    emission += _NeonColor.rgb * neonLine * neonFlick * _Neon * (0.35 + 0.65 * night);
    albedo = lerp(albedo, float3(0.02, 0.02, 0.02), neonLine * _Neon);

    // ---------------------------------------------------------------- Efeu
    float topDist = bHeight - uv.y;
    float hang = SampleNoise(float2(uv.x * 0.055 + seed * 3.0, uv.y * 0.006)).r;
    float hang2 = SampleNoise(float2(uv.x * 0.19 + seed, uv.y * 0.021)).g;
    float climb = exp(-uv.y / (10.0 + 46.0 * r1)) * 1.25;
    float drape = exp(-topDist / (9.0 + 60.0 * r2 * hang)) * 1.3;
    float gField = ((climb + drape) * (0.15 + 1.5 * hang) + (hang2 - 0.5) * 0.6 + i.color.a * 1.4 + (macro.a - 0.5) * 0.5) * _Growth - 0.74;
    float3 nTS = float3(wn.xy * (1.0 - glass), 1.0);
    float ivy = 0.0;
    float2 iuv = uv / 3.4 + seed * 1.9;
    float2 idx = ddx(uv / 3.4), idy = ddy(uv / 3.4);
    UNITY_BRANCH if (gField > -0.25)
    {
        float4 itex = SAMPLE_TEXTURE2D_GRAD(_IvyTex, sampler_IvyTex, iuv, idx, idy);
        float3 inrm = UnpackNormalScale(SAMPLE_TEXTURE2D_GRAD(_IvyNormal, sampler_IvyTex, iuv, idx, idy), 1.2);
        // die Blätter selbst bestimmen den Rand: wo der Bewuchs ausläuft, bleiben einzelne Ranken stehen
        ivy = smoothstep(0.0, 0.12, gField + (itex.a - 0.55) * 0.5);
        float shadow = smoothstep(-0.2, 0.0, gField + (itex.a - 0.55) * 0.5) * (1.0 - ivy);
        albedo *= 1.0 - shadow * 0.45;
        float3 leaf = itex.rgb * _MossColor.rgb * (0.75 + 0.5 * hang2);
        albedo = lerp(albedo, leaf, ivy);
        nTS = lerp(nTS, inrm, ivy);
        emission *= 1.0 - ivy;
        metallic *= 1.0 - ivy;
        smooth = lerp(smooth, 0.28, ivy);
    }

    // Nässe
    float wet = _Y2555_Weather.w;
    smooth = lerp(smooth, max(smooth, 0.7), wet * (1.0 - ivy) * (1.0 - glass));
    albedo *= 1.0 - wet * 0.18 * (1.0 - glass);

    // Relief: Wandtextur, Fensterbank, Rahmen
    float3 Bv = float3(0.0, 1.0, 0.0);
    float3 n = normalize(T * nTS.x * lodFade + Bv * nTS.y * lodFade + N);
    float h = ledge * 0.35 * lodFade - frame * 0.5 + detail.b * 0.06;
    s.normalWS = PerturbNormal(n, i.positionWS, h, 0.04 * lodFade + 0.006);

    s.albedo = albedo;
    s.metallic = metallic;
    s.smoothness = saturate(smooth);
    s.occlusion = saturate(ao * lerp(1.0, wallAO, 1.0 - glass) * (1.0 - ivy * 0.2));
    s.emission = emission;
}

#endif
