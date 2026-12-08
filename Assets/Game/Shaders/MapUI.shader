Shader "Y2555/UI/Map"
{
    // Minimap und große Karte: schneidet einen Ausschnitt der Weltkarte aus, dreht ihn mit dem Spieler,
    // maskiert rund und verhüllt Unerforschtes.
    Properties
    {
        [PerRendererData] _MainTex ("Sprite", 2D) = "white" {}
        _MapTex ("Karte", 2D) = "black" {}
        _Explored ("Erforscht", 2D) = "white" {}
        _Center ("Mittelpunkt (UV)", Vector) = (0.5, 0.5, 0, 0)
        _Scale ("Ausschnitt (UV)", Vector) = (0.05, 0.05, 0, 0)
        _Rotation ("Drehung (sin, cos)", Vector) = (0, 1, 0, 0)
        _Circle ("Rund", Range(0, 1)) = 1
        _Veil ("Verhüllen", Range(0, 1)) = 0
        _Tint ("Tönung", Color) = (1, 1, 1, 1)
        _Opacity ("Deckung", Range(0, 1)) = 0.92
        _StencilComp ("Stencil Comparison", Float) = 8
        _Stencil ("Stencil ID", Float) = 0
        _StencilOp ("Stencil Operation", Float) = 0
        _StencilWriteMask ("Stencil Write Mask", Float) = 255
        _StencilReadMask ("Stencil Read Mask", Float) = 255
        _ColorMask ("Color Mask", Float) = 15
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "IgnoreProjector" = "True" "RenderType" = "Transparent" "PreviewType" = "Plane" "CanUseSpriteAtlas" = "True" }
        Stencil
        {
            Ref [_Stencil]
            Comp [_StencilComp]
            Pass [_StencilOp]
            ReadMask [_StencilReadMask]
            WriteMask [_StencilWriteMask]
        }
        Cull Off
        Lighting Off
        ZWrite Off
        ZTest [unity_GUIZTestMode]
        Blend SrcAlpha OneMinusSrcAlpha
        ColorMask [_ColorMask]

        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.core/ShaderLibrary/Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            TEXTURE2D(_MapTex); SAMPLER(sampler_MapTex);
            TEXTURE2D(_Explored); SAMPLER(sampler_Explored);
            float4 _Center, _Scale, _Rotation, _Tint;
            float _Circle, _Veil, _Opacity;

            struct Attributes { float4 positionOS : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionCS = TransformObjectToHClip(v.positionOS.xyz);
                o.color = v.color;
                o.uv = v.uv;
                return o;
            }

            float Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 p = i.uv - 0.5;
                float2 r = float2(p.x * _Rotation.y - p.y * _Rotation.x, p.x * _Rotation.x + p.y * _Rotation.y);
                float2 muv = _Center.xy + r * _Scale.xy;
                float inside = step(0.0, muv.x) * step(muv.x, 1.0) * step(0.0, muv.y) * step(muv.y, 1.0);
                float3 col = SAMPLE_TEXTURE2D(_MapTex, sampler_MapTex, muv).rgb;
                col = lerp(float3(0.03, 0.07, 0.1), col, inside);

                if (_Veil > 0.001)
                {
                    float seen = SAMPLE_TEXTURE2D(_Explored, sampler_Explored, muv).r * inside;
                    // Schleier: dunkles Raster mit feinem Rauschen
                    float2 g = muv * 190.0;
                    float grid = step(0.94, frac(g.x)) + step(0.94, frac(g.y));
                    float3 veil = float3(0.035, 0.05, 0.06) + grid * 0.018 + Hash(floor(g * 2.0)) * 0.012;
                    float lum = dot(col, float3(0.3, 0.5, 0.2));
                    veil += lum * 0.07;
                    col = lerp(veil, col, saturate(seen * 1.2) * _Veil + (1.0 - _Veil));
                }

                float alpha = _Opacity;
                float d = length(p) * 2.0;
                if (_Circle > 0.5)
                {
                    float aa = fwidth(d) * 1.5;
                    alpha *= 1.0 - smoothstep(1.0 - aa, 1.0, d);
                    // dunkler Rand nach innen
                    col *= 1.0 - smoothstep(0.82, 1.0, d) * 0.45;
                }
                col *= _Tint.rgb;
                return half4(col, alpha * i.color.a);
            }
            ENDHLSL
        }
    }
}
