Shader "Y2555/StructureCutout"
{
    // Universeller Werkstoff-Shader: lackiertes Metall, Stahl, Beton, Schrott.
    // Vertexfarben: R = Kantenabrieb, G = Verdeckung, B = Rost/Schmutz-Neigung, A = Bewuchs
    Properties
    {
        _BaseColor ("Grundfarbe", Color) = (0.55, 0.57, 0.6, 1)
        _SecondColor ("Zweitfarbe (Paneele)", Color) = (0.42, 0.44, 0.47, 1)
        _RustColor ("Rost", Color) = (0.36, 0.17, 0.07, 1)
        _MossColor ("Moos", Color) = (0.11, 0.17, 0.06, 1)
        _Metallic ("Metallisch", Range(0, 1)) = 0.6
        _Smoothness ("Glätte", Range(0, 1)) = 0.45
        _RustAmount ("Rostmenge", Range(0, 1)) = 0.35
        _MossAmount ("Moosmenge", Range(0, 1)) = 0.2
        _DirtAmount ("Schmutz", Range(0, 1)) = 0.4
        _PanelSize ("Paneelgröße (m)", Float) = 1.6
        _PanelStrength ("Paneelfugen", Range(0, 1)) = 0.6
        _DetailScale ("Detail-Maßstab", Float) = 0.35
        _BumpStrength ("Relief", Range(0, 2)) = 0.6
        [HDR] _EmissionColor ("Leuchten", Color) = (0, 0, 0, 1)
        _EmissionMask ("Leuchten über UV2.x", Range(0, 1)) = 1
        [Toggle(_OBJECT_SPACE)] _ObjectSpace ("Objektraum (bewegte Teile)", Float) = 0
        _Glitch ("Störung", Range(0, 1)) = 0
        [Toggle(_PBR_TEX)] _PbrTex ("Echter Textursatz", Float) = 0
        _MainTex ("Albedo", 2D) = "white" {}
        [NoScaleOffset] _NormalTex ("Normale", 2D) = "bump" {}
        [NoScaleOffset] _MaskTex ("Maske (Metall, Verdeckung, Höhe, Glätte)", 2D) = "white" {}
        [NoScaleOffset] _RustTex ("Rost", 2D) = "white" {}
        [NoScaleOffset] _MossTex ("Moos", 2D) = "white" {}
        _TexMean ("Mittlere Texturfarbe", Color) = (0.5, 0.5, 0.5, 1)
        _Tile ("Kachelgröße (m)", Float) = 2
        _NormalStrength ("Normalenstärke", Range(0, 3)) = 1
        _TexTint ("Umfärben auf Grundfarbe", Range(0, 1)) = 0.6
        _PaintOnly ("Nur Lack umfärben", Range(0, 1)) = 0
        _Puddles ("Pfützen bei Nässe", Range(0, 1)) = 0
        _EdgeMetal ("Kanten bis aufs Metall abgerieben", Range(0, 1)) = 0
        _Cutoff ("Ausschnitt", Range(0, 1)) = 0.4
    }
    SubShader
    {
        Tags { "RenderType" = "TransparentCutout" "RenderPipeline" = "UniversalPipeline" "Queue" = "AlphaTest" }
        Cull Off


        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #define Y2555_PASS_FORWARD
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragForward
            #include_with_pragmas "Lib/Y2555ForwardPragmas.hlsl"
            #pragma shader_feature_local _OBJECT_SPACE
            #pragma shader_feature_local _PBR_TEX
            #define _ALPHATEST_ON
            #define Y2555_ALPHACLIP
            #include "StructureSurface.hlsl"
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
            #pragma shader_feature_local _OBJECT_SPACE
            #pragma shader_feature_local _PBR_TEX
            #define _ALPHATEST_ON
            #define Y2555_ALPHACLIP
            #include "StructureSurface.hlsl"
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
            #pragma shader_feature_local _OBJECT_SPACE
            #pragma shader_feature_local _PBR_TEX
            #define _ALPHATEST_ON
            #define Y2555_ALPHACLIP
            #include "StructureSurface.hlsl"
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
            #pragma shader_feature_local _OBJECT_SPACE
            #pragma shader_feature_local _PBR_TEX
            #define _ALPHATEST_ON
            #define Y2555_ALPHACLIP
            #include "StructureSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
