Shader "Y2555/Particle"
{
    // Partikel und Lichteffekte. Additiv (leuchtend) oder deckend (Rauch, Staub – nimmt das Umgebungslicht an).
    Properties
    {
        _MainTex ("Textur", 2D) = "white" {}
        [HDR] _Color ("Farbe", Color) = (1, 1, 1, 1)
        _Intensity ("Stärke", Float) = 1
        _Lit ("Vom Licht gefärbt", Range(0, 1)) = 0
        _Soft ("Weiche Überschneidung", Float) = 0.6
        [Enum(UnityEngine.Rendering.BlendMode)] _SrcBlend ("Quelle", Float) = 5
        [Enum(UnityEngine.Rendering.BlendMode)] _DstBlend ("Ziel", Float) = 1
    }
    SubShader
    {
        Tags { "RenderType" = "Transparent" "RenderPipeline" = "UniversalPipeline" "Queue" = "Transparent" "IgnoreProjector" = "True" }
        Blend [_SrcBlend] [_DstBlend]
        ZWrite Off
        Cull Off

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.5
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            #include "Lib/Y2555Common.hlsl"
            #include "Lib/Y2555Atmosphere.hlsl"

            TEXTURE2D(_MainTex);
            SAMPLER(sampler_MainTex);

            CBUFFER_START(UnityPerMaterial)
            float4 _MainTex_ST;
            float4 _Color;
            float _Intensity;
            float _Lit;
            float _Soft;
            float _SrcBlend;
            float _DstBlend;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };
            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float4 color : COLOR;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float4 screenPos : TEXCOORD2;
                UNITY_VERTEX_OUTPUT_STEREO
            };

            Varyings Vert(Attributes v)
            {
                Varyings o;
                UNITY_SETUP_INSTANCE_ID(v);
                UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);
                o.positionWS = TransformObjectToWorld(v.positionOS.xyz);
                o.positionCS = TransformWorldToHClip(o.positionWS);
                o.color = v.color;
                o.uv = v.uv * _MainTex_ST.xy + _MainTex_ST.zw;
                o.screenPos = ComputeScreenPos(o.positionCS);
                return o;
            }

            half4 Frag(Varyings i) : SV_Target
            {
                UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
                float4 tex = SAMPLE_TEXTURE2D(_MainTex, sampler_MainTex, i.uv);
                float4 c = tex * i.color * _Color;
                c.rgb *= _Intensity;

                // weich in Geometrie eintauchen
                if (_Soft > 0.001)
                {
                    float2 suv = i.screenPos.xy / i.screenPos.w;
                    float scene = LinearEyeDepth(SampleSceneDepth(suv), _ZBufferParams);
                    c.a *= saturate((scene - i.screenPos.w) / _Soft);
                }

                if (_Lit > 0.001)
                {
                    Light l = GetMainLight();
                    float3 light = SampleSH(float3(0, 1, 0)) * 1.2 + l.color * 0.45;
                    c.rgb = lerp(c.rgb, c.rgb * light, _Lit);
                }

                float tr = AtmosphereTransmittance(i.positionWS, _WorldSpaceCameraPos);
                if (_DstBlend < 1.5)
                {
                    // additiv
                    c.rgb *= c.a * tr;
                    return half4(c.rgb, 1.0);
                }
                float3 fog = FogInscatterColor(normalize(i.positionWS - _WorldSpaceCameraPos));
                c.rgb = lerp(fog, c.rgb, tr);
                return c;
            }
            ENDHLSL
        }
    }
    Fallback Off
}
