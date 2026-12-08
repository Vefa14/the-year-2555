Shader "Y2555/Mirror"
{
    // Die Spiegel um das Zuhause: zeigen den Wald davor (Rundumbild je Aufnahmepunkt, auf eine Kugel um diesen Punkt
    // entzerrt), tragen ein feines Kantenlicht, solange sie fahren, und einen Lichtstreif, wenn der Chip erkannt wird.
    Properties
    {
        [NoScaleOffset] _Cube ("Spiegelbild", Cube) = "black" {}
        _CubePos ("Aufnahmepunkt", Vector) = (0, 0, 0, 0)
        _Proxy ("Abstand der gespiegelten Welt", Float) = 24
        _GroundY ("Höhe des Waldbodens", Float) = 0
        _Tint ("Tönung", Color) = (0.93, 0.96, 0.97, 1)
        _Dim ("Helligkeit", Range(0, 2)) = 0.92
        [HDR] _Edge ("Kantenlicht", Color) = (0.25, 1.7, 2.0, 1)
        _Move ("Bewegung", Range(0, 1)) = 0
        _Pulse ("Erkennungspuls", Range(0, 1)) = 0
        _Size ("Breite, Höhe", Vector) = (5.5, 13, 0, 0)
        _Ready ("Bild vorhanden", Range(0, 1)) = 0
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        #include "Lib/Y2555Common.hlsl"

        TEXTURECUBE(_Cube); SAMPLER(sampler_Cube);

        CBUFFER_START(UnityPerMaterial)
        float4 _CubePos;
        float4 _Tint;
        float4 _Edge;
        float4 _Size;
        float _Proxy;
        float _GroundY;
        float _Dim;
        float _Move;
        float _Pulse;
        float _Ready;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv : TEXCOORD0;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float2 uv : TEXCOORD2;
            UNITY_VERTEX_INPUT_INSTANCE_ID
            UNITY_VERTEX_OUTPUT_STEREO
        };

        Varyings Vert(Attributes v)
        {
            Varyings o;
            UNITY_SETUP_INSTANCE_ID(v);
            UNITY_TRANSFER_INSTANCE_ID(v, o);
            UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
            o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
            o.positionCS = TransformWorldToHClip(o.positionWS);
            o.normalWS = TransformObjectToWorldNormal(v.normalOS);
            o.uv = v.uv;
            return o;
        }
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 4.5
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_instancing

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 n = normalize(i.normalWS);
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                // große Scheiben sind nie ganz plan: sehr schwache, ruhige Welligkeit
                float3 side = normalize(cross(float3(0, 1, 0), n));
                float2 w = float2(ValueNoise3(i.positionWS * 0.31), ValueNoise3(i.positionWS * 0.31 + 17.0)) - 0.5;
                n = normalize(n + (side * w.x + float3(0, 1, 0) * w.y) * 0.011);
                float3 R = reflect(-V, n);
                // Entzerrung: die gespiegelte Welt liegt auf einer Kugel um den Aufnahmepunkt
                float3 rel = i.positionWS - _CubePos.xyz;
                float b = dot(rel, R);
                float c = dot(rel, rel) - _Proxy * _Proxy;
                float t = -b + sqrt(max(b * b - c, 0.0));
                // der Waldboden ist eine Ebene: Strahlen nach unten treffen ihn, bevor sie die Kugel erreichen
                if (R.y < -0.002) t = min(t, (_GroundY - i.positionWS.y) / R.y);
                float3 dir = rel + R * t;
                float3 refl = SAMPLE_TEXTURECUBE_LOD(_Cube, sampler_Cube, dir, 0).rgb;
                float2 suv = GetNormalizedScreenSpaceUV(i.positionCS);
                float3 sky = GlossyEnvironmentReflection(R, i.positionWS, 0.05, 1.0, suv) * float3(0.55, 0.7, 0.55);
                refl = lerp(sky, refl, _Ready);
                float ndv = saturate(dot(n, V));
                float3 col = refl * _Tint.rgb * _Dim * lerp(1.0, 1.06, pow(1.0 - ndv, 4.0));

                // Fuß: Schmutz und Feuchte dunkeln das Glas ab
                float h = i.uv.y * _Size.y;
                col *= 1.0 - saturate(1.0 - h / 0.45) * 0.4;

                // Kantenlicht während der Fahrt, Lichtstreif der Erkennung, feine Laufzeilen
                float edgeX = min(i.uv.x, 1.0 - i.uv.x) * _Size.x;
                float edgeTop = (1.0 - i.uv.y) * _Size.y;
                float edge = saturate(1.0 - edgeX / 0.04) + saturate(1.0 - edgeTop / 0.06);
                float band = saturate(1.0 - abs(i.uv.y - _Pulse) * _Size.y / 0.7) * step(0.002, _Pulse) * step(_Pulse, 0.998);
                float scan = (0.5 + 0.5 * sin(h * 7.0 - _Time.y * 13.0)) * 0.035;
                col += _Edge.rgb * (edge * _Move * 0.9 + band * 0.55 + scan * _Move);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragDepth
            #pragma target 4.5
            #pragma multi_compile_instancing
            half4 FragDepth(Varyings i) : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthNormals"
            Tags { "LightMode" = "DepthNormals" }
            ZWrite On
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment FragNormals
            #pragma target 4.5
            #pragma multi_compile_instancing
            half4 FragNormals(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
