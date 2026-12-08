Shader "Y2555/XRay"
{
    // Infrarot-Sicht: zeigt markierte Maschinen durch Wände hindurch als glühende Silhouette.
    Properties
    {
        [HDR] _Color ("Farbe", Color) = (2.2, 0.25, 0.1, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent+50" }
        Blend One One
        ZWrite Off
        ZTest Greater
        Cull Back
        Pass
        {
            Name "XRay"
            Tags { "LightMode" = "SRPDefaultUnlit" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
            float4 _Color;
            CBUFFER_END
            struct Attributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; };
            struct Varyings { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; float3 positionWS : TEXCOORD1; };
            Varyings Vert(Attributes v)
            {
                Varyings o;
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.normalWS = TransformObjectToWorldNormal(v.normalOS);
                return o;
            }
            half4 Frag(Varyings i) : SV_Target
            {
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float rim = pow(1.0 - saturate(dot(normalize(i.normalWS), V)), 1.6);
                float scan = 0.7 + 0.3 * sin(i.positionWS.y * 40.0 - _Time.y * 8.0);
                return half4(_Color.rgb * (0.25 + rim) * scan * 0.5, 1.0);
            }
            ENDHLSL
        }
    }
    Fallback Off
}
