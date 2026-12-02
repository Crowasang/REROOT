using System.Collections.Generic;
using UnityEngine;

// 대미지 숫자 가짜 뷰. 받은 호출을 기록한다.
internal sealed class FakeDamageNumberView : IDamageNumberView
{
    public readonly List<(Vector3 position, int amount, bool isCritical)> Shown = new();

    public void Show(Vector3 _worldPosition, int _amount, bool _isCritical) => Shown.Add((_worldPosition, _amount, _isCritical));
}
