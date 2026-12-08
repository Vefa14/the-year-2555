Shader "Y2555/Rock"
{
    // Fels und Geröll: Textur über drei Achsen projiziert, Moos oder Sand auf den Oberseiten.
    Properties
    {
        _MainTex ("Gestein", 2D) = "gray" {}
        _Tint ("Tönung", Color) = (0.8, 0.78, 0.75, 1)
        _TopColor ("Auflage (Moos/Sand)", Color) = (0.2, 0.3, 0.12, 1)
        _TopAmount ("Auflage-Menge", Range(0, 1)) = 0.5
        _Scale ("Maßstab", Float) = 0.12
        _Smoothness ("Glätte", Range(0, 1)) = 0.15
        _Bump ("Relief", Range(0, 2)) = 1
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
            #include "RockSurface.hlsl"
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
            #include "RockSurface.hlsl"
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
            #include "RockSurface.hlsl"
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
            #include "RockSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
