Shader "Y2555/Facade"
{
    // Hochhausfassade aus flachen Flächen: Fensterraster, Glas, zerbrochene Scheiben,
    // nachts teils beleuchtet, Schmutzfahnen, Ranken von unten und vom Dach.
    // UV0 = Meter (u entlang der Wand, v Höhe über Sockel), UV2 = (Zufall, Gebäudehöhe)
    // Vertexfarbe: G = Verdeckung, A = zusätzlicher Bewuchs
    Properties
    {
        _WallColor ("Wand", Color) = (0.5, 0.5, 0.5, 1)
        _WallColor2 ("Wand 2", Color) = (0.4, 0.4, 0.42, 1)
        _GlassColor ("Glas", Color) = (0.05, 0.09, 0.1, 1)
        _MossColor ("Efeu-Farbton", Color) = (0.8, 0.85, 0.75, 1)
        _MossColor2 ("(frei)", Color) = (1, 1, 1, 1)
        [HDR] _LitColorA ("Fensterlicht warm", Color) = (2.4, 1.5, 0.7, 1)
        [HDR] _LitColorB ("Fensterlicht kalt", Color) = (0.9, 1.6, 2.2, 1)
        [HDR] _NeonColor ("Neon", Color) = (3, 0.4, 2.2, 1)
        _FrameColor ("Fensterrahmen", Color) = (0.16, 0.17, 0.18, 1)
        _FloorHeight ("Geschosshöhe", Float) = 3.8
        _BayWidth ("Achsbreite", Float) = 3.2
        _Growth ("Bewuchs", Range(0, 2)) = 1
        _Broken ("Zerbrochene Scheiben", Range(0, 1)) = 0.3
        _Lit ("Erleuchtete Fenster", Range(0, 1)) = 0.05
        _Neon ("Neonbänder", Range(0, 1)) = 0
        _Style ("Stilversatz", Range(0, 1)) = 0
        _WallTex ("Wand: Albedo", 2D) = "gray" {}
        [NoScaleOffset] _WallNormal ("Wand: Normale", 2D) = "bump" {}
        [NoScaleOffset] _WallMask ("Wand: Maske", 2D) = "white" {}
        _WallMean ("Mittlere Wandfarbe", Color) = (0.5, 0.5, 0.5, 1)
        _WallTile ("Wand: Kachel (m)", Float) = 3.2
        _WallTint ("Wand umfärben", Range(0, 1)) = 0.7
        [NoScaleOffset] _LeakTex ("Laufspuren", 2D) = "black" {}
        [NoScaleOffset] _IvyTex ("Efeu", 2D) = "black" {}
        [NoScaleOffset] _IvyNormal ("Efeu: Normale", 2D) = "bump" {}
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
            #include "FacadeSurface.hlsl"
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
            #include "FacadeSurface.hlsl"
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
            #include "FacadeSurface.hlsl"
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
            #include "FacadeSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
