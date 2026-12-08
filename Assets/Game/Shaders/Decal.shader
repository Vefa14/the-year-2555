Shader "Y2555/Decal"
{
    // Aufgemalte Markierungen auf Maschinen: Schablonenschrift und Zeichen aus dem Markierungs-Atlas (siehe MarkForge).
    Properties
    {
        _MainTex ("Markierungs-Atlas", 2D) = "black" {}
        _Wear ("Abnutzung", Range(0, 1)) = 0.5
        _Smoothness ("Glätte", Range(0, 1)) = 0.3
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+40" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #define Y2555_PASS_FORWARD
            #pragma vertex Y2555Vert
            #pragma fragment Y2555FragForward
            #include_with_pragmas "Lib/Y2555ForwardPragmas.hlsl"
            #include "DecalSurface.hlsl"
            #include "Lib/Y2555LitPasses.hlsl"
            ENDHLSL
        }
    }
    Fallback Off
}
