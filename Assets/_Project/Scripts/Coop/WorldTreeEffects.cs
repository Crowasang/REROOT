using UnityEngine;

// 세계수 파티클(모든 화면). 종류마다 하나를 자리만 옮기며 뿌린다(ParticleBurst).
// 먼지는 아주 커서 처음 그릴 때 끊길 수 있어 로딩 화면 뒤에서 한 번 그려 둔다.
public sealed class WorldTreeEffects : IWorldTreeEffects, IEffectWarmup
{
    // 잎이 나타나는 높이(맞은 자리에서 위로, m)
    private const float LEAF_HEIGHT = 7f;
    // 잎·먼지가 함께 떠 있을 수 있는 묶음 수
    private const int LEAF_BURSTS = 6;
    private const int DUST_BURSTS = 14;
    // 밑동 먼지: 둘레에 나누어 놓는 수와 거리(m)
    private const int BASE_POINTS = 5;
    private const float BASE_RADIUS = 55f;
    // 부딪힌 먼지: 쓰러진 줄기를 따라 놓는 수와 처음·끝 거리(m)
    private const int IMPACT_POINTS = 6;
    private const float IMPACT_FROM = 30f;
    private const float IMPACT_TO = 210f;
    // 부딪힌 먼지를 카메라 쪽으로 당기는 거리(m). 쓰러진 나무 앞을 가리며 퍼진다.
    private const float IMPACT_TOWARD_CAMERA = 45f;

    private readonly ParticleBurst _leaves;
    private readonly ParticleBurst _dust;

    public WorldTreeEffects(WorldTreeSettings _settings, WorldTreeView _view)
    {
        if (_settings.LeafPrefab == null || _settings.DustPrefab == null)
        {
            Debug.LogWarning("WorldTreeEffects: 잎·먼지 프리팹이 비어 있습니다. REROOT/Coop/Build World Tree Effects를 실행하세요.");
            return;
        }

        _leaves = new ParticleBurst(_settings.LeafPrefab, _view.transform, 1f, LEAF_BURSTS);
        _dust = new ParticleBurst(_settings.DustPrefab, _view.transform, 1f, DUST_BURSTS);
    }

    public void DropLeaves(Vector3 _point)
    {
        _leaves?.Play(_point + Vector3.up * LEAF_HEIGHT);
    }

    public void RaiseBaseDust(Vector3 _tree)
    {
        for (int i = 0; i < BASE_POINTS; i++)
        {
            _dust?.Play(_tree + Quaternion.Euler(0f, 360f * i / BASE_POINTS, 0f) * Vector3.forward * BASE_RADIUS);
        }
    }

    public void RaiseImpactDust(Vector3 _tree, Vector3 _direction)
    {
        Vector3 _start = _tree + Vector3.Cross(Vector3.up, _direction) * IMPACT_TOWARD_CAMERA;
        for (int i = 0; i < IMPACT_POINTS; i++)
        {
            _dust?.Play(_start + _direction * Mathf.Lerp(IMPACT_FROM, IMPACT_TO, i / (IMPACT_POINTS - 1f)));
        }
    }

    public void Warm(Vector3 _point, Vector3 _forward)
    {
        _leaves?.Play(_point);
        _dust?.Play(_point);
    }

    // 먼지는 몇 초씩 화면을 덮으므로 로딩 화면이 열리기 전에 지운다.
    public void EndWarm()
    {
        _leaves?.Clear();
        _dust?.Clear();
    }
}
