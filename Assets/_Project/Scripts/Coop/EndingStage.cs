using System.Collections.Generic;
using UnityEngine;

// 엔딩 연출 자리 계산(순수 계산). "정면" = 분쇄기 정면 방향 = 카메라가 있는 쪽. 세계수는 그 반대쪽(뒤)에 보인다.
public static class EndingStage
{
    // 이보다 가까우면(m) 이미 누가 선 자리로 본다.
    private const float SPOT_GAP = 0.8f;

    /// <summary>씨앗을 심는 자리: 분쇄기 옆 땅 위</summary>
    public static Vector3 PlantPoint(Vector3 _grinder, Vector3 _grinderFront, EndingSettings _settings)
    {
        Vector3 _front = Flat(_grinderFront);
        Vector3 _right = Vector3.Cross(Vector3.up, _front);
        Vector3 _point = _grinder + _front * _settings.PlantForward + _right * _settings.PlantSide;
        return new Vector3(_point.x, 0f, _point.z);
    }

    /// <summary>심는 사람이 멈춰 서서 심는 곳: 정면(카메라)을 보고 꿇어 앉았을 때 오른손이 씨앗 자리 땅에 닿게, 심는 자리에서 뒤·왼쪽으로 물러난 곳</summary>
    public static Vector3 PlanterStand(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        Vector3 _front = Flat(_grinderFront);
        Vector3 _right = Vector3.Cross(Vector3.up, _front);
        return _plant - _front * _settings.PlanterStandOff - _right * _settings.PlanterStandSide;
    }

    /// <summary>심는 사람이 바라볼 점: 늘 정면(카메라 쪽). 씨앗 쪽으로 몸을 돌리면 손이 닿는 곳이 어긋난다.</summary>
    public static Vector3 PlanterLook(Vector3 _position, Vector3 _grinderFront)
    {
        return _position + Flat(_grinderFront);
    }

    /// <summary>심는 사람이 걸어오기 시작하는 곳(멈출 곳에서 걷는 거리만큼 뒤)</summary>
    public static Vector3 PlanterStart(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        return PlanterStand(_plant, _grinderFront, _settings) - Flat(_grinderFront) * _settings.WalkDistance;
    }

    /// <summary>심는 사람이 무릎 꿇으며 도끼를 내려놓는 곳: 꿇는 곳 오른쪽 땅 위(심는 동안 두 손이 비게)</summary>
    public static Vector3 GroundAxeSpot(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        Vector3 _right = Vector3.Cross(Vector3.up, Flat(_grinderFront));
        Vector3 _spot = PlanterStand(_plant, _grinderFront, _settings) + _right * _settings.GroundAxeSide;
        return new Vector3(_spot.x, 0f, _spot.z);
    }

    /// <summary>_first 자리부터 차례로 보아 _others(다른 플레이어 자리)와 겹치지 않는 첫 번호. 모두 찼으면 _first.</summary>
    public static int FreeWatcherIndex(Vector3 _plant, Vector3 _grinderFront, int _first, IReadOnlyList<Vector3> _others, EndingSettings _settings)
    {
        int _count = _settings.WatcherAngles == null ? 0 : _settings.WatcherAngles.Length;
        for (int i = 0; i < _count; i++)
        {
            int _index = (_first + i) % _count;
            Vector3 _spot = WatcherSpot(_plant, _grinderFront, _index, _settings);
            bool _isTaken = false;
            foreach (Vector3 _other in _others)
            {
                Vector3 _gap = _other - _spot;
                _gap.y = 0f;
                _isTaken |= _gap.magnitude < SPOT_GAP;
            }

            if (!_isTaken)
            {
                return _index;
            }
        }

        return _first;
    }

    /// <summary>지켜보는 사람 자리: 심는 자리 뒤쪽 반원(카메라에 보이게), 순서대로 각도를 쓰고 넘치면 처음부터.</summary>
    public static Vector3 WatcherSpot(Vector3 _plant, Vector3 _grinderFront, int _index, EndingSettings _settings)
    {
        float[] _angles = _settings.WatcherAngles;
        float _angle = _angles == null || _angles.Length == 0 ? 0f : _angles[Mathf.Abs(_index) % _angles.Length];
        Vector3 _behind = Quaternion.AngleAxis(_angle, Vector3.up) * -Flat(_grinderFront);
        return _plant + _behind * _settings.WatcherRadius;
    }

    public static Vector3 CameraStart(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        return _plant + Flat(_grinderFront) * _settings.CameraStartBack + Vector3.up * _settings.CameraStartHeight;
    }

    public static Vector3 CameraStartLook(Vector3 _plant, EndingSettings _settings)
    {
        return _plant + Vector3.up * _settings.CameraLookHeight;
    }

    public static Vector3 CameraEnd(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        return _plant + Flat(_grinderFront) * _settings.CameraEndBack + Vector3.up * _settings.CameraEndHeight;
    }

    public static Vector3 CameraEndLook(Vector3 _plant, Vector3 _grinderFront, EndingSettings _settings)
    {
        return _plant - Flat(_grinderFront) * _settings.CameraEndLookAhead;
    }

    /// <summary>초록 물결 끝 반지름: 숲 가장 먼 모서리와 세계수 너머(안개 반지름)까지 다 덮는다.</summary>
    public static float RingEndRadius(Bounds _forestArea, Vector3 _center, Vector3 _worldTree, float _mistRadius)
    {
        float _corner = 0f;
        foreach (float _x in new[] { _forestArea.min.x, _forestArea.max.x })
        {
            foreach (float _z in new[] { _forestArea.min.z, _forestArea.max.z })
            {
                _corner = Mathf.Max(_corner, new Vector2(_x - _center.x, _z - _center.z).magnitude);
            }
        }

        float _tree = new Vector2(_worldTree.x - _center.x, _worldTree.z - _center.z).magnitude + _mistRadius;
        return Mathf.Max(_corner, _tree);
    }

    private static Vector3 Flat(Vector3 _direction)
    {
        Vector3 _flat = new(_direction.x, 0f, _direction.z);
        return _flat.sqrMagnitude > 1e-6f ? _flat.normalized : Vector3.forward;
    }
}
