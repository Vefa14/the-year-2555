Shader "Y2555/Foliage"
{
    // Laub, Gras, Ranken. Vertexfarben: R = Biegsamkeit im Wind, G = Verdeckung/Helligkeit,
    // B = Phase, A = Farbvariation. Mit _ALPHATEST: Blattkarten mit Textur.
    Properties
    {
        _MainTex ("Blattwerk", 2D) = "white" {}
        _ColorDark ("Dunkel", Color) = (0.08, 0.2, 0.05, 1)
        _ColorLight ("Hell", Color) = (0.42, 0.56, 0.14, 1)
        _ColorVar ("Variation", Color) = (0.6, 0.5, 0.12, 1)
        _Cutoff ("Ausschnitt", Range(0, 1)) = 0.4
        _WindAmount ("Wind", Range(0, 3)) = 1
        _Translucency ("Durchleuchten", Range(0, 3)) = 1.2
        _Smoothness ("Glätte", Range(0, 1)) = 0.18
        [HDR] _EmissionColor ("Leuchten (Biolumineszenz)", Color) = (0, 0, 0, 1)
        _TexStrength ("Textur ohne Karten (Rinde)", Range(0, 1)) = 0
        [Toggle(_ALPHATEST)] _AlphaTest ("Blattkarten", Float) = 1
        [NoScaleOffset] _NormalTex ("Blattnormalen", 2D) = "bump" {}
        _Tint ("Farbton (gescannte Blätter)", Color) = (1, 1, 1, 1)
        _Photo ("Gescannte Blätter", Range(0, 1)) = 0
        _NormalStrength ("Normalenstärke", Range(0, 2)) = 1
        _Spherical ("Kugelnormalen-Anteil", Range(0, 1)) = 0.5
        _TreeSway ("Baum wiegt sich", Range(0, 2)) = 0
        _ShadowThin ("Lichtdurchlass der Schatten", Range(0, 1)) = 0.3
        _SkyGlow ("Durchscheinendes Himmelslicht", Range(0, 1)) = 0.12
        [HideInInspector] _GrassFade ("Gras", Vector) = (20, 28, 1, -1)
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off


        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            AlphaToMask On
            HLSLPROGRAM
            #define Y2555_PASS_FORWARD
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragForward
            #include_with_pragmas "Lib/Y2555ForwardPragmas.hlsl"
            #pragma shader_feature_local _ALPHATEST
            #include "FoliageSurface.hlsl"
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
            #pragma shader_feature_local _ALPHATEST
            #include "FoliageSurface.hlsl"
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
            #pragma shader_feature_local _ALPHATEST
            #include "FoliageSurface.hlsl"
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
            #pragma shader_feature_local _ALPHATEST
            #include "FoliageSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
