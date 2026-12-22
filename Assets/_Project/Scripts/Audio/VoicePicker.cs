// 위치 소리 채널을 돌려 쓰는 순서(순수 계산). 자리를 지켜야 하는 긴 소리(스킬)는 끝날 때까지 건너뛴다.
// 채널은 새 소리의 위치로 옮겨 가므로, 건너뛰지 않으면 나무가 한꺼번에 쓰러질 때 앞선 소리가 먼 나무로 끌려가 묻힌다.
public sealed class VoicePicker
{
    private readonly float[] _heldUntil;
    private int _next;

    public VoicePicker(int _count)
    {
        _heldUntil = new float[_count];
    }

    /// <summary>쓸 채널 번호. holdSeconds가 0보다 크면 그동안 다른 소리가 이 채널을 쓰지 않는다. 모두 지키는 중이면 순서대로 뺏는다.</summary>
    public int Take(float _now, float _holdSeconds)
    {
        int _picked = _next;
        for (int i = 0; i < _heldUntil.Length; i++)
        {
            int _index = (_next + i) % _heldUntil.Length;
            if (_now >= _heldUntil[_index])
            {
                _picked = _index;
                break;
            }
        }

        _heldUntil[_picked] = _now + _holdSeconds;
        _next = (_picked + 1) % _heldUntil.Length;
        return _picked;
    }
}
