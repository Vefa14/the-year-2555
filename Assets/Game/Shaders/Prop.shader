Shader "Y2555/Prop"
{
    // Gescannte Requisiten und Felsen: UV-gebundener PBR-Satz; Moos und Nässe wie bei allen Werkstoffen. Ohne Vertexfarben.
    Properties
    {
        _MainTex ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _NormalTex ("Normale", 2D) = "bump" {}
        [NoScaleOffset] _MaskTex ("Maske (Metall, Verdeckung, Höhe, Glätte)", 2D) = "white" {}
        [NoScaleOffset] _MossTex ("Moos", 2D) = "white" {}
        _Tint ("Farbton", Color) = (1, 1, 1, 1)
        _MossColor ("Moosfarbe", Color) = (0.7, 0.75, 0.55, 1)
        _NormalStrength ("Normalenstärke", Range(0, 3)) = 1.2
        _MossAmount ("Moosmenge", Range(0, 1)) = 0.3
        _WindAmount ("Wind", Range(0, 3)) = 0
        _TreeSway ("Baum wiegt sich", Range(0, 2)) = 0
        _Smoothness ("Glätte", Range(0, 2)) = 1
        [NoScaleOffset] _DetailTex ("Feinschicht Farbe", 2D) = "gray" {}
        [NoScaleOffset] _DetailNormal ("Feinschicht Normale", 2D) = "bump" {}
        _DetailAmount ("Feinschicht", Range(0, 1)) = 0
        _DetailTile ("Feinschicht Kachel (m)", Float) = 2.4
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }


        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #define Y2555_PASS_FORWARD
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragForward
            #include_with_pragmas "Lib/Y2555ForwardPragmas.hlsl"
            #define Y2555_NO_VERTEX_COLOR
            #include "BarkSurface.hlsl"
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
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepth
            #include_with_pragmas "Lib/Y2555DepthPragmas.hlsl"
            #define Y2555_NO_VERTEX_COLOR
            #include "BarkSurface.hlsl"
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
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepth
            #include_with_pragmas "Lib/Y2555DepthPragmas.hlsl"
            #define Y2555_NO_VERTEX_COLOR
            #include "BarkSurface.hlsl"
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
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragDepthNormals
            #include_with_pragmas "Lib/Y2555DepthPragmas.hlsl"
            #define Y2555_NO_VERTEX_COLOR
            #include "BarkSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
