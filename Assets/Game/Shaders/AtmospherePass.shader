Shader "Hidden/Y2555/Atmosphere"
{
    // Höhennebel, Sonnenstreuung und Lichtschächte vor den Transparenten – in zwei Schritten:
    // 1) „Trace“: der Marsch durch die Schattenkarte, bei hoher Bildauflösung nur in halber Auflösung
    //    (Dunst ist weich; mehr Stützstellen sieht niemand). Ergebnis: Einstreuung (rgb) und Durchlass (a).
    // 2) „Composite“: tiefenbewusst auf volle Auflösung gebracht und direkt ins Bild geblendet (ohne Kopie des Bildes).
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Trace"
            Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            float _Y2555_ShaftDistance;
            float _Y2555_ShaftSteps;
            float _Y2555FogDiv;            // 1: volle Auflösung, 2: halbe

            struct TraceOut
            {
                half4 fog : SV_Target0;     // rgb Einstreuung, a Durchlass
                float depth : SV_Target1;   // Augentiefe, für die gerechnet wurde
            };

            TraceOut Frag(Varyings input)
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float rawDepth;
                if (_Y2555FogDiv > 1.5)
                {
                    // Ein Bildpunkt hier deckt vier des Bildes. Im Schachbrett wird abwechselnd die nächste und die fernste
                    // ihrer Tiefen genommen: so liegt neben jeder Kante sowohl ein Wert für vorn als auch einer für hinten.
                    float4 g = GATHER_RED_TEXTURE2D_X(_CameraDepthTexture, sampler_PointClamp, uv);
                    float lo = min(min(g.x, g.y), min(g.z, g.w));
                    float hi = max(max(g.x, g.y), max(g.z, g.w));
                    int2 px = int2(input.positionCS.xy);
                    rawDepth = ((px.x + px.y) & 1) == 0 ? hi : lo;
                }
                else rawDepth = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                bool isSky = rawDepth <= 0.000001;
                float depth = rawDepth;
            #else
                bool isSky = rawDepth >= 0.999999;
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
            #endif

                float3 posWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 camPos = _WorldSpaceCameraPos;
                float3 ray = posWS - camPos;
                float dist = length(ray);
                float3 dir = ray / max(dist, 1e-4);

                float shaftDist = max(_Y2555_ShaftDistance, 1.0);
                float marchDist = isSky ? shaftDist : min(dist, shaftDist);
                int steps = (int)clamp(_Y2555_ShaftSteps, 4.0, 48.0);
                float stepLen = marchDist / steps;
                float jitter = InterleavedGradientNoiseY(input.positionCS.xy);

                float T = 1.0;
                float lit = 0.0;
                float amb = 0.0;
                float shaftBoost = _Y2555_FogParams2.y;
                for (int s = 0; s < steps; s++)
                {
                    float3 p = camPos + dir * ((s + jitter) * stepLen);
                    float sigma = FogDensityAt(p.y);
                    float a = sigma * stepLen;
                    float sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(p));
                    lit += T * a * sh;
                    amb += T * a;
                    T *= exp(-a);
                }

                float restLit = 0.0;
                if (!isSky && dist > marchDist)
                {
                    float od = FogOpticalDepth(camPos + dir * marchDist, dir, dist - marchDist);
                    float tr = exp(-od);
                    restLit = T * (1.0 - tr);
                    T *= tr;
                }

                float cosT = dot(dir, _Y2555_SunDir.xyz);
                float g = _Y2555_FogParams2.x;
                float phase = saturate(PhaseHG(cosT, g) * 2.2 + pow(saturate(cosT), 6.0) * 0.35);
                float3 sunCol = _Y2555_FogSunColor.rgb;
                float3 ambCol = _Y2555_FogColor.rgb;
                float3 tint = lerp(float3(1, 1, 1), _Y2555_ZoneTint.rgb * 2.0, _Y2555_ZoneTint.a);

                // Nahbereich: Schächte verstärkt, Ferne: analytisch
                float3 inscatter = ambCol * (amb + restLit) + sunCol * phase * (lit * (1.0 + shaftBoost) + restLit);
                // dünner Schleier, der Schächte auch bei wenig Dunst sichtbar hält
                inscatter += sunCol * phase * shaftBoost * lit * 2.0;
                inscatter *= tint;

                float minT = 1.0 - _Y2555_FogParams.w;
                float Tc = isSky ? 1.0 : max(T, minT);
                if (isSky) inscatter = sunCol * phase * lit * (1.0 + shaftBoost * 3.0) * tint;

                // Energie begrenzen, wenn die Deckung gekappt wird
                float scale = (1.0 - Tc) / max(1.0 - T, 1e-4);
                if (!isSky) inscatter *= min(scale, 1.0);

                // Sandsturm: dichter gerichteter Schleier, in dieselbe Form gebracht (Bild * Durchlass + Einstreuung)
                float storm = _Y2555_Weather.y;
                if (storm > 0.001)
                {
                    float sd = isSky ? 400.0 : dist;
                    float2 suv = uv * float2(3.0, 1.2) + _Y2555_WindDir.xy * _Time.y * 0.6;
                    float sn = SampleNoiseLod(suv, 0).r * 0.6 + SampleNoiseLod(suv * 2.7 + 0.3, 0).g * 0.4;
                    float cover = saturate(1.0 - exp(-sd * 0.012 * storm * (0.6 + sn)));
                    inscatter = inscatter * (1.0 - cover) + _Y2555_FogColor.rgb * (0.9 + 0.3 * sn) * cover;
                    Tc *= 1.0 - cover;
                }

                TraceOut o;
                o.fog = half4(inscatter, Tc);
                o.depth = LinearEyeDepth(rawDepth, _ZBufferParams);
                return o;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Composite"
            Blend One SrcAlpha, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            TEXTURE2D(_Y2555FogLow);
            TEXTURE2D(_Y2555FogLowDepth);
            float4 _Y2555FogLowSize;       // xy: Größe, zw: Kehrwert
            float _Y2555FogDiv;

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                // gleiche Auflösung: Wert unverändert übernehmen
                if (_Y2555FogDiv < 1.5) return SAMPLE_TEXTURE2D_LOD(_Y2555FogLow, sampler_PointClamp, uv, 0);

                float d0 = LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r, _ZBufferParams);
                // die vier umliegenden Stützstellen der kleinen Textur; gewichtet nach Lage und danach,
                // wie gut ihre Tiefe zu diesem Bildpunkt passt – so blutet der Dunst nicht über Kanten
                float2 p = uv * _Y2555FogLowSize.xy - 0.5;
                float2 base = floor(p);
                float2 f = p - base;
                float4 sum = 0.0;
                float wsum = 0.0;
                for (int k = 0; k < 4; k++)
                {
                    float2 o = float2(k & 1, k >> 1);
                    float2 suv = (base + o + 0.5) * _Y2555FogLowSize.zw;
                    float4 v = SAMPLE_TEXTURE2D_LOD(_Y2555FogLow, sampler_PointClamp, suv, 0);
                    float dz = SAMPLE_TEXTURE2D_LOD(_Y2555FogLowDepth, sampler_PointClamp, suv, 0).r;
                    float rel = abs(dz - d0) / max(min(dz, d0), 0.05);
                    float w = lerp(1.0 - f.x, f.x, o.x) * lerp(1.0 - f.y, f.y, o.y);
                    w = (w + 0.02) / (0.05 + rel * 0.5 + rel * rel * 8.0);
                    sum += v * w;
                    wsum += w;
                }
                return sum / max(wsum, 1e-9);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
