using UnityEngine;

// 일꾼·플레이어 몸을 전용 레이어에 두고, 안개가 완전히 덮는 거리 너머에서는 카메라가 건너뛰게 한다.
// 카메라는 먼 세계수까지(3,200m) 보므로, 그냥 두면 안개에 묻힌 캐릭터도 매 프레임 뼈를 계산하고 그린다.
public static class CharacterCulling
{
    /// <summary>캐릭터 몸 레이어 번호(이름 없는 레이어). 몸에는 콜라이더가 없어 판정과 상관없다.</summary>
    public const int LAYER = 8;

    /// <summary>카메라가 이 거리(m, 화면 깊이) 너머의 캐릭터를 그리지 않게 한다.</summary>
    public static void Limit(Camera _camera, float _distance)
    {
        // 0인 레이어는 카메라의 원래 거리를 쓴다. URP는 화면 깊이로 재는데, 안개도 깊이로 덮이므로 덜 덮인 캐릭터가 사라지는 일은 없다.
        var _distances = new float[32];
        _distances[LAYER] = _distance;
        _camera.layerCullDistances = _distances;
    }

    /// <summary>몸과 그 아래 모든 오브젝트(꺼진 도끼 포함)를 캐릭터 레이어로 옮긴다.</summary>
    public static void Assign(Transform _body)
    {
        foreach (Transform _part in _body.GetComponentsInChildren<Transform>(true))
        {
            _part.gameObject.layer = LAYER;
        }
    }
}
