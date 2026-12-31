using System;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 화면 위 가운데 퀘스트 칸(메뉴 REROOT/Coop/Build Quest Bar가 만든다). 칸 너비는 글자 길이를 따라간다.
// 키는 키보드 키 모양 안 글자로, 마우스 왼쪽은 그림으로 보인다. 설정에서 바꾼 키(IKeyBindings)를 그대로 적는다.
public class QuestBarView : MonoBehaviour, IQuestBarView
{
    public const string COUNT_FORMAT = "{0} ({1}/{2})";
    private const string LEFT_CLICK = "<Mouse>/leftButton";
    public const string REWARD_FORMAT = "+{0} gold";

    [SerializeField] private RectTransform _bar;
    [SerializeField] private GameObject _keyCap;
    [SerializeField] private TMP_Text _keyText;
    [SerializeField] private GameObject _mouseIcon;
    [SerializeField] private TMP_Text _taskText;
    [Tooltip("단계를 끝냈을 때 칸 아래에 잠깐 뜨는 +보상")]
    [SerializeField] private CanvasGroup _reward;
    [SerializeField] private TMP_Text _rewardText;
    [SerializeField, Min(0.1f)] private float _rewardSeconds = 2.5f;
    [SerializeField, Min(0f)] private float _fadeSeconds = 0.35f;
    [Tooltip("할 일이 바뀔 때 칸이 튀는 크기")]
    [SerializeField, Min(0f)] private float _punch = 0.12f;
    [SerializeField, Min(0.05f)] private float _punchSeconds = 0.3f;

    private ILocalizationService _localization;
    private IKeyBindings _keys;
    private IDisposable _languageSubscription;
    private Quest? _quest;
    private long _earned;

    [Inject]
    public void Construct(ILocalizationService _localization, IKeyBindings _keys)
    {
        this._keys = _keys;
        this._localization = _localization;
        // 언어나 키가 바뀌면 다시 그린다.
        _languageSubscription = _localization.Language.CombineLatest(_keys.Version, (_, _) => Unit.Default).Subscribe(_ => Refresh());
    }

    public void Show(Quest _quest)
    {
        bool _isNew = !this._quest.HasValue || this._quest.Value.Text != _quest.Text;
        this._quest = _quest;
        _bar.gameObject.SetActive(true);
        Refresh();
        if (_isNew)
        {
            _bar.DOKill(true);
            _bar.DOPunchScale(Vector3.one * _punch, _punchSeconds, 6);
        }
    }

    public void Hide()
    {
        _quest = null;
        _bar.DOKill(true);
        _bar.gameObject.SetActive(false);
    }

    public void ShowReward(long _reward)
    {
        _earned = _reward;
        Refresh();
        this._reward.DOKill();
        this._reward.alpha = 1f;
        this._reward.gameObject.SetActive(true);
        this._reward.DOFade(0f, _fadeSeconds)
            .SetDelay(_rewardSeconds)
            .OnComplete(() => this._reward.gameObject.SetActive(false));
    }

    private void Refresh()
    {
        if (_localization == null)
        {
            return;
        }

        _rewardText.text = _localization.Format(REWARD_FORMAT, ShortNumber.Format(_earned));
        if (!_quest.HasValue)
        {
            return;
        }

        Quest _current = _quest.Value;
        bool _isMouse = _current.Key == QuestKey.Chop && _keys.PathOf(KeyAction.Chop) == LEFT_CLICK;
        _mouseIcon.SetActive(_isMouse);
        _keyCap.SetActive(!_isMouse);
        _keyText.text = LabelOf(_current.Key);
        string _task = _localization.Text(_current.Text);
        _taskText.text = _current.HasCount ? string.Format(COUNT_FORMAT, _task, _current.Progress, _current.Target) : _task;
    }

    private string LabelOf(QuestKey _key)
    {
        return _key switch
        {
            QuestKey.Move => KeyLabel.Move(_keys),
            QuestKey.Chop => KeyLabel.Of(_keys, KeyAction.Chop),
            QuestKey.Interact => KeyLabel.Of(_keys, KeyAction.Interact),
            QuestKey.Upgrades => KeyLabel.Of(_keys, KeyAction.Upgrades),
            QuestKey.Map => KeyLabel.Of(_keys, KeyAction.Map),
            _ => string.Empty,
        };
    }

    private void OnDestroy()
    {
        _languageSubscription?.Dispose();
        if (_bar != null)
        {
            _bar.DOKill();
        }

        if (_reward != null)
        {
            _reward.DOKill();
        }
    }
}
