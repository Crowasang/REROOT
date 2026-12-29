#ifndef REROOT_PURIFY_WORLD_TREE_INCLUDED
#define REROOT_PURIFY_WORLD_TREE_INCLUDED

// 세계수만(_WORLD_TREE): 300m로 키운 모델이라 원래 텍스처가 가까이서 뭉개져, 반복되는 껍질 결을 덧그리고 그 위에 빛나는 금을 그린다.
// 쓰러질 때는 같은 모양 둘을 서로 다른 쪽만 남겨 그린다(_WorldTreeCut.x: 1 = 밑동과 뿌리, -1 = 꺾인 줄기). 꺾인 속은 금과 같은 빛이다.
// 자리는 모델 기준이라 나무가 기울어도 껍질·금이 따라간다. 모델은 위쪽이 z축이고 높이가 1이다.
#ifdef _WORLD_TREE

TEXTURE2D(_BarkMap); SAMPLER(sampler_BarkMap);
TEXTURE2D(_CrackMap); SAMPLER(sampler_CrackMap);

// 가까이서 보이는 작은 결은 큰 결의 이만큼 촘촘하다.
#define BARK_FINE 3.7
// 금 그림의 거리 1 = 3m, 굵기 1 = 0.6m
#define CRACK_DISTANCE 3.0
#define CRACK_WIDTH 0.6
// 금 그림을 그린 둘레의 반지름(m). 이보다 바깥 뿌리는 그림이 옆으로 늘어나므로 그만큼 가늘게 되돌린다.
#define CRACK_RADIUS 60.0
// 꺾인 단면으로 보는 반지름(m)
#define CUT_FACE_RADIUS 52.0
// 꺾인 자리에서 이 높이(m)까지만 속이 빛난다. 더 위의 얇은 잎·가지 뒷면은 겉과 똑같이 칠한다.
#define CUT_GLOW_HEIGHT 26.0

struct WorldTreeSurface
{
    half height;      // 껍질 높이(0 틈 ~ 1 겉)
    half3 normalWS;   // 결만큼 기운 방향
    half core;        // 금 안쪽(빛나는 곳)
    half rim;         // 금 가장자리(그을린 곳)
    half halo;        // 금 둘레에 번지는 빛
    half inside;      // 꺾인 단면 너머로 보이는 속인지(0/1)
    half ring;        // 단면의 나이테(0~1)
    half cutNear;     // 꺾인 자리에 가까운 정도(0~1)
};

// 세 방향에서 비춘 껍질. x 높이, yzw 모델 기준 기울기
half4 SampleBark(float3 p, half3 w, float scale)
{
    half3 a = SAMPLE_TEXTURE2D(_BarkMap, sampler_BarkMap, p.yz * scale).rgb;
    half3 b = SAMPLE_TEXTURE2D(_BarkMap, sampler_BarkMap, p.xz * scale).rgb;
    half3 c = SAMPLE_TEXTURE2D(_BarkMap, sampler_BarkMap, p.xy * scale).rgb;
    half2 na = a.yz * 2 - 1, nb = b.yz * 2 - 1, nc = c.yz * 2 - 1;
    half h = a.x * w.x + b.x * w.y + c.x * w.z;
    return half4(h, half3(0, na) * w.x + half3(nb.x, 0, nb.y) * w.y + half3(nc, 0) * w.z);
}

// 삐죽삐죽 꺾인 선 위(줄기)와 아래(밑동) 가운데 그리지 않을 쪽을 버린다.
void CutWorldTree(float3 p, half height)
{
    if (_WorldTreeCut.x == 0)
    {
        return;
    }

    float up = p.z - _WorldTreeShape.y;
    float angle = atan2(p.y, p.x);
    float edge = _WorldTreeCut.y + sin(angle * 5) * 2.5 + sin(angle * 13 + 1) * 1.5 + (height - 0.5) * 9;
    bool isRoot = up < edge || (dot(p.xy, p.xy) > _WorldTreeCut.z * _WorldTreeCut.z && up < _WorldTreeCut.w);
    clip(isRoot == (_WorldTreeCut.x > 0) ? 1 : -1);
}

