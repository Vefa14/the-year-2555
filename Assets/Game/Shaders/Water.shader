Shader "Y2555/Water"
{
    Properties
    {
        _ShallowColor ("Flach", Color) = (0.16, 0.42, 0.42, 1)
        _DeepColor ("Tief", Color) = (0.02, 0.09, 0.13, 1)
        _DepthFade ("Tiefenabfall", Float) = 0.22
        _WaveScale ("Wellen-Maßstab", Float) = 0.06
        _WaveSpeed ("Wellen-Tempo", Float) = 0.035
        _WaveStrength ("Wellen-Stärke", Range(0, 2)) = 0.55
        _FoamColor ("Gischt", Color) = (0.9, 0.95, 0.95, 1)
        _FoamWidth ("Gischt-Breite", Float) = 0.8
        _Flow ("Strömung (xz)", Vector) = (0, 0, 0, 0)
        _Swell ("Dünung (lange Wellen)", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-10" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Back

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _ShallowColor;
            float4 _DeepColor;
            float4 _FoamColor;
            float4 _Flow;
            float _DepthFade;
            float _WaveScale;
            float _WaveSpeed;
            float _WaveStrength;
            float _FoamWidth;
            float _Swell;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float4 color : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                float4 color : COLOR;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.screenPos = ComputeScreenPos(o.positionCS);
                o.color = v.color;
                return o;
            }

            // Acht gerichtete Wellen um die Windrichtung: Dünung bis Kräuselung. Die Steigung wird analytisch
            // summiert – kein Muster, das sich wiederholt. Ferne blendet die kurzen Wellen aus (sonst flimmert es).
            float3 WaveNormal(float2 p, float t, float dist, out float crest)
            {
                static const float len[8] = { 73.0, 47.0, 29.0, 17.3, 10.7, 6.1, 3.7, 2.3 };
                static const float ang[8] = { -0.61, 0.38, -0.21, 0.70, -0.96, 0.14, 1.10, -0.49 };
                static const float steep[8] = { 0.085, 0.095, 0.105, 0.115, 0.12, 0.11, 0.10, 0.09 };
                float2 wind = _Y2555_WindDir.xy;
                if (dot(wind, wind) < 0.01) wind = float2(0.8, 0.6);
                wind = normalize(wind);
                float windAngle = atan2(wind.y, wind.x);
                float strength = _WaveStrength * (0.75 + 0.5 * saturate(_Y2555_WindDir.z));
                float2 slope = 0;
                float h = 0, total = 0;
                for (int i = 0; i < 8; i++)
                {
                    float L = len[i] * 0.06 / max(_WaveScale, 0.005);
                    float k = 6.2831853 / L;
                    float c = sqrt(9.81 / k) * (_WaveSpeed / 0.035);
                    float a = windAngle + ang[i];
                    float2 d = float2(cos(a), sin(a));
                    float fade = saturate(1.6 - dist / (L * 70.0));
                    float A = steep[i] / k * strength * fade * (i < 4 ? _Swell : 1.0);
                    float ph = k * (dot(d, p) - c * t) + i * 1.7;
                    h += A * sin(ph);
                    slope += d * (A * k * cos(ph));
                    total += steep[i] / k * strength;
                }
                // Kräuselung aus Rauschen, zieht mit Wind und Strömung, nur nahe sichtbar
                float2 flow = _Flow.xz;
                float2 uv1 = p * 0.9 + wind * t * 0.35 + flow * t * 0.25;
                float2 uv2 = p * 2.7 - wind.yx * t * 0.22 + flow * t * 0.45;
                float4 r1 = SampleNoise(uv1 * 0.11), r2 = SampleNoise(uv2 * 0.13);
                float near = saturate(1.0 - dist / 90.0);
                slope += ((r1.rg - 0.5) * 0.5 + (r2.gb - 0.5) * 0.3) * near * (0.35 + strength);
                crest = total > 1e-4 ? saturate(h / total * 0.5 + 0.5) : 0.5;
                return normalize(float3(-slope.x, 1.0, -slope.y));
            }

            // Spiegelung der bereits gezeichneten Szene: Marsch durch den Tiefenpuffer
            float3 SceneReflection(float3 posWS, float3 R, float2 pix, out float hit)
            {
                hit = 0.0;
                float t = 0.4 + InterleavedGradientNoiseY(pix) * 0.4, stepLen = 0.5;
                for (int i = 0; i < 34; i++)
                {
                    t += stepLen;
                    stepLen *= 1.17;
                    float4 clip = TransformWorldToHClip(posWS + R * t);
                    if (clip.w <= 0.01) break;
                    float2 suv = clip.xy / clip.w * 0.5 + 0.5;
                #if UNITY_UV_STARTS_AT_TOP
                    suv.y = 1.0 - suv.y;
                #endif
                    if (suv.x < 0.0 || suv.x > 1.0 || suv.y < 0.0 || suv.y > 1.0) break;
                    float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                    if (clip.w > scene + 0.1 && clip.w < scene + 2.0 + stepLen * 2.5)
                    {
                        float2 e = min(suv, 1.0 - suv);
                        hit = saturate(min(e.x, e.y) * 12.0);
                        return SampleSceneColor(suv);
                    }
                }
                return 0;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 suv = i.screenPos.xy / i.screenPos.w;
                float sceneRaw = SampleSceneDepth(suv);
                float sceneEye = LinearEyeDepth(sceneRaw, _ZBufferParams);
                float surfEye = i.screenPos.w;
                float depthDiff = max(sceneEye - surfEye, 0.0);

                float crest;
                float dist = length(i.positionWS - _WorldSpaceCameraPos);
                float t = _Time.y;
                float3 n = WaveNormal(i.positionWS.xz, t, dist, crest);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);

                // Brechung
                float2 ruv = suv + n.xz * 0.045 * saturate(depthDiff * 0.5);
                float refrEye = LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams);
                ruv = refrEye < surfEye ? suv : ruv;
                float dd = max(LinearEyeDepth(SampleSceneDepth(ruv), _ZBufferParams) - surfEye, 0.0);
                float3 under = SampleSceneColor(ruv);

                Light mainLight = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float sunUp = saturate(mainLight.direction.y * 3.0) * mainLight.shadowAttenuation;
                // Lichtmuster am Grund: zwei gegenläufige Rauschfelder schnüren das Sonnenlicht zu hellen Adern
                float2 cp = i.positionWS.xz + n.xz * dd * 1.5;
                float c1 = SampleNoise(cp * 0.071 + float2(t * 0.021, t * 0.013)).r, c2 = SampleNoise(cp * 0.093 - float2(t * 0.017, t * 0.024)).g;
                float caustic = pow(saturate(1.0 - abs(c1 - c2) * 3.2), 6.0);
                under *= 1.0 + caustic * 1.6 * exp(-dd * 0.35) * sunUp * saturate(dd * 1.5);

                float fade = 1.0 - exp(-dd * _DepthFade);
                float3 body = lerp(_ShallowColor.rgb, _DeepColor.rgb, saturate(fade * 1.15));
                float3 amb = SampleSH(float3(0, 1, 0));
                body *= amb * 1.1 + mainLight.color * saturate(mainLight.direction.y) * mainLight.shadowAttenuation * 0.5;
                // Wellenkämme lassen im Gegenlicht Licht durch
                float through = pow(saturate(dot(V, -mainLight.direction) * 0.5 + 0.5), 3.0) * smoothstep(0.55, 0.95, crest);
                body += _ShallowColor.rgb * mainLight.color * through * 0.45 * mainLight.shadowAttenuation * saturate(_WaveStrength * 2.0);
                float3 col = lerp(under, body, saturate(fade * 1.05 + 0.08));

                // Spiegelung: Himmel aus der Umgebung, darüber alles, was im Bild steht
                float fres = pow(1.0 - saturate(dot(n, V)), 5.0);
                fres = 0.03 + 0.97 * fres;
                float3 R = reflect(-V, n);
                R.y = abs(R.y) + 0.02;
                R = normalize(R);
                float3 refl = GlossyEnvironmentReflection(R, i.positionWS, 0.06, 1.0, suv);
                float hit;
                float3 scene = SceneReflection(i.positionWS, R, i.positionCS.xy, hit);
                refl = lerp(refl, scene, hit);
                col = lerp(col, refl, fres);

                // Sonnenglanz
                float3 H = normalize(mainLight.direction + V);
                float ndh = saturate(dot(n, H));
                float spec = pow(ndh, 420.0) * 16.0 + pow(ndh, 60.0) * 0.4;
                col += mainLight.color * spec * mainLight.shadowAttenuation;

                // Gischt: Saum am Ufer, Brandungsbänder, die aufs Ufer zulaufen, Schaumkronen bei Wind
                float foamN = SampleNoise(i.positionWS.xz * 0.19 + t * 0.03).g;
                float foamF = SampleNoise(i.positionWS.xz * 0.77 - t * 0.05).b;
                float shore = saturate(1.0 - depthDiff / max(_FoamWidth, 0.01));
                float foam = smoothstep(0.35, 0.8, shore + foamN * 0.6 - 0.3);
                float band = sin(depthDiff * 2.4 / max(_FoamWidth, 0.05) * 0.8 + t * 1.1 + foamN * 4.0) * 0.5 + 0.5;
                foam += smoothstep(0.86, 1.0, band) * saturate(1.0 - depthDiff / max(_FoamWidth * 4.5, 0.01)) * step(0.2, _FoamWidth) * (0.4 + 0.6 * foamF);
                foam += i.color.r * smoothstep(0.8, 0.97, crest + (foamN - 0.5) * 0.25) * saturate(_Y2555_WindDir.z * 0.9 + 0.25) * (0.35 + 0.65 * foamF) * saturate(_WaveStrength * 2.0);
                col = lerp(col, _FoamColor.rgb * (amb + mainLight.color * 0.6 * mainLight.shadowAttenuation), saturate(foam) * 0.85);

                float alpha = saturate(depthDiff * 6.0);
                col = ApplyAtmosphereSimple(col, i.positionWS, _WorldSpaceCameraPos);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
