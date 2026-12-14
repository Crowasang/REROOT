using UnityEngine;

// 숲 북쪽 너머의 세계수와 둘레 보라 안개 덩어리(CoopScene의 WorldTree). 자리·크기는 WorldTreePresenter가 정한다.
// 모델은 높이 1m(바닥 중심이 원점)로 들어와 _model 크기 = 높이, 안개 덩어리는 지름 1 구라 _mist 크기 = 반지름 × 2.
public class WorldTreeView : MonoBehaviour
{
    [Tooltip("세계수 모델의 부모(크기 = 높이).")]
    [SerializeField] private Transform _model;

    [Tooltip("보라 안개 덩어리의 부모(크기 = 지름).")]
    [SerializeField] private Transform _mist;

    public Vector3 Position => transform.position;
    public Transform ModelRoot => _model;
    public Transform MistRoot => _mist;
    public Renderer[] ModelRenderers => _model.GetComponentsInChildren<Renderer>(true);
    public Renderer[] MistRenderers => _mist.GetComponentsInChildren<Renderer>(true);

    /// <summary>세계수를 자리에 세우고 높이·안개 반지름에 맞춘다.</summary>
    public void Place(Vector3 _position, float _height, float _mistRadius)
    {
        transform.position = _position;
        _model.localScale = Vector3.one * _height;
        _mist.localScale = Vector3.one * (_mistRadius * 2f);
    }

    public void SetMistVisible(bool _isVisible)
    {
        foreach (Renderer _renderer in MistRenderers)
        {
            _renderer.enabled = _isVisible;
        }
    }
}
