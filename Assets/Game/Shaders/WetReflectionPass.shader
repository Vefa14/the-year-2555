Shader "Hidden/Y2555/WetReflection"
{
    // Nasser Boden spiegelt, was über ihm leuchtet – vor Nebel und Transparenten, in zwei Schritten:
    // 1) „Trace“: der Strahl läuft im Bildraum durch den Tiefenpuffer. Bei hoher Bildauflösung in halber Auflösung –
    //    Spiegelbilder auf rauem, nassem Belag sind weich; so fein wie in Full-HD abgestimmt genügt.
    // 2) „Composite“: in voller Auflösung entscheidet jeder Bildpunkt selbst, wie stark er spiegelt (Pfütze, Belag, Bewuchs,
    //    Blickwinkel) und holt sich das Spiegelbild tiefenbewusst aus der kleinen Textur. Pfützenränder bleiben scharf.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
        #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
        #include "Lib/Y2555Common.hlsl"

        TEXTURE2D(_Y2555_Growth);
        TEXTURE2D_X(_Y2555WetSource);      // das Bild der undurchsichtigen Welt
        float4 _Y2555_SkyMapParams;
        float4 _Y2555_Weather;
        float _Y2555_Damp;
        float _Y2555WetDiv;                // 1: volle Auflösung, 2: halbe
        float4 _Y2555WetFullTexel;         // xy: ein Bildpunkt des vollen Bildes

        float EyeDepthAt(float2 uv)
        {
            return LinearEyeDepth(SAMPLE_TEXTURE2D_X_LOD(_CameraDepthTexture, sampler_PointClamp, uv, 0).r, _ZBufferParams);
        }

        // Grobe Eignung des Bodens: nass, nach oben gewandt, nah genug, nicht bewachsen (ohne die feinen Masken)
        float WetBase(float3 posWS, float3 n, float dist, float wetAll)
        {
            float up = saturate((n.y - 0.86) * 9.0);
            float2 guv = (posWS.xz + _Y2555_SkyMapParams.y) * _Y2555_SkyMapParams.x;
            float4 g = SAMPLE_TEXTURE2D_LOD(_Y2555_Growth, sampler_LinearClamp, guv, 0);
            float bare = saturate(1.0 - (g.r + g.g + g.b + g.a) * 3.0);
            return up * bare * wetAll * saturate((160.0 - dist) / 40.0);
        }

        // Spiegelnormale: der Belag ist nicht glatt, sie zittert – in Pfützen kaum
        float3 WetNormal(float3 posWS, float3 n, float wetAll, out float puddle)
        {
            float4 macro = SampleNoiseSmooth(posWS.xz * 0.0447);
            float4 fine = SampleNoise(posWS.xz * 0.41);
            puddle = smoothstep(0.52, 0.66, macro.a * 0.7 + macro.r * 0.45 + (wetAll - 0.6) * 0.5);
            float rough = lerp(0.085, 0.012, puddle);
            return normalize(n + float3(fine.r - 0.5, 0.0, fine.g - 0.5) * rough * 2.0);
        }
        ENDHLSL

        Pass
        {
            Name "Trace"
            Blend Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            struct TraceOut
            {
                half4 color : SV_Target0;   // rgb Spiegelbild, a getroffen
                float depth : SV_Target1;   // Augentiefe des spiegelnden Bodens
            };

            TraceOut Frag(Varyings input)
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                TraceOut o;
                o.color = 0;
                float2 uv = input.texcoord;
                float rawDepth;
                if (_Y2555WetDiv > 1.5)
                {
                    // Ein Bildpunkt hier deckt vier des Bildes: im Schachbrett den nächsten oder den fernsten davon nehmen,
                    // samt seiner eigenen Normale. Lage der vier Werte: w links oben, z rechts oben, x links unten, y rechts unten.
                    float4 g = GATHER_RED_TEXTURE2D_X(_CameraDepthTexture, sampler_PointClamp, uv);
                    int2 px = int2(input.positionCS.xy);
                    float4 key = ((px.x + px.y) & 1) == 0 ? g : -g;
                    float m = max(max(key.x, key.y), max(key.z, key.w));
                    float2 off = key.w >= m ? float2(-0.5, -0.5) : (key.z >= m ? float2(0.5, -0.5) : (key.x >= m ? float2(-0.5, 0.5) : float2(0.5, 0.5)));
                    uv += off * _Y2555WetFullTexel.xy;
                    rawDepth = abs(m);
                }
                else rawDepth = SampleSceneDepth(uv);
                o.depth = LinearEyeDepth(rawDepth, _ZBufferParams);

                float wetAll = max(_Y2555_Weather.w, _Y2555_Damp);
                if (wetAll < 0.02) return o;
            #if UNITY_REVERSED_Z
                if (rawDepth <= 0.000001) return o;
                float depth = rawDepth;
            #else
                if (rawDepth >= 0.999999) return o;
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
            #endif
                float3 posWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 n = SampleSceneNormals(uv);
                float3 toCam = _WorldSpaceCameraPos - posWS;
                float dist = length(toCam);
                if (dist > 160.0 || n.y < 0.86) return o;
                float wetBase = WetBase(posWS, n, dist, wetAll);
                if (wetBase < 0.001) return o;

                float3 V = -toCam / dist;
                float puddle;
                float3 rn = WetNormal(posWS, n, wetAll, puddle);
                float3 R = reflect(V, rn);
                if (R.y < 0.02) return o;
                // Wo die Spiegelung ohnehin unter der Sichtbarkeit bliebe (steiler Blick auf nur feuchten Belag), läuft kein Strahl
                float fresnelT = 0.035 + 0.965 * pow(1.0 - saturate(dot(-V, rn)), 4.2);
                if (wetBase * (0.32 + 0.68 * puddle) * fresnelT < 0.004) return o;

                // Marsch: Schrittweite wächst, damit nahe Kanten scharf und ferne Fassaden erreichbar bleiben
                float jitter = InterleavedGradientNoiseY(input.positionCS.xy);
                float t = 0.12 + jitter * 0.1, stepLen = 0.14;
                float hitT = -1.0, prevT = t;
                float2 hitUV = 0;
                const int STEPS = 44;
                for (int i = 0; i < STEPS; i++)
                {
                    prevT = t;
                    t += stepLen;
                    stepLen *= 1.115;
                    float3 p = posWS + R * t;
                    float4 clip = TransformWorldToHClip(p);
                    if (clip.w <= 0.01) break;
                    float2 suv = clip.xy / clip.w * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    suv.y = 1.0 - suv.y;
                #endif
                    if (suv.x < 0.0 || suv.x > 1.0 || suv.y < 0.0 || suv.y > 1.0) break;
                    float scene = EyeDepthAt(suv);
                    float ray = clip.w;
                    float thick = 0.6 + stepLen * 2.2;
                    if (ray > scene + 0.03 && ray < scene + thick)
                    {
                        hitT = t; hitUV = suv;
                        break;
                    }
                }
                if (hitT < 0.0) return o;
                // Nachschärfen zwischen den letzten beiden Schritten
                float lo = prevT, hi = hitT;
                for (int k = 0; k < 5; k++)
                {
                    float mid = (lo + hi) * 0.5;
                    float4 clip = TransformWorldToHClip(posWS + R * mid);
                    float2 suv = clip.xy / clip.w * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    suv.y = 1.0 - suv.y;
                #endif
                    float scene = EyeDepthAt(suv);
                    if (clip.w > scene + 0.03) { hi = mid; hitUV = suv; } else lo = mid;
                }
                float3 col = SAMPLE_TEXTURE2D_X_LOD(_Y2555WetSource, sampler_LinearClamp, hitUV, 0).rgb;
                // am Bildrand ausblenden, wo der Strahl ins Leere liefe
                float2 e = min(hitUV, 1.0 - hitUV);
                float edge = saturate(min(e.x, e.y) * 14.0);
                o.color = half4(min(col, 24.0) * edge, 1.0);
                return o;
            }
            ENDHLSL
        }

        Pass
        {
            Name "Composite"
            Blend One One, Zero One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            TEXTURE2D(_Y2555WetLow);
            TEXTURE2D(_Y2555WetLowDepth);
            float4 _Y2555WetLowSize;       // xy: Größe, zw: Kehrwert

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float wetAll = max(_Y2555_Weather.w, _Y2555_Damp);
                if (wetAll < 0.02) return 0;
                float rawDepth = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                if (rawDepth <= 0.000001) return 0;
                float depth = rawDepth;
            #else
                if (rawDepth >= 0.999999) return 0;
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
            #endif
                float3 posWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 n = SampleSceneNormals(uv);
                float3 toCam = _WorldSpaceCameraPos - posWS;
                float dist = length(toCam);
                if (dist > 160.0 || n.y < 0.86) return 0;
                float base = WetBase(posWS, n, dist, wetAll);
                if (base < 0.001) return 0;

                // Pfützen spiegeln klar, feuchter Belag matt und schwächer
                float puddle;
                float3 rn = WetNormal(posWS, n, wetAll, puddle);
                float sheen = 0.32 + 0.68 * puddle;
                // bewachsener Boden (grün dominiert) spiegelt nicht, auch wenn die Bewuchskarte ihn als frei führt
                float3 baseCol = SAMPLE_TEXTURE2D_X_LOD(_Y2555WetSource, sampler_PointClamp, uv, 0).rgb;
                float veg = saturate((baseCol.g - max(baseCol.r, baseCol.b)) / max(baseCol.g, 1e-3) * 5.0);
                float mask = base * sheen * (1.0 - veg);
                if (mask < 0.004) return 0;
                float3 V = -toCam / dist;
                if (reflect(V, rn).y < 0.02) return 0;
                float fresnel = 0.035 + 0.965 * pow(1.0 - saturate(dot(-V, rn)), 4.2);
                if (mask * fresnel < 0.004) return 0;

                float4 refl;
                if (_Y2555WetDiv < 1.5) refl = SAMPLE_TEXTURE2D_LOD(_Y2555WetLow, sampler_PointClamp, uv, 0);
                else
                {
                    // die vier umliegenden Stützstellen, gewichtet nach Lage und danach, wie gut ihre Tiefe zu diesem Bildpunkt passt
                    float d0 = LinearEyeDepth(rawDepth, _ZBufferParams);
                    float2 p = uv * _Y2555WetLowSize.xy - 0.5;
                    float2 cell = floor(p);
                    float2 f = p - cell;
                    float4 sum = 0.0;
                    float wsum = 0.0;
                    for (int k = 0; k < 4; k++)
                    {
                        float2 o = float2(k & 1, k >> 1);
                        float2 suv = (cell + o + 0.5) * _Y2555WetLowSize.zw;
                        float4 v = SAMPLE_TEXTURE2D_LOD(_Y2555WetLow, sampler_PointClamp, suv, 0);
                        float dz = SAMPLE_TEXTURE2D_LOD(_Y2555WetLowDepth, sampler_PointClamp, suv, 0).r;
                        float rel = abs(dz - d0) / max(min(dz, d0), 0.05);
                        float w = lerp(1.0 - f.x, f.x, o.x) * lerp(1.0 - f.y, f.y, o.y);
                        w = (w + 0.02) / (0.02 + rel * 2.0 + rel * rel * 60.0);
                        sum += v * w;
                        wsum += w;
                    }
                    refl = sum / max(wsum, 1e-9);
                }
                return half4(refl.rgb * (fresnel * mask * 0.9), 0.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
