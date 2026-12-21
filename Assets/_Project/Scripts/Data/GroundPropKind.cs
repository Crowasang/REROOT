using System;
using UnityEngine;

// 땅 소품 한 종류(풀·고사리·돌·그루터기). 나무 자리마다 확률로 하나씩 밑동 둘레에 놓인다.
[Serializable]
public class GroundPropKind
{
    [Tooltip("메시 하나·재질 하나인 프리팹(모델 하나를 나눠 쓴다). 콜라이더는 쓰지 않는다.")]
    [SerializeField] private GameObject _prefab;
    [Tooltip("나무 자리 하나에 이 소품이 놓일 확률. 모든 종류의 합이 1을 넘지 않게 둔다.")]
    [SerializeField, Range(0f, 1f)] private float _chancePerSlot = 0.1f;
    [Tooltip("가운데 빈터(나무 없는 자리)에도 놓는다. 분쇄기 둘레를 막지 않는 작은 풀만 켠다.")]
    [SerializeField] private bool _inClearing;
    [SerializeField, Min(0.01f)] private float _minScale = 0.8f;
    [SerializeField, Min(0.01f)] private float _maxScale = 1.2f;
    [Tooltip("앞뒤·좌우로 기울이는 최대 각도(도)")]
    [SerializeField, Range(0f, 30f)] private float _maxTilt = 5f;
    [Tooltip("줄기 겉면에서 떨어지는 거리 범위(m)")]
    [SerializeField, Min(0f)] private float _minRootGap = 0.1f;
    [SerializeField, Min(0f)] private float _maxRootGap = 0.8f;
    [Tooltip("그림자를 드리운다. 작은 풀은 꺼서 그리는 비용을 줄인다.")]
    [SerializeField] private bool _castShadows;

    public GameObject Prefab => _prefab;
    public float ChancePerSlot => _chancePerSlot;
    public bool InClearing => _inClearing;
    public float MinScale => _minScale;
    public float MaxScale => Mathf.Max(_minScale, _maxScale);
    public float MaxTilt => _maxTilt;
    public float MinRootGap => _minRootGap;
    public float MaxRootGap => Mathf.Max(_minRootGap, _maxRootGap);
    public bool CastShadows => _castShadows;

    public GroundPropKind()
    {
    }

    // 테스트·코드에서 값만으로 만들 때
    public GroundPropKind(float _chancePerSlot, bool _inClearing, float _minScale, float _maxScale, float _maxTilt, float _minRootGap, float _maxRootGap)
    {
        this._chancePerSlot = _chancePerSlot;
        this._inClearing = _inClearing;
        this._minScale = _minScale;
        this._maxScale = _maxScale;
        this._maxTilt = _maxTilt;
        this._minRootGap = _minRootGap;
        this._maxRootGap = _maxRootGap;
    }
}
