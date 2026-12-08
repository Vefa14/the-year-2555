Shader "Y2555/Waterfall"
{
    // Fallendes Wasser: nach unten strömende helle Schlieren. UV.y läuft entlang der Fallrichtung.
    Properties
    {
        _Color ("Farbe", Color) = (0.85, 0.95, 1, 0.85)
        _Speed ("Tempo", Float) = 1.4
        _Scale ("Maßstab", Vector) = (2, 0.35, 0, 0)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-8" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Scale;
            float _Speed;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float2 uv : TEXCOORD0; };
            struct Varyings { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float3 positionWS : TEXCOORD1; };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.uv = v.uv;
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float2 uv = i.uv * _Scale.xy;
                float n = SampleNoise(float2(uv.x, uv.y * 0.25 + _Time.y * _Speed * 0.21)).r;
                float n2 = SampleNoise(float2(uv.x * 2.7 + 0.3, uv.y * 0.6 + _Time.y * _Speed * 0.37)).b;
                float streak = saturate(n * 0.75 + n2 * 0.5);
                float edge = saturate(i.uv.x * 6.0) * saturate((1.0 - i.uv.x) * 6.0);
                Light l = GetMainLight();
                // Wasserfäden: zwischen den Strähnen durchsichtig, nicht heller als ihre Umgebung
                float3 light = SampleSH(float3(0, 1, 0)) * 0.7 + l.color * 0.16;
                float3 col = _Color.rgb * light * (0.35 + 0.65 * streak * streak);
                float alpha = _Color.a * edge * smoothstep(0.35, 0.85, streak + 0.12) * 0.85;
                col = ApplyAtmosphereSimple(col, i.positionWS, _WorldSpaceCameraPos);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
