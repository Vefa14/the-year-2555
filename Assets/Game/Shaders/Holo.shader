Shader "Y2555/Holo"
{
    // Hologramme: Reklamen, Projektionen, Kapsel-Aufbau. Additiv, mit Abtastlinien,
    // Flackern und Bildstörungen. _Build blendet von unten nach oben ein.
    Properties
    {
        _MainTex ("Motiv", 2D) = "white" {}
        [HDR] _Color ("Farbe", Color) = (0.2, 1.6, 2.2, 1)
        [HDR] _Color2 ("Zweitfarbe", Color) = (2.2, 0.3, 1.4, 1)
        _ScanDensity ("Linien pro Meter", Float) = 60
        _Flicker ("Flackern", Range(0, 1)) = 0.35
        _Glitch ("Störungen", Range(0, 1)) = 0.3
        _Build ("Aufbau", Range(0, 1)) = 1
        _BuildHeight ("Aufbauhöhe (m)", Float) = 2
        _BuildBase ("Aufbau-Basis (Welt-Y)", Float) = 0
        _BuildWorld ("Aufbau im Weltraum", Range(0, 1)) = 0
        _Crack ("Risse", Range(0, 1)) = 0
        _CrackScale ("Rissmaßstab", Float) = 6
        _Hex ("Waben pro Meter (0 = aus)", Float) = 0
        _Fresnel ("Kantenleuchten", Range(0, 4)) = 0
        _Pattern ("Prozedurales Motiv", Range(0, 1)) = 0
        _Alpha ("Deckung", Range(0, 1)) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" }
        Blend One One
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float4 _Color2;
            float _ScanDensity;
            float _Flicker;
            float _Glitch;
            float _Build;
            float _BuildHeight;
            float _BuildBase;
            float _BuildWorld;
            float _Crack;
            float _CrackScale;
            float _Hex;
            float _Fresnel;
            float _Pattern;
            float _Alpha;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                float2 uv2 : TEXCOORD1;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                float3 positionOS : TEXCOORD3;
                float seed : TEXCOORD4;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                float3 pos = v.positionOS.xyz;
                float3 posWS = TransformObjectToWorld(pos);
                // Bildstörung: einzelne Zeilen springen seitlich
                float t = floor(_Time.y * 11.0);
                float row = floor(posWS.y * 6.0);
                float g = step(1.0 - _Glitch * 0.12, Hash21(float2(row, t + v.uv2.y * 13.0)));
                posWS.xz += (Hash22(float2(t, row)) - 0.5) * 0.5 * g * _Glitch;
                o.positionWS = posWS;
                o.positionCS = TransformWorldToHClip(posWS);
                o.uv = v.uv;
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                o.positionOS = pos;
                o.seed = v.uv2.y;
                return o;
            }

            // Erfundene Maschinenschrift und Symbole
            float Glyphs(float2 uv, float seed)
            {
                float2 g = uv * float2(9.0, 5.0);
                float2 id = floor(g);
                float2 f = frac(g);
                float rowOn = step(0.35, Hash21(float2(id.y, seed * 7.0)));
                float2 sub = floor(f * float2(3.0, 5.0));
                float bit = step(0.48, Hash21(id * 7.3 + sub + seed * 31.0));
                float2 sf = frac(f * float2(3.0, 5.0));
                float cell = step(0.12, sf.x) * step(0.12, sf.y);
                float pad = step(0.1, f.x) * step(f.x, 0.9) * step(0.12, f.y) * step(f.y, 0.88);
                float len = step(id.x, 2.0 + 6.0 * Hash21(float2(id.y * 3.1, seed)));
                return bit * cell * pad * rowOn * len;
            }

            half4 Frag(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float2 uv = i.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, uv);

                float pat = 0.0;
                if (_Pattern > 0.001)
                {
                    // großes Emblem + Schriftzeilen + Rahmen
                    float2 c = i.uv - float2(0.5, 0.62);
                    float ring = smoothstep(0.02, 0.0, abs(length(c * float2(1.0, 1.0)) - 0.2 - 0.03 * sin(_Time.y + i.seed * 9.0)));
                    float ang = atan2(c.y, c.x);
                    float spokes = step(0.6, frac(ang * (3.0 + floor(i.seed * 5.0)) / 6.283 + _Time.y * 0.05)) * step(length(c), 0.17) * step(0.06, length(c));
                    float text = Glyphs(float2(i.uv.x, i.uv.y * 0.9 + floor(_Time.y * 0.4) * 0.2), i.seed) * step(i.uv.y, 0.34);
                    float2 e = abs(i.uv - 0.5);
                    float frame = step(0.47, max(e.x, e.y)) * step(max(e.x, e.y), 0.49);
                    pat = saturate(ring + spokes * 0.8 + text + frame);
                }
                float shape = lerp(tex.a * max(tex.r, max(tex.g, tex.b)), pat, _Pattern);
                if (_Hex > 0.001)
                {
                    // Wabenfeld: helle Kanten, schwach gefüllte Zellen, einzelne Zellen pulsieren
                    float2 hp = i.uv * _Hex;
                    const float2 hs = float2(1.0, 1.7320508);
                    float4 hc = floor(float4(hp, hp - float2(0.5, 1.0)) / hs.xyxy) + 0.5;
                    float4 hh = float4(hp - hc.xy * hs, hp - (hc.zw + 0.5) * hs);
                    bool first = dot(hh.xy, hh.xy) < dot(hh.zw, hh.zw);
                    float2 lp = first ? hh.xy : hh.zw;
                    float2 hid = first ? hc.xy : hc.zw + 0.5;
                    float2 ha = abs(lp);
                    float hd = max(dot(ha, hs * 0.5), ha.x);
                    float hedge = smoothstep(0.41, 0.492, hd);
                    float cell = Hash21(hid * 7.31 + 3.7);
                    float pulse = 0.5 + 0.5 * sin(_Time.y * (0.7 + cell * 2.2) + cell * 40.0);
                    shape = hedge + 0.06 + 0.2 * pulse * pulse * step(0.55, cell);
                }
                float3 tint = lerp(_Color.rgb, _Color2.rgb, saturate(lerp(tex.g, step(0.34, i.uv.y) * (1.0 - step(0.5, frac(i.seed * 3.7))), _Pattern)));

                float scan = 0.62 + 0.38 * sin(i.positionWS.y * _ScanDensity * 6.283 - _Time.y * 5.0);
                float sweep = smoothstep(0.96, 1.0, frac(i.positionWS.y * 0.11 - _Time.y * 0.21)) * 1.6;
                float t = floor(_Time.y * 23.0);
                float flick = 1.0 - _Flicker * step(0.8, Hash21(float2(t, i.seed * 37.0))) * 0.75;
                flick *= 0.92 + 0.08 * sin(_Time.y * 61.0 + i.seed * 20.0);

                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float fres = pow(1.0 - saturate(abs(dot(normalize(i.normalWS), V))), 2.5) * _Fresnel;

                float amount = shape * (scan + sweep) + fres;

                // Aufbau von unten nach oben mit heller Kante
                float h = lerp(i.positionOS.y, i.positionWS.y - _BuildBase, _BuildWorld) / max(_BuildHeight, 0.01);
                float cut = step(h, _Build * 1.02);
                float edge = smoothstep(0.06, 0.0, abs(h - _Build)) * step(_Build, 0.999) * 3.0;
                // Drahtgitter des noch unfertigen Teils: feines Raster knapp unter der Baukante
                float wire = step(0.92, frac(i.positionWS.x * 7.0)) + step(0.92, frac(i.positionWS.y * 7.0)) + step(0.92, frac(i.positionWS.z * 7.0));
                amount = amount * cut + edge * step(0.001, _Build) + saturate(wire) * cut * step(_Build, 0.999) * 0.8;

                // Risse im Schild: dunkle, gezackte Adern, die mit dem Schaden wachsen
                if (_Crack > 0.001)
                {
                    float2 cuv = i.uv * _CrackScale;
                    float n1 = SampleNoise(cuv * 0.11).g;
                    float n2 = SampleNoise(cuv * 0.37 + 0.5).g;
                    float vein = abs(n1 - 0.5) * 2.0 + abs(n2 - 0.5) * 0.7;
                    float crack = smoothstep(0.1 + _Crack * 0.34, 0.02, vein);
                    amount = amount * (1.0 - crack * 0.9) + crack * 2.5 * _Crack * step(0.9, frac(_Time.y * 3.0 + n1 * 7.0));
                }

                float3 col = tint * amount * flick * _Alpha;
                col *= AtmosphereTransmittance(i.positionWS, _WorldSpaceCameraPos);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
