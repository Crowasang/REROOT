using UnityEngine;

// 숲 북쪽 너머의 세계수와 둘레 보라 안개 덩어리(CoopScene의 WorldTree). 자리·크기는 WorldTreePresenter가 정한다.
// 모델은 높이 1m(바닥 중심이 원점)로 들어와 _model 크기 = 높이, 안개 덩어리는 지름 1 구라 _mist 크기 = 반지름 × 2.
// 다 베기 전에는 짙은 안개 속 보이지 않는 벽(북쪽 벽 가운데)이 막고, 다 베면 안개와 함께 열린다.
// 세계수 땅과 둘레의 보이지 않는 벽(_zone)과 빛나는 표시(_mark)는 씬에 안개 반지름 150m·묻는 깊이 25m에 맞춰 놓았다.
public class WorldTreeView : MonoBehaviour
{
    [Tooltip("세계수 모델의 부모(크기 = 높이).")]
    [SerializeField] private Transform _model;

    [Tooltip("보라 안개 덩어리의 부모(크기 = 지름).")]
    [SerializeField] private Transform _mist;

    [Tooltip("북쪽 벽 가운데. 안개 속 보이지 않는 벽으로, 숲을 다 베면 꺼진다.")]
    [SerializeField] private Collider _mistWall;

    [Tooltip("정면 눈높이 몸통의 빛나는 상처 자국. 숲을 다 벤 뒤에만 보이고, 이 근처를 쳐야 맞는다.")]
    [SerializeField] private Transform _mark;

    [Tooltip("세계수 땅과 둘레의 보이지 않는 벽.")]
    [SerializeField] private Transform _zone;

    public Vector3 Position => transform.position;
    public Transform ModelRoot => _model;
    public Transform MistRoot => _mist;
    public Transform ZoneRoot => _zone;
    public Vector3 MarkPosition => _mark != null ? _mark.position : transform.position;
    public Renderer[] ModelRenderers => _model.GetComponentsInChildren<Renderer>(true);
    public Renderer[] MistRenderers => _mist.GetComponentsInChildren<Renderer>(true);

    /// <summary>세계수를 자리에 세우고 높이·안개 반지름에 맞춘다. 모델은 뿌리가 땅에 닿게 묻는다(부딪힘은 모델 모양 그대로 MeshCollider).</summary>
    public void Place(Vector3 _position, float _height, float _mistRadius, float _sinkDepth)
    {
        transform.position = _position;
        _model.localScale = Vector3.one * _height;
        _model.localPosition = Vector3.down * _sinkDepth;
        _mist.localScale = Vector3.one * (_mistRadius * 2f);
    }

    public void SetMarkVisible(bool _isVisible)
    {
        if (_mark == null)
        {
            return;
        }

        foreach (Renderer _renderer in _mark.GetComponentsInChildren<Renderer>(true))
        {
            _renderer.enabled = _isVisible;
        }
    }

    public void SetMistVisible(bool _isVisible)
    {
        foreach (Renderer _renderer in MistRenderers)
        {
            _renderer.enabled = _isVisible;
        }
    }

    /// <summary>안개 속 보이지 않는 벽을 연다(숲을 다 벤 뒤).</summary>
    public void SetPassable(bool _isPassable)
    {
        if (_mistWall != null)
        {
            _mistWall.enabled = !_isPassable;
        }
    }
}
