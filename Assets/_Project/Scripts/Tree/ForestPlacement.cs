using UnityEngine;

// seed와 자리 번호만으로 한 그루의 배치를 계산한다. 저장도 전송도 없이 모든 컴퓨터에서 같은 숲이 나온다.
// 난수 상태를 쓰지 않는 정수 해시라 어떤 순서로, 몇 번을 물어도 같은 답이다.
public static class ForestPlacement
{
    private const int SALT_RADIUS = 1;
    private const int SALT_ANGLE = 2;
    private const int SALT_YAW = 3;
    private const int SALT_SCALE = 4;
    private const int SALT_CORRUPTION = 5;

    public static TreePlacement Place(
        ForestGrid _grid,
        int _seed,
        int _slot,
        float _jitter,
        float _baseScale,
        float _scaleVariation,
        float _secondaryRatio,
        float _borderWobble)
    {
        // 칸 중심에서 원 안으로 흔든다. 칸 밖으로 나가 옆 나무와 겹치지 않게 간격 절반으로 막는다.
        float _maxJitter = Mathf.Min(_jitter, _grid.Spacing * 0.5f);
        float _radius = Mathf.Sqrt(Unit(_seed, _slot, SALT_RADIUS)) * _maxJitter;
        float _angle = Unit(_seed, _slot, SALT_ANGLE) * Mathf.PI * 2f;
        Vector2 _cell = _grid.CellCenter(_slot);
        Vector3 _position = new(_cell.x + Mathf.Cos(_angle) * _radius, 0f, _cell.y + Mathf.Sin(_angle) * _radius);

        float _yaw = Unit(_seed, _slot, SALT_YAW) * 360f;
        float _scale = _baseScale * (1f + (Unit(_seed, _slot, SALT_SCALE) * 2f - 1f) * _scaleVariation);
        bool _isSecondary = StageTreePicker.IsSecondary(_position, _grid.Area, _secondaryRatio, _borderWobble, _seed);

        return new TreePlacement(_position, _yaw, _scale, _isSecondary);
    }

    /// <summary>seed·자리·용도(salt)로 정해지는 32비트 해시. 같은 입력이면 어느 컴퓨터에서든 같다.</summary>
    public static uint Hash(int _seed, int _slot, int _salt)
    {
        unchecked
        {
            uint _h = (uint)_seed * 0x9E3779B1u;
            _h ^= (uint)_slot * 0x85EBCA77u;
            _h = (_h << 13) | (_h >> 19);
            _h ^= (uint)_salt * 0xC2B2AE3Du;

            // murmur3 마무리 섞기: 비슷한 입력도 결과가 고르게 퍼진다.
            _h ^= _h >> 16;
            _h *= 0x85EBCA6Bu;
            _h ^= _h >> 13;
            _h *= 0xC2B2AE35u;
            _h ^= _h >> 16;
            return _h;
        }
    }

    /// <summary>나무마다 정해진 0~1 값. 오염 단계 경계에서 두 종류를 섞는 데 쓴다.</summary>
    public static float CorruptionRoll(int _seed, int _slot)
    {
        return Unit(_seed, _slot, SALT_CORRUPTION);
    }

    // 0 이상 1 미만
    private static float Unit(int _seed, int _slot, int _salt)
    {
        return (Hash(_seed, _slot, _salt) >> 8) * (1f / 16777216f);
    }
}
