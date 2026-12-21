using UnityEngine;

// 내 근처에 꺼내 놓은 나무 한 그루의 겉모습. 체력·판정은 숲(IForest)이 번호로 맡고, 이 오브젝트는 보이기만 한다.
// TreeSpawner가 풀에서 꺼내 Bind로 번호·종류·남은 체력을 맞추고, 숲이 맞았다고 알리면 PlayHit을 부른다. 쓰러지면 바로 풀로 돌아가고 튀는 모습은 TreePopRenderer가 그린다.
// 콜라이더는 플레이어가 베지 않고 걸어서 지나가지 못하게 막는 용도로만 남는다.
// 나무 종류를 늘릴 때는 이 클래스를 상속하고, 특별한 연출이 필요하면 OnDamaged를 재정의한다.
public abstract class Trees : MonoBehaviour
{
    [SerializeField] private Collider _collider;
    [SerializeField] private TreeView _view;

    [Header("상태")]
    [SerializeField, ReadOnly] private int _index = -1;
    [SerializeField, ReadOnly] private TreeData _data;
    [SerializeField, ReadOnly] private int _currentHp;
    [SerializeField, ReadOnly] private int _maxHp = 1;

    public int Index => _index;
    public TreeData Data => _data;
    public int CurrentHp => _currentHp;

    /// <summary>
    /// 풀에서 꺼낼 때마다 부른다. 숲의 번호·종류·남은 체력으로 맞추고 처음 모습으로 되돌린다.
    /// maxHp는 거리 배율을 곱한 최대 체력(IForest.MaxHpFor), 0 이하면 나무 체력 그대로.
    /// </summary>
    public virtual void Bind(int _index, TreeData _data, int _hp, int _maxHp = 0)
    {
        this._index = _index;
        this._data = _data;
        this._maxHp = _maxHp > 0 ? _maxHp : Mathf.Max(1, _data.MaxHp);
        _currentHp = Mathf.Clamp(_hp, 0, this._maxHp);
        _collider.enabled = true;
        _view.ResetView();
    }

    /// <summary>맞은 흔들림. 숲이 이미 체력을 깎았으므로 여기서는 보이는 체력만 맞춘다.</summary>
    public void PlayHit(int _damage)
    {
        _currentHp = Mathf.Max(0, _currentHp - _damage);
        OnDamaged();
    }

    // 맞았지만 아직 서 있을 때의 반응
    protected virtual void OnDamaged()
    {
        _view.PlayHit((float)_currentHp / _maxHp);
    }
}
