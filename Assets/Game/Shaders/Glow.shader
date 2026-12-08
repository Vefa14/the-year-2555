Shader "Y2555/Glow"
{
    // Selbstleuchtende Flächen: Roboteraugen, Neonröhren, Warnlichter, Triebwerksglut.
    Properties
    {
        [HDR] _Color ("Farbe", Color) = (0.2, 2.4, 1.0, 1)
        _Rim ("Kern-Betonung", Range(0, 4)) = 1.2
        _Pulse ("Pulsieren", Range(0, 1)) = 0
        _PulseSpeed ("Puls-Tempo", Float) = 2
        _Flicker ("Flackern", Range(0, 1)) = 0
        _Intensity ("Stärke", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        #include "Lib/Y2555Common.hlsl"

        CBUFFER_START(UnityPerMaterial)
        float4 _Color;
        float _Rim;
        float _Pulse;
        float _PulseSpeed;
        float _Flicker;
        float _Intensity;
        CBUFFER_END

        struct Attributes
        {
            float4 positionOS : POSITION;
            float3 normalOS : NORMAL;
            float2 uv2 : TEXCOORD1;
            UNITY_VERTEX_INPUT_INSTANCE_ID
        };
        struct Varyings
        {
            float4 positionCS : SV_POSITION;
            float3 normalWS : TEXCOORD0;
            float3 positionWS : TEXCOORD1;
            float seed : TEXCOORD2;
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
            o.seed = v.uv2.y;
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
            #pragma multi_compile_instancing
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(i);
                float3 V = normalize(_WorldSpaceCameraPos - i.positionWS);
                float ndv = saturate(dot(normalize(i.normalWS), V));
                float core = lerp(1.0, pow(ndv, 1.5) * 1.6 + 0.25, saturate(_Rim * 0.5));
                float pulse = 1.0 - _Pulse * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed + i.seed * 40.0));
                float t = floor(_Time.y * 17.0);
                float flick = 1.0 - _Flicker * step(0.72, Hash21(float2(t, i.seed * 91.0))) * (0.45 + 0.55 * Hash21(float2(t * 1.7, 3.0)));
                return half4(_Color.rgb * _Intensity * core * pulse * flick, 1.0);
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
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
            #include_with_pragmas "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DOTS.hlsl"
            half4 FragNormals(Varyings i) : SV_Target { return half4(normalize(i.normalWS), 0); }
            ENDHLSL
        }
    }
    Fallback Off
}
