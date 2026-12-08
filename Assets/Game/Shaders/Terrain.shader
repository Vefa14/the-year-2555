Shader "Y2555/Terrain"
{
    // Gelände-Shader des Spiels (siehe TerrainSurface.hlsl). Die Kacheln tragen keine Unity-Bodenschichten mehr;
    // Gewichte kommen aus zwei eigenen Steuertexturen je Kachel, die Schichten aus gemeinsamen Texturstapeln.
    Properties
    {
        [NoScaleOffset] _LayerAlbedo ("Schichten: Farbe + Verdeckung", 2DArray) = "" {}
        [NoScaleOffset] _LayerNormal ("Schichten: Normale, Höhe, Glätte", 2DArray) = "" {}
        [NoScaleOffset] _Control0 ("Gewichte 0–3", 2D) = "black" {}
        [NoScaleOffset] _Control1 ("Gewichte 4–7", 2D) = "black" {}
        _FarTile ("Kachelung in der Ferne (Faktor)", Float) = 4.3
    }
    SubShader
    {
        Tags { "Queue" = "Geometry-100" "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "TerrainCompatible" = "True" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #define Y2555_PASS_FORWARD
            #pragma target 4.5
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragForward
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT _SHADOWS_SOFT_LOW _SHADOWS_SOFT_MEDIUM _SHADOWS_SOFT_HIGH
            #pragma multi_compile_fragment _ _SCREEN_SPACE_OCCLUSION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include "TerrainSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #define Y2555_PASS_SHADOW
            #pragma target 4.5
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepth
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include "TerrainSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #define Y2555_PASS_DEPTH
            #pragma target 4.5
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepth
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include "TerrainSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #define Y2555_PASS_DEPTHNORMALS
            #pragma target 4.5
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepthNormals
            #pragma multi_compile_instancing
            #pragma instancing_options assumeuniformscaling nomatrices nolightprobe nolightmap
            #include "TerrainSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
