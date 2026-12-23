#ifndef REROOT_PURIFY_HIT_REACTION_INCLUDED
#define REROOT_PURIFY_HIT_REACTION_INCLUDED

// 맞은 나무의 번쩍임·흔들림. C#(TreeHitReactor)은 맞은 시각만 텍스처에 적고, 나머지는 여기서 시간으로 계산한다.
// 숲 격자는 한 칸에 한 그루라 나무 밑동 자리로 자기 픽셀을 찾는다(TreeHitMap.PixelOf와 같은 식). 재질의 _HitReact가 1인 나무만 읽는다.
TEXTURE2D(_TreeHitTimes);
// x: 1 / 나무 간격(0이면 끔), y: 번쩍임 시간, z: 흔들림 시간, w: 흔들림 거리(m)
float4 _TreeHitParams;
// rgb: 번쩍임 색, a: 세기
float4 _TreeHitColor;

#define TREE_HIT_MAP_MASK 127

struct PurifyVaryings
{
    Varyings lit;
    nointerpolation half hitFlash : TEXCOORD12;
};

PurifyVaryings PurifyLitPassVertex(Attributes input)
{
    PurifyVaryings output;
    half flash = 0;

    UNITY_BRANCH
    if (_HitReact > 0.5 && _TreeHitParams.x > 0)
    {
        UNITY_SETUP_INSTANCE_ID(input);
        float4x4 toWorld = GetObjectToWorldMatrix();
        float3 root = GetAbsolutePositionWS(float3(toWorld._m03, toWorld._m13, toWorld._m23));
        int2 cell = (int2)floor(root.xz * _TreeHitParams.x + 0.5) & TREE_HIT_MAP_MASK;
        float elapsed = _Time.y - LOAD_TEXTURE2D_LOD(_TreeHitTimes, cell, 0).r;

        // 맞는 순간 가장 세고, 처음엔 빨리 빠지다 끝에서 천천히 사라진다.
        float remain = 1 - saturate(elapsed / max(_TreeHitParams.y, 0.001));
        flash = _TreeHitColor.a * remain * remain;

        if (elapsed >= 0 && elapsed < _TreeHitParams.z)
        {
            // 바닥과 나란하게(XZ) 떤다. 나무마다 떠는 방향이 다르게 자리로 시작점을 흩는다.
            float phase = dot(root.xz, float2(12.99, 78.23));
            float2 shake = float2(sin(elapsed * 110 + phase), cos(elapsed * 87 + phase)) * _TreeHitParams.w;
            input.positionOS.xyz += TransformWorldToObjectDir(float3(shake.x, 0, shake.y), false);
        }
    }

    output.lit = LitPassVertex(input);
    output.hitFlash = flash;
    return output;
}

#endif