WorldTreeSurface ShadeWorldTree(float3 positionWS, half3 normalWS)
{
    WorldTreeSurface s;
    float3 p = TransformWorldToObject(positionWS) * _WorldTreeShape.x;
    half3 n = TransformWorldToObjectNormal(normalWS);
    half3 w = pow(abs(n), 4);
    w /= max(w.x + w.y + w.z, 0.001);

    half4 bark = SampleBark(p, w, _WorldTreeBark.x);
    half4 fine = SampleBark(p, w, _WorldTreeBark.x * BARK_FINE);
    s.height = bark.x * 0.62 + fine.x * 0.38;
    half3 slope = (bark.yzw + fine.yzw * 0.6) * _WorldTreeBark.z;
    s.normalWS = normalize(normalWS + TransformObjectToWorldDir(slope, false) / max(_WorldTreeShape.x, 0.001));

    CutWorldTree(p, s.height);

    // 꺾인 단면: 눈에서 이 점까지 오는 길이 자른 높이를 나무 안쪽에서 지나면 속이다. 지나는 자리로 나이테를 그려 막힌 단면처럼 보인다.
    s.inside = 0;
    s.ring = 0;
    s.cutNear = 1 - smoothstep(CUT_GLOW_HEIGHT * 0.5, CUT_GLOW_HEIGHT, abs(p.z - _WorldTreeShape.y - _WorldTreeCut.y));
    if (_WorldTreeCut.x != 0)
    {
        float3 eye = TransformWorldToObject(GetCameraPositionWS()) * _WorldTreeShape.x;
        float plane = _WorldTreeShape.y + _WorldTreeCut.y;
        float t = (plane - eye.z) / (abs(p.z - eye.z) < 0.001 ? 0.001 : p.z - eye.z);
        float2 q = lerp(eye.xy, p.xy, t);
        float r = length(q);
        s.inside = t > 0 && t < 1 && r < CUT_FACE_RADIUS;
        s.ring = 0.5 + 0.5 * sin(r * 0.85 + sin(atan2(q.y, q.x) * 5) * 0.9);
    }

    s.core = 0;
    s.rim = 0;
    s.halo = 0;
    // 아직 금이 없으면(세계수를 치기 전, 게임 거의 내내) 아래 계산을 건너뛴다. 기울기(ddx·ddy)는 갈림길 안에서 잴 수 없어 먼저 잰다.
    float3 px = ddx(p), py = ddy(p);
    half pixel = length(float2(ddx(positionWS.x), ddy(positionWS.y)));
    UNITY_BRANCH
    if (_WorldTreeCrack.x > 0)
    {
        // 금: 나무 둘레(각도) x 땅에서부터의 높이. 각도가 한 바퀴 도는 자리에서 밉맵이 튀지 않게 기울기를 직접 넣는다.
        float up = (p.z - _WorldTreeShape.y) / _WorldTreeShape.z;
        float2 uv = float2(atan2(p.y, p.x) * INV_TWO_PI, up);
        float r2 = max(dot(p.xy, p.xy), 1.0);
        float2 gx = float2((p.x * px.y - p.y * px.x) / r2 * INV_TWO_PI, px.z / _WorldTreeShape.z);
        float2 gy = float2((p.x * py.y - p.y * py.x) / r2 * INV_TWO_PI, py.z / _WorldTreeShape.z);
        half3 crack = SAMPLE_TEXTURE2D_GRAD(_CrackMap, sampler_CrackMap, uv, gx, gy).rgb;

        // 뻗는 끝은 가늘어지고, 하얗게 밝아지면 더 벌어진다. 껍질 결을 따라 가장자리가 들쭉날쭉하다.
        half alive = saturate((_WorldTreeCrack.x * 1.04 - crack.g) / 0.05) * step(up, 1);
        half d = crack.r * CRACK_DISTANCE * clamp(sqrt(r2) / CRACK_RADIUS, 1, 3) + (s.height - 0.5) * 0.28;
        half width = crack.b * CRACK_WIDTH * alive * (0.3 + 0.2 * _WorldTreeCrack.x + 0.5 * _WorldTreeCrack.y);
        half soft = max(width * 0.45, pixel + 0.01);
        s.core = (1 - smoothstep(width - soft, width + soft * 0.35, d)) * saturate(alive * 3);
        s.rim = (1 - smoothstep(width, width * 2.4 + 0.12, d)) * alive;
        s.halo = exp2(-max(d - width, 0) * 2.2) * alive;
    }

    return s;
}

// 빛·그림자를 다 칠한 뒤 금을 덮는다.
half3 PaintWorldTreeCrack(half3 color, WorldTreeSurface s, bool isFront)
{
    // 뒷면과 단면은 꺾였을 때만 보인다: 속이 빛으로 차 있다.
    if (s.inside > 0)
    {
        return _CrackGlowColor.rgb * (0.2 + 0.07 * s.ring);
    }

    if (!isFront)
    {
        return lerp(color * 0.5, _CrackGlowColor.rgb * 0.2, s.cutNear);
    }

    half3 light = lerp(_CrackColor.rgb, _CrackGlowColor.rgb, _WorldTreeCrack.y) * (0.45 + 0.55 * max(_WorldTreeCrack.x, _WorldTreeCrack.y));
    color *= 1 - 0.7 * s.rim;
    color += light * s.halo * (0.07 + 0.03 * _WorldTreeCrack.y);
    return lerp(color, light * (0.6 + 0.7 * s.height), s.core);
}

// 벨 수 있을 때 가까이 가면 뿌리가 땅과 만나는 자리를 따라 빛나는 선을 그린다(뿌리와 땅이 둘 다 보라색이라).
// _WorldTreeOutline: x 선 굵기(m), y 다 보이는 거리(m), z 안 보이기 시작하는 거리(m), w 켜짐. 멀거나 꺼져 있으면 아무 계산도 하지 않는다.
half3 PaintWorldTreeOutline(half3 color, float3 positionWS, half3 normalWS)
{
    float3 toEye = GetCameraPositionWS() - positionWS;
    float distance2 = dot(toEye, toEye);
    UNITY_BRANCH
    if (_WorldTreeOutline.w > 0 && distance2 < _WorldTreeOutline.z * _WorldTreeOutline.z)
    {
        // 땅과 만나는 선. 비스듬한 뿌리에서도 굵기가 비슷하게 높이를 기울기로 나눈다.
        half3 n = normalize(normalWS);
        float up = max(positionWS.y - TransformObjectToWorld(float3(0, 0, 0)).y - _WorldTreeShape.y, 0) / max(length(n.xz), 0.25);
        half ground = 1 - smoothstep(_WorldTreeOutline.x * 0.6, _WorldTreeOutline.x, up);
        half glow = exp2(-up / _WorldTreeOutline.x) * 0.2;
        half near = 1 - smoothstep(_WorldTreeOutline.y, _WorldTreeOutline.z, sqrt(distance2));
        color += _OutlineColor.rgb * (saturate(ground + glow) * near * _WorldTreeOutline.w);
    }

    return color;
}

#endif
#endif
