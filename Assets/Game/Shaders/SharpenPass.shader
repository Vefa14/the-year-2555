Shader "Hidden/Y2555/Sharpen"
{
    // Vollbild-Pass vor der Nachbearbeitung: feine Zeichnung (Rinde, Nieten, Gewebe) wird nachgeschärft.
    // Der Ausschlag ist an die Helligkeit gebunden, damit helle Kanten keine Säume bekommen.
    // Geschärft wird nur der Nahbereich: Zwischen 40 und 180 m läuft die Wirkung aus – die Ferne bleibt so weich,
    // wie Luft und Entfernung sie zeichnen (und der Himmel bleibt unangetastet).
    Properties
    {
        _Sharp ("Stärke", Range(0, 1.5)) = 0.5
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off

        Pass
        {
            Name "Sharpen"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"

            float _Sharp;
            float _Y2555_SharpenEverywhere;     // nur für Bildvergleiche: 1 = wie früher bis in die Ferne schärfen

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float2 px = _ScreenSize.zw;
                float3 c = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv, 0).rgb;
                float eye = LinearEyeDepth(SampleSceneDepth(uv), _ZBufferParams);
                float near = max(1.0 - smoothstep(40.0, 180.0, eye), _Y2555_SharpenEverywhere);
                if (near <= 0.0) return half4(c, 1.0);
                float3 n = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(0, px.y), 0).rgb;
                float3 s = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - float2(0, px.y), 0).rgb;
                float3 e = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv + float2(px.x, 0), 0).rgb;
                float3 w = SAMPLE_TEXTURE2D_X_LOD(_BlitTexture, sampler_LinearClamp, uv - float2(px.x, 0), 0).rgb;
                float3 d = c - (n + s + e + w) * 0.25;
                float lum = dot(c, float3(0.2126, 0.7152, 0.0722));
                float lim = 0.16 * (lum + 0.04);
                d = clamp(d, -lim, lim);
                return half4(max(c + d * (_Sharp * near), 0.0), 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
