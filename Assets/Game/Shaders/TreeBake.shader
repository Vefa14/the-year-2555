Shader "Hidden/Y2555/TreeBake"
{
    // Nur für den Editor: zeichnet einen Baum unbeleuchtet (Farbe × Verdeckung) für die Fernbilder.
    Properties
    {
        _MainTex ("Textur", 2D) = "white" {}
        _Tint ("Farbton", Color) = (1, 1, 1, 1)
        _Clip ("Ausschnitt", Float) = 0
        _Scale ("UV-Maßstab", Vector) = (1, 1, 0, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite On ZTest LEqual Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            TEXTURE2D(_MainTex); SAMPLER(sampler_MainTex);
            float4 _Tint; float4 _Scale; float _Clip;
            struct A { float4 positionOS : POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            struct V { float4 positionCS : SV_POSITION; float2 uv : TEXCOORD0; float4 color : COLOR; };
            V Vert(A v)
            {
                V o;
                o.positionCS = TransformWorldToHClip(TransformObjectToWorld(v.positionOS.xyz));
                o.uv = v.uv * _Scale.xy;
                o.color = v.color;
                return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                if (_Clip > 0.5) clip(t.a - 0.4);
                float shade = lerp(0.55, 1.0, i.color.g);
                return float4(t.rgb * _Tint.rgb * shade, 1.0);
            }
            ENDHLSL
        }
    }
}
