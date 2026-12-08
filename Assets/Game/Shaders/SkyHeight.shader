Shader "Hidden/Y2555/SkyHeight"
{
    // Nur für den Editor: schreibt die Welthöhe jedes Bauteils in die Himmelskarte (größter Wert gewinnt).
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        Pass
        {
            ZWrite Off ZTest Always Cull Off
            BlendOp Max
            Blend One One
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            struct A { float4 positionOS : POSITION; };
            struct V { float4 positionCS : SV_POSITION; float height : TEXCOORD0; };
            V Vert(A v)
            {
                V o;
                float3 ws = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(ws);
                o.height = ws.y;
                return o;
            }
            float4 Frag(V i) : SV_Target { return float4(i.height, 0, 0, 1); }
            ENDHLSL
        }
    }
}
