using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;

// 분쇄기 앞면 숫자와 통나무 더미(모든 화면). 안에 든 목재 양(갈리기를 기다리는 양)을 크게 보여 주고,
// 미리 놓아 둔 통나무 칸을 양에 맞춰 켠다(위 투입구 먼저, 그다음 옆). 새로 켜진 칸은 위에서 떨어진다.
// 매 프레임 일 없음: 양이 바뀔 때만 켜고 끈다.
public class GrinderPileView : MonoBehaviour
{
    [SerializeField] private GrinderMachine _machine;
    [Tooltip("분쇄기 앞면의 큰 숫자")]
    [SerializeField] private TMP_Text _countText;
    [Tooltip("미리 놓은 통나무. 위 투입구 먼저, 그다음 옆 순서로 켠다.")]
    [SerializeField] private GameObject[] _pileSlots;
    [Tooltip("새로 켜진 통나무가 떨어지기 시작하는 높이(m)")]
    [SerializeField, Min(0f)] private float _dropHeight = 1.5f;
    [Tooltip("떨어지는 시간(초)")]
    [SerializeField, Min(0f)] private float _dropSeconds = 0.25f;

    private Vector3[] _restPositions;
    private int _activeCount;

    /// <summary>안에 든 양에 맞춰 켤 칸 수(올림, 칸 수를 넘지 않음). 용량이 0이면 0.</summary>
    public static int CountActiveSlots(int _stored, int _capacity, int _slotCount)
    {
        if (_stored <= 0 || _capacity <= 0 || _slotCount <= 0)
        {
            return 0;
        }

        int _count = Mathf.CeilToInt((float)_stored / _capacity * _slotCount);
        return Mathf.Clamp(_count, 0, _slotCount);
    }

    private void Awake()
    {
        _restPositions = new Vector3[_pileSlots.Length];
        for (int i = 0; i < _pileSlots.Length; i++)
        {
            _restPositions[i] = _pileSlots[i].transform.localPosition;
            _pileSlots[i].SetActive(false);
        }

        _machine.StoredView
            .CombineLatest(_machine.CapacityView, (_stored, _capacity) => (_stored, _capacity))
            .Subscribe(_value => Show(_value.Item1, _value.Item2))
            .AddTo(this);
    }

    private void Show(int _stored, int _capacity)
    {
        _countText.text = ShortNumber.Format(_stored);

        int _target = CountActiveSlots(_stored, _capacity, _pileSlots.Length);
        for (int i = _activeCount; i < _target; i++)
        {
            Drop(i);
        }

        for (int i = _target; i < _activeCount; i++)
        {
            Transform _slot = _pileSlots[i].transform;
            _slot.DOKill();
            _slot.localPosition = _restPositions[i];
            _pileSlots[i].SetActive(false);
        }

        _activeCount = _target;
    }

    private void Drop(int _index)
    {
        Transform _slot = _pileSlots[_index].transform;
        _slot.DOKill();
        _pileSlots[_index].SetActive(true);
        if (_dropSeconds <= 0f)
        {
            _slot.localPosition = _restPositions[_index];
            return;
        }

        _slot.localPosition = _restPositions[_index] + Vector3.up * _dropHeight;
        _slot.DOLocalMove(_restPositions[_index], _dropSeconds).SetEase(Ease.InQuad).SetLink(_slot.gameObject);
    }
}
