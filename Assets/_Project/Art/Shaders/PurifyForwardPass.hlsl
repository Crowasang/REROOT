#ifndef REROOT_PURIFY_FORWARD_PASS_INCLUDED
#define REROOT_PURIFY_FORWARD_PASS_INCLUDED

// 숲 정화: 숲 가운데에서 멀수록 보라로 물들이고, 정화 정도·엔딩 초록 원만큼 원래 색으로 돌린다.
// 식은 PurifyMath(C#)와 같다. 값은 ForestPurifier가 전역으로 넣고, 세기(_PurifyStrength)만 재질 값이다.
float4 _PurifyCenter;
float _PurifyPurity;
float _PurifyRingRadius;
float _PurifyRingEdge;
float _PurifyNear;
float _PurifyFar;
float4 _PurifyColor;

half3 PurifyAlbedo(half3 _albedo, float3 _positionWS)
{
    float _d = distance(_positionWS.xz, _PurifyCenter.xz);
    float _ring = _PurifyRingRadius <= 0 ? 1 : saturate((_d - _PurifyRingRadius) / max(_PurifyRingEdge, 0.001) + 1);
    float _c = saturate(lerp(_PurifyNear, 1, saturate(_d / max(_PurifyFar, 0.001))) * (1 - _PurifyPurity) * _ring * _PurifyStrength);
    float _lum = dot(_albedo, float3(0.299, 0.587, 0.114));
    return lerp(_albedo, _lum * _PurifyColor.rgb * 2.0, _c);
}

// LitForwardPass.hlsl의 LitPassFragment와 같고, 표면 albedo만 정화 색으로 물들인다.
void PurifyLitPassFragment(
    PurifyVaryings purifyInput
#ifdef _WORLD_TREE
    , bool isFront : SV_IsFrontFace
#endif
    , out half4 outColor : SV_Target0
#ifdef _WRITE_RENDERING_LAYERS
    , out uint outRenderingLayers : SV_Target1
#endif
)
{
    Varyings input = purifyInput.lit;
    UNITY_SETUP_INSTANCE_ID(input);
    UNITY_SETUP_STEREO_EYE_INDEX_POST_VERTEX(input);

#if defined(_PARALLAXMAP)
#if defined(REQUIRES_TANGENT_SPACE_VIEW_DIR_INTERPOLATOR)
    half3 viewDirTS = input.viewDirTS;
#else
    half3 viewDirWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
    half3 viewDirTS = GetViewDirectionTangentSpace(input.tangentWS, input.normalWS, viewDirWS);
#endif
    ApplyPerPixelDisplacement(viewDirTS, input.uv);
#endif

    SurfaceData surfaceData;
    InitializeStandardLitSurfaceData(input.uv, surfaceData);
    surfaceData.albedo = PurifyAlbedo(surfaceData.albedo, input.positionWS);

#ifdef LOD_FADE_CROSSFADE
    LODFadeCrossFade(input.positionCS);
#endif

    InputData inputData;
    InitializeInputData(input, surfaceData.normalTS, inputData);
#ifdef _WORLD_TREE
    WorldTreeSurface worldTree = ShadeWorldTree(input.positionWS, inputData.normalWS);
    inputData.normalWS = worldTree.normalWS;
    surfaceData.albedo *= _WorldTreeBark.w * lerp(1, 0.25 + 1.5 * worldTree.height, _WorldTreeBark.y);
#endif
    SETUP_DEBUG_TEXTURE_DATA(inputData, UNDO_TRANSFORM_TEX(input.uv, _BaseMap));

#if defined(_DBUFFER)
    ApplyDecalToSurfaceData(input.positionCS, surfaceData, inputData);
#endif

    InitializeBakedGIData(input, inputData);

    half4 color = UniversalFragmentPBR(inputData, surfaceData);
#ifdef _WORLD_TREE
    color.rgb = PaintWorldTreeCrack(color.rgb, worldTree, isFront);
    color.rgb = PaintWorldTreeOutline(color.rgb, input.positionWS, input.normalWS);
#endif
    // 안개는 재질 값만큼만(세계수는 덜 받는다)
    color.rgb = lerp(color.rgb, MixFog(color.rgb, inputData.fogCoord), _PurifyFogScale);
    // 맞은 나무 번쩍임: 정화 보라·안개를 다 칠한 뒤 덮어서 그늘·오염 속에서도 빨갛게 보인다.
    color.rgb = lerp(color.rgb, _HitFlash.rgb, saturate(_HitFlash.a));
    color.rgb = lerp(color.rgb, _TreeHitColor.rgb, saturate(purifyInput.hitFlash));
    color.a = OutputAlpha(color.a, IsSurfaceTypeTransparent(_Surface));

    outColor = color;

#ifdef _WRITE_RENDERING_LAYERS
    outRenderingLayers = EncodeMeshRenderingLayer();
#endif
}

#endif
