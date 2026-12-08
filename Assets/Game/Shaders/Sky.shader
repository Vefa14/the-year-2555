Shader "Y2555/Sky"
{
    Properties
    {
        _RingNormal ("Ring-Normale", Vector) = (0.35, 0.55, -0.75, 0)
        _RingWidth ("Ring-Breite", Float) = 0.06
        _RingBrightness ("Ring-Helligkeit", Float) = 1.0
        _StarDensity ("Sterne", Float) = 1.0
        _CloudScale ("Wolken-Maßstab", Float) = 0.35
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" "RenderPipeline" = "UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            Name "Sky"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            float _Y2555_SkyNoDisc;

            CBUFFER_START(UnityPerMaterial)
            float4 _RingNormal;
            float _RingWidth;
            float _RingBrightness;
            float _StarDensity;
            float _CloudScale;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir : TEXCOORD0;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.dir = v.positionOS.xyz;
                return o;
            }

            float Stars(float3 d, float density)
            {
                // Zellbasiertes Sternfeld auf der Kugel
                float3 p = d * 160.0;
                float3 ip = floor(p);
                float3 fp = frac(p) - 0.5;
                float3 h = Hash33(ip);
                float3 off = (h - 0.5) * 0.7;
                float dist = length(fp - off);
                float size = 0.035 + 0.06 * h.x * h.x;
                float s = smoothstep(size, 0.0, dist);
                float keep = step(1.0 - 0.09 * density, h.y);
                float tw = 0.75 + 0.25 * sin(_Time.y * (1.5 + h.z * 4.0) + h.x * 40.0);
                return s * keep * tw * (0.5 + 2.5 * h.z * h.z);
            }

            // Trümmerband der alten Orbitalstation
            float3 DebrisRing(float3 d, float3 sunDir, float dayFactor, out float alpha)
            {
                float3 n = normalize(_RingNormal.xyz);
                float lat = asin(clamp(dot(d, n), -1.0, 1.0));
                float3 t = normalize(cross(n, float3(0.0, 1.0, 0.0)));
                float3 b = cross(n, t);
                float lon = atan2(dot(d, b), dot(d, t));

                float w = _RingWidth;
                float band = exp(-(lat * lat) / (w * w));
                float core = exp(-(lat * lat) / (w * w * 0.08));

                // Das Band ist zerbrochen: Bögen und Lücken entlang der Länge
                float brk = ValueNoise2(float2(lon * 3.0, 3.7));
                float brk2 = ValueNoise2(float2(lon * 11.0, 9.1));
                float arcs = smoothstep(0.28, 0.62, brk) * (0.55 + 0.45 * brk2);

                // Staubschleier
                float dust = Fbm2(float2(lon * 26.0, lat * 90.0)) * band * arcs;

                // Einzelne Bruchstücke: funkelnde Punkte in Zellen
                float2 cuv = float2(lon * 150.0, lat * 420.0);
                float2 ci = floor(cuv);
                float2 cf = frac(cuv) - 0.5;
                float2 ch = Hash22(ci);
                float chunk = smoothstep(0.42 * ch.x, 0.0, length(cf - (ch - 0.5) * 0.6));
                chunk *= step(0.72, Hash21(ci + 7.3));
                float glint = 0.6 + 0.4 * sin(_Time.y * (0.6 + ch.y * 2.0) + ch.x * 30.0);
                chunk *= band * arcs * glint;

                // Große Trümmer: wenige langgestreckte Wrackteile
                float2 buv = float2(lon * 9.0, lat * 46.0);
                float2 bi = floor(buv);
                float2 bf = frac(buv) - 0.5;
                float2 bh = Hash22(bi + 3.1);
                float2 bo = (bh - 0.5) * float2(0.6, 0.5);
                float2 bd = (bf - bo) * float2(1.0, 2.6 + bh.x * 3.0);
                float ang = bh.y * 6.283;
                float2 rd = float2(bd.x * cos(ang) - bd.y * sin(ang), bd.x * sin(ang) + bd.y * cos(ang));
                float big = smoothstep(0.16, 0.10, max(abs(rd.x) * 0.6, abs(rd.y)));
                big *= step(0.55, Hash21(bi + 1.7)) * step(abs(bi.y), 0.5) * smoothstep(0.2, 0.5, brk);
                float bigShade = 0.55 + 0.45 * ValueNoise2(buv * 9.0);

                // Beleuchtung: tagsüber fahl, in der Dämmerung golden, nachts hell
                float phase = saturate(dot(n, sunDir) * 0.5 + 0.75);
                float3 litCol = lerp(float3(0.92, 0.96, 1.0), _Y2555_SunColor.rgb * 0.55 + 0.25, saturate(1.0 - sunDir.y * 2.5));
                float vis = lerp(1.0, 0.58, dayFactor);

                float a = saturate(dust * 0.75 + core * arcs * 0.25 + chunk * 1.6 + big * 0.9);
                float3 col = litCol * (dust * 0.8 + core * arcs * 0.35 + chunk * 3.0 + big * bigShade * 1.3) * phase;
                alpha = a * vis * _RingBrightness;
                return col * vis * _RingBrightness;
            }

            float CloudLayer(float2 uv, float coverage, float soft)
            {
                float n = SampleNoise(uv).r * 0.62 + SampleNoise(uv * 2.7 + 0.31).r * 0.26 + SampleNoise(uv * 7.3).b * 0.12;
                return smoothstep(1.0 - coverage, 1.0 - coverage + soft, n);
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sunDir = normalize(_Y2555_SunDir.xyz);
                float day = _Y2555_SunDir.w;
                float night = _Y2555_MoonDir.w;
                float cosT = dot(d, sunDir);

                // Grundverlauf
                float up = max(d.y, 0.0);
                float hz = pow(1.0 - up, 5.0);
                float3 col = lerp(_Y2555_SkyZenith.rgb, _Y2555_SkyHorizon.rgb, hz);
                // sanfter zweiter Verlauf, damit der Zenit nicht flach wirkt
                col = lerp(col, _Y2555_SkyZenith.rgb * 0.82, pow(up, 1.6) * 0.5);

                // Sonnenhof
                float mie = PhaseHG(cosT, 0.78);
                float sunGlow = pow(saturate(cosT), 8.0) * 0.26 + mie * 0.32;
                col += _Y2555_SunColor.rgb * sunGlow * (0.25 + 0.75 * hz) * saturate(day * 3.0 + 0.25);

                // Sterne und Trümmerband liegen hinter den Wolken
                float starVis = saturate(night * 1.4 - 0.1) * saturate(d.y * 4.0 + 0.2);
                col += Stars(d, _StarDensity) * starVis * float3(0.85, 0.92, 1.0) * (1.0 - _Y2555_SkyNoDisc);

                float ringA;
                float3 ring = DebrisRing(d, sunDir, day, ringA);
                float ringHorizon = saturate(d.y * 5.0 + 0.1);
                col = col * (1.0 - ringA * 0.18 * ringHorizon) + ring * ringHorizon * (0.5 + night * 1.2);

                // Sonnenscheibe
                float disc = smoothstep(0.99955, 0.99982, cosT);
                col += _Y2555_SunColor.rgb * disc * 22.0 * saturate(d.y * 20.0 + 1.0) * (1.0 - _Y2555_SkyNoDisc);

                // Mond
                float3 moonDir = normalize(_Y2555_MoonDir.xyz);
                float cosM = dot(d, moonDir);
                float moon = smoothstep(0.99975, 0.99988, cosM);
                float moonTex = 0.75 + 0.25 * ValueNoise3(d * 240.0);
                col += float3(0.82, 0.88, 1.0) * moon * moonTex * 2.4 * night;
                col += float3(0.35, 0.45, 0.7) * pow(saturate(cosM), 220.0) * 0.25 * night;

                // Wolken: zwei Schichten, zur Sonne hin durchleuchtet
                if (d.y > -0.02)
                {
                    float cover = _Y2555_Weather.z;
                    float2 wind = _Y2555_WindDir.xy * _Y2555_WindDir.w * 0.004;
                    float inv = 1.0 / (d.y + 0.11);
                    float2 uv1 = d.xz * inv * _CloudScale * 0.22 + wind;
                    float2 uv2 = d.xz * inv * _CloudScale * 0.09 + wind * 0.5 + 0.37;

                    float fade = saturate(d.y * 7.0 + 0.05);
                    float c1 = CloudLayer(uv1, 0.34 + cover * 0.5, 0.26) * fade;
                    float c2 = CloudLayer(uv2, 0.30 + cover * 0.55, 0.42) * fade * 0.7;

                    // Dichte Richtung Sonne abschätzen (billige Selbstbeschattung)
                    float2 toSun = normalize(sunDir.xz - d.xz + 1e-4) * 0.012;
                    float c1s = CloudLayer(uv1 + toSun, 0.34 + cover * 0.5, 0.26);
                    float shade = saturate(1.0 - (c1s - c1 * 0.4) * 0.9);

                    float3 cloudLit = _Y2555_SunColor.rgb * (0.55 + 1.6 * pow(saturate(cosT), 4.0)) * saturate(day * 2.0 + 0.08)
                                    + _Y2555_SkyHorizon.rgb * 0.75;
                    float3 cloudDark = lerp(_Y2555_SkyZenith.rgb, _Y2555_SkyHorizon.rgb, 0.4) * 0.62;
                    float3 cloudCol = lerp(cloudDark, cloudLit, shade);
                    // Rand glüht im Gegenlicht
                    cloudCol += _Y2555_SunColor.rgb * pow(saturate(cosT), 24.0) * (1.0 - c1) * 1.4 * day;
                    cloudCol = lerp(cloudCol, cloudCol * float3(0.42, 0.45, 0.5), cover * 0.6);

                    // Wolken verblassen im Horizontdunst
                    float haze = pow(1.0 - saturate(d.y), 9.0);
                    cloudCol = lerp(cloudCol, col, haze);

                    col = lerp(col, cloudCol, saturate(c2 * 0.55));
                    col = lerp(col, cloudCol, saturate(c1 * 0.92));
                }

                // Unter dem Horizont: Bodenfarbe im Dunst
                float below = saturate(-d.y * 6.0);
                col = lerp(col, _Y2555_SkyGround.rgb, below);

                // Horizontdunst folgt der Nebelfarbe, damit Geometrie nahtlos übergeht
                float hazeBand = pow(1.0 - abs(d.y), 14.0);
                float3 fogc = FogInscatterColor(d);
                col = lerp(col, fogc, hazeBand * saturate(_Y2555_FogParams.x * 900.0) * 0.85);

                // Sandsturm färbt den ganzen Himmel
                col = lerp(col, _Y2555_FogColor.rgb * 1.05, _Y2555_Weather.y * 0.85);

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
