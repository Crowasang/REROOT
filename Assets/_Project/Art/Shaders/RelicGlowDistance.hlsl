// 유물 빛 세기를 카메라와의 수평 거리로 줄인다(나무 빛 Shader_01_Purify, 빛기둥 Shader_03_RelicBeam이 같이 쓴다).
// 멀리서는 길잡이로 밝게, 가까이 가면 눈부시지 않게 은은하게. 수평 거리라 빛기둥 위쪽도 가까이에서는 같이 어두워진다.
#ifndef REROOT_RELIC_GLOW_DISTANCE_INCLUDED
#define REROOT_RELIC_GLOW_DISTANCE_INCLUDED

#define RELIC_GLOW_NEAR_DISTANCE 6.0
#define RELIC_GLOW_FAR_DISTANCE 40.0
#define RELIC_GLOW_NEAR_STRENGTH 0.1

half RelicGlowStrength(float3 positionWS)
{
    float d = distance(GetCameraPositionWS().xz, positionWS.xz);
    return lerp(RELIC_GLOW_NEAR_STRENGTH, 1.0, smoothstep(RELIC_GLOW_NEAR_DISTANCE, RELIC_GLOW_FAR_DISTANCE, d));
}

#endif
