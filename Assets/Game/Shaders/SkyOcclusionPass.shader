Shader "Hidden/Y2555/SkyOcclusion"
{
    // Vollbild-Pass nach der Umgebungsverdeckung: multipliziert die Himmelsverdeckung in deren Textur.
    // Damit wirkt sie in allen beleuchteten Shadern (auch Gelände) auf Umgebungslicht und Spiegelungen.
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" }
        ZWrite Off ZTest Always Cull Off
        Blend DstColor Zero

        Pass
        {
            Name "SkyOcclusion"
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareNormalsTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.core/Runtime/Utilities/Blit.hlsl"
            #include "Lib/Y2555SkyMap.hlsl"

            half4 Frag(Varyings input) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);
                float2 uv = input.texcoord;
                float rawDepth = SampleSceneDepth(uv);
            #if UNITY_REVERSED_Z
                if (rawDepth <= 0.000001) return 1;
                float depth = rawDepth;
            #else
                if (rawDepth >= 0.999999) return 1;
                float depth = lerp(UNITY_NEAR_CLIP_VALUE, 1.0, rawDepth);
            #endif
                float3 posWS = ComputeWorldSpacePosition(uv, depth, UNITY_MATRIX_I_VP);
                float3 n = SampleSceneNormals(uv);
                // ein Stück vor die Fläche treten, damit Wände nicht ihr eigenes Haus als Hindernis sehen
                float3 q = posWS + n * 2.6 + float3(0.0, 0.6, 0.0);
                float vis = SkyVisibility(q, n);
                float dist = distance(posWS, _WorldSpaceCameraPos);
                float fade = saturate((1400.0 - dist) / 400.0);
                float occ = lerp(_Y2555_SkyMapParams2.x, 1.0, pow(saturate(vis), 0.75));
                occ = lerp(1.0, occ, _Y2555_SkyMapParams2.y * fade);
                return half4(occ, occ, occ, 1.0);
            }
            ENDHLSL
        }
    }
}
