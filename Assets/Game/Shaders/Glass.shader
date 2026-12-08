Shader "Y2555/Glass"
{
    // Glas: Kristalle aus geschmolzenem Sand, Solarspiegel, Kuppeln. Durchscheinend, mit Himmelsspiegelung und innerem Glimmen.
    Properties
    {
        _Color ("Farbe", Color) = (0.35, 0.75, 0.6, 0.45)
        [HDR] _Inner ("Inneres Glimmen", Color) = (0.1, 0.5, 0.4, 1)
        _Smoothness ("Glätte", Range(0, 1)) = 0.95
        _Fresnel ("Kantenstärke", Range(0.5, 8)) = 3
        _Facet ("Facetten-Rauschen", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent-5" }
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
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            float4 _Inner;
            float _Smoothness;
            float _Fresnel;
            float _Facet;
            CBUFFER_END

            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; UNITY_VERTEX_INPUT_INSTANCE_ID };
            struct Varyings { float4 positionCS : SV_POSITION; float3 positionWS : TEXCOORD0; float3 normalWS : TEXCOORD1; UNITY_VERTEX_OUTPUT_STEREO };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                float3 n = normalize(i.normalWS);
                float3 V = GetWorldSpaceNormalizeViewDir(i.positionWS);
                float facet = (ValueNoise3(i.positionWS * 2.3) - 0.5) * _Facet;
                n = normalize(n + facet * 0.6);
                float ndv = saturate(dot(n, V));
                float fres = pow(1.0 - ndv, _Fresnel);
                float3 R = reflect(-V, n);
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 refl = GlossyEnvironmentReflection(R, i.positionWS, 1.0 - _Smoothness, 1.0, suv);
                Light l = GetMainLight(TransformWorldToShadowCoord(i.positionWS));
                float3 H = normalize(l.direction + V);
                float spec = pow(saturate(dot(n, H)), 220.0) * 9.0 * l.shadowAttenuation;
                float back = pow(saturate(dot(V, -l.direction)), 4.0) * l.shadowAttenuation;
                float3 body = _Color.rgb * (SampleSH(n) + l.color * (saturate(dot(n, l.direction)) * 0.5 + back * 1.2));
                float3 col = lerp(body + _Inner.rgb * (0.3 + 0.7 * ndv), refl, saturate(0.12 + fres * 0.85)) + l.color * spec;
                float alpha = saturate(_Color.a + fres * 0.6 + spec * 0.2);
                col = ApplyAtmosphereSimple(col, i.positionWS, _WorldSpaceCameraPos);
                return half4(col, alpha);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
