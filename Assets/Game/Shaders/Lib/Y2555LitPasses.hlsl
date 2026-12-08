#ifndef Y2555_LIT_PASSES_INCLUDED
#define Y2555_LIT_PASSES_INCLUDED

// Erwartet vom einbindenden Shader:
//   void Y2555_Vertex(inout Attributes v, inout float3 positionWS);
//   void Y2555_Surface(Varyings i, bool frontFace, inout Y2555Surface s);

#if defined(Y2555_PASS_SHADOW)
float3 _LightDirection;
float3 _LightPosition;
#endif

Varyings Y2555Vert(Attributes v)
{
    Varyings o = (Varyings)0;
    UNITY_SETUP_INSTANCE_ID(v);
    UNITY_TRANSFER_INSTANCE_ID(v, o);
    UNITY_INITIALIZE_VERTEX_OUTPUT_STEREO(o);

#if defined(Y2555_PRE_VERTEX)
    Y2555_PreVertex(v);
#endif
    float3 positionWS = TransformObjectToWorld(v.positionOS.xyz);
    Y2555_Vertex(v, positionWS);

    float3 normalWS = TransformObjectToWorldNormal(v.normalOS);
    float3 tangentWS = TransformObjectToWorldDir(v.tangentOS.xyz);

    o.positionWS = positionWS;
    o.normalWS = normalWS;
    o.tangentWS = float4(tangentWS, v.tangentOS.w * GetOddNegativeScale());
    o.uv = float4(v.uv, v.uv2);
    o.positionOS = v.positionOS.xyz;
    o.normalOS = v.normalOS;
    o.color = v.color;

#if defined(Y2555_PASS_SHADOW)
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
        float3 lightDirectionWS = normalize(_LightPosition - positionWS);
    #else
        float3 lightDirectionWS = _LightDirection;
    #endif
    float4 positionCS = TransformWorldToHClip(ApplyShadowBias(positionWS, normalWS, lightDirectionWS));
    positionCS = ApplyShadowClamping(positionCS);
    o.positionCS = positionCS;
#else
    o.positionCS = TransformWorldToHClip(positionWS);
#endif
    return o;
}

Y2555Surface Y2555EvalSurface(Varyings i, bool frontFace)
{
    Y2555Surface s = DefaultSurface(i);
#if !defined(Y2555_NO_BACKFACE_FLIP)
    if (!frontFace) s.normalWS = -s.normalWS;
#endif
    Y2555_Surface(i, frontFace, s);
    return s;
}

#if defined(Y2555_PASS_FORWARD)
half4 Y2555FragForward(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);

    Y2555Surface s = Y2555EvalSurface(i, frontFace);
    if (s.clipThreshold >= 0.0) clip(s.alpha - s.clipThreshold);

    InputData inputData = (InputData)0;
    inputData.positionWS = i.positionWS;
    inputData.positionCS = i.positionCS;
    inputData.normalWS = normalize(s.normalWS);
    inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(i.positionWS);
    inputData.shadowCoord = TransformWorldToShadowCoord(i.positionWS);
    inputData.fogCoord = 0;
    inputData.vertexLighting = half3(0, 0, 0);
    inputData.bakedGI = SampleSH(inputData.normalWS);
    inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(i.positionCS);
    inputData.shadowMask = half4(1, 1, 1, 1);

    SurfaceData surfaceData = (SurfaceData)0;
    surfaceData.albedo = s.albedo;
    surfaceData.metallic = s.metallic;
    surfaceData.specular = half3(0, 0, 0);
    surfaceData.smoothness = s.smoothness;
    surfaceData.occlusion = s.occlusion;
    surfaceData.emission = s.emission;
    surfaceData.alpha = s.alpha;
    surfaceData.clearCoatMask = 0;
    surfaceData.clearCoatSmoothness = 0;
    surfaceData.normalTS = half3(0, 0, 1);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);

#if defined(Y2555_TRANSPARENT)
    color.rgb = ApplyAtmosphereSimple(color.rgb, i.positionWS, _WorldSpaceCameraPos);
#endif
    return color;
}
#endif

#if defined(Y2555_PASS_SHADOW) || defined(Y2555_PASS_DEPTH)
half4 Y2555FragDepth(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    #if defined(Y2555_ALPHACLIP)
    Y2555Surface s = Y2555EvalSurface(i, frontFace);
    if (s.clipThreshold >= 0.0) clip(s.alpha - s.clipThreshold);
    #endif
    return 0;
}
#endif

#if defined(Y2555_PASS_DEPTHNORMALS)
half4 Y2555FragDepthNormals(Varyings i, bool frontFace : SV_IsFrontFace) : SV_Target
{
    UNITY_SETUP_INSTANCE_ID(i);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(i);
    #if defined(Y2555_ALPHACLIP) || defined(Y2555_DETAIL_NORMALS)
    Y2555Surface s = Y2555EvalSurface(i, frontFace);
    if (s.clipThreshold >= 0.0) clip(s.alpha - s.clipThreshold);
    float3 n = normalize(s.normalWS);
    #else
    float3 n = normalize(i.normalWS);
    #if !defined(Y2555_NO_BACKFACE_FLIP)
    if (!frontFace) n = -n;
    #endif
    #endif
    return half4(n, 0.0);
}
#endif

#endif
