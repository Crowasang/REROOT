using System;
using System.Globalization;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 협동 HUD 뷰. 팀 돈(오른쪽 위, 숫자 앞에 동전), 나무 수(돈 아래, 벤 수 / 목표, 앞에 나무 아이콘), 가방(오른쪽 아래, 가득 차면 빨강), 분쇄기 넣기 안내(가운데). 값을 받아 지금 언어로 그린다.
// 참가 코드는 방송 화면에 새지 않도록 HUD에 두지 않고 ESC 화면(LeavePanel)에서만 보인다.
public class CoopHud : MonoBehaviour, ICoopHudView, ITreeCountView
{
    public const string BAG_FORMAT = "Bag {0}/{1}";
    public const string GRIND_PROMPT = "Press {0} to feed";
    public const string BAG_FULL_NOTICE = "Bag full - can't chop trees";
    public const string GATE_NOTICE_FORMAT = "Fell every tree to enter ({0} left)";
    private const string DIGITS = "0123456789,./+-xKMBT ";
    public const string TREES_FORMAT = "{0} / {1}";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _moneyText;
    [Tooltip("돈 숫자 바로 앞에 붙는 동전 아이콘(돈 글자의 자식, 오른쪽 위 기준)")]
    [SerializeField] private RectTransform _moneyIcon;
    [Tooltip("동전과 숫자 사이 간격")]
    [SerializeField, Min(0f)] private float _moneyIconGap = 10f;
    [SerializeField] private TMP_Text _bagText;
    [Tooltip("가방이 가득 찼을 때 가방 글자 색(가득 차면 도끼를 휘두를 수 없다)")]
    [SerializeField] private Color _bagFullColor = new(1f, 0.42f, 0.36f, 1f);
    [Tooltip("가방 글자 밑 목재 회수 막대(회수 강화를 사기 전에는 숨긴다)")]
    [SerializeField] private GameObject _recallBar;
    [Tooltip("회수 막대의 차오르는 부분(왼쪽부터, 오른쪽 앵커를 움직인다)")]
    [SerializeField] private RectTransform _recallFill;
    [SerializeField] private TMP_Text _promptText;
    [Tooltip("화면 가운데 잠깐 뜨는 안내(가방이 가득 차 나무를 벨 수 없을 때)")]
    [SerializeField] private TMP_Text _noticeText;
    [Tooltip("가운데 안내가 떠 있는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.5f;
    [Tooltip("이번 판에 벤 나무 / 최종 목표(돈 아래, 숫자만, 큰 수는 1M처럼 줄여 쓴다)")]
    [SerializeField] private TMP_Text _treesText;
    [Tooltip("나무 수 숫자 바로 앞에 붙는 나무 아이콘(나무 수 글자의 자식)")]
    [SerializeField] private RectTransform _treesIcon;

    [Tooltip("황금 통나무로 받은 골드(+1.2K). 떠오르며 사라진다.")]
    [SerializeField] private TMP_Text _goldenText;
    [SerializeField, Min(0.1f)] private float _goldenSeconds = 1.1f;
    [SerializeField, Min(0f)] private float _goldenRise = 60f;

    private Vector2 _goldenHome;
    private ILocalizationService _localization;
    private IKeyBindings _keys;
    private IDisposable _languageSubscription;
    private long _money;
    private int _bagCount;
    private int _bagCapacity;
    private Color _bagNormalColor;
    private bool _hasBagNormalColor;
    private CancellationTokenSource _noticeCts;
    // 가운데 알림에 지금 띄운 것: 0 = 가방 가득, 1 이상 = 세계수 안개 경계(남은 나무 수)
    private int _gateRemaining;
    private int _treesFelled;
    private int _treesTotal;

    private void Awake()
    {
        if (_goldenText != null)
        {
            _goldenHome = _goldenText.rectTransform.anchoredPosition;
            _goldenText.gameObject.SetActive(false);
        }
    }

    [Inject]
    public void Construct(ILocalizationService _localization, IKeyBindings _keys)
    {
        this._keys = _keys;
        this._localization = _localization;
        PrepareDigits();
        // 언어나 키가 바뀌면 다시 그린다.
        _languageSubscription = _localization.Language.CombineLatest(_keys.Version, (_, _) => Unit.Default).Subscribe(_ => Refresh());
    }

    // 게임 중 처음 나오는 숫자를 그때 굽느라 끊기지 않게 미리 굽는다. 에디터에서는 폰트 에셋이 바뀌므로 하지 않는다.
    private void PrepareDigits()
    {
        if (Application.isEditor)
        {
            return;
        }

        foreach (TMP_Text _text in new[] { _moneyText, _treesText, _bagText, _goldenText })
        {
            if (_text != null && _text.font != null)
            {
                _text.font.TryAddCharacters(DIGITS);
            }
        }
    }

    public void SetTrees(int _felled, int _total)
    {
        _treesFelled = _felled;
        _treesTotal = _total;
        RefreshTrees();
    }

    public void SetMoney(long _money)
    {
        this._money = _money;
        RefreshMoney();
    }

    public void SetBackpack(int _count, int _capacity)
    {
        _bagCount = _count;
        _bagCapacity = _capacity;
        RefreshBag();
    }

    public void SetRecallBar(bool _isVisible, float _progress)
    {
        if (_recallBar == null || _recallFill == null)
        {
            return;
        }

        if (_recallBar.activeSelf != _isVisible)
        {
            _recallBar.SetActive(_isVisible);
            FitRecallBar();
        }

        _recallFill.anchorMin = Vector2.zero;
        _recallFill.anchorMax = new Vector2(Mathf.Clamp01(_progress), 1f);
    }

    public void SetGrindPrompt(bool _isVisible)
    {
        _promptText.gameObject.SetActive(_isVisible);
        RefreshPrompt();
    }

    public void ShowBagFullNotice()
    {
        _gateRemaining = 0;
        ShowNotice();
    }

    public void ShowGateNotice(int _remaining)
    {
        _gateRemaining = _remaining;
        ShowNotice();
    }

    public void ShowGoldenLog(long _gold)
    {
        if (_goldenText == null)
        {
            return;
        }

        _goldenText.DOKill();
        _goldenText.rectTransform.DOKill();
        _goldenText.text = "+" + ShortNumber.Format(_gold);
        _goldenText.alpha = 1f;
        _goldenText.rectTransform.anchoredPosition = _goldenHome;
        _goldenText.gameObject.SetActive(true);
        _goldenText.rectTransform.DOAnchorPos(_goldenHome + Vector2.up * _goldenRise, _goldenSeconds).SetEase(Ease.OutCubic);
        _goldenText.DOFade(0f, _goldenSeconds).SetEase(Ease.InQuad).OnComplete(() => _goldenText.gameObject.SetActive(false));
    }

    // 가운데 알림 글자칸 하나를 가방 가득·세계수 안개 경계가 같이 쓴다. 잠깐 보이고 사라진다.
    private void ShowNotice()
    {
        if (_noticeText == null)
        {
            return;
        }

        _noticeText.gameObject.SetActive(true);
        RefreshNotice();
        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        _noticeCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        HideNoticeLaterAsync(_noticeCts.Token).Forget();
    }

    public void SetVisible(bool _isVisible)
    {
        _root.SetActive(_isVisible);
    }

    // 언어가 바뀌었을 때만 모두 다시 그린다. 값이 바뀌면 그 글자만 고친다(글자 하나를 다시 짜는 값이 비싸다).
    private void Refresh()
    {
        RefreshMoney();
        RefreshTrees();
        RefreshBag();
        RefreshPrompt();
        RefreshNotice();
    }

    private void RefreshMoney()
    {
        if (_localization != null)
        {
            _moneyText.text = ShortNumber.Format(_money);
            PlaceIcon(_moneyText, _moneyIcon);
        }
    }

    private void RefreshTrees()
    {
        if (_localization != null && _treesText != null)
        {
            _treesText.text = string.Format(TREES_FORMAT, _treesFelled.ToString("N0", CultureInfo.InvariantCulture), ShortNumber.Format(_treesTotal));
            PlaceIcon(_treesText, _treesIcon);
        }
    }

    private void RefreshBag()
    {
        if (_localization != null)
        {
            _bagText.text = _localization.Format(BAG_FORMAT, ShortNumber.Format(_bagCount), ShortNumber.Format(_bagCapacity));
            PaintBag();
            FitRecallBar();
        }
    }

    private void RefreshPrompt()
    {
        if (_localization != null)
        {
            _promptText.text = _localization.Format(GRIND_PROMPT, KeyLabel.Of(_keys, KeyAction.Interact));
        }
    }

    private void RefreshNotice()
    {
        if (_localization != null && _noticeText != null)
        {
            _noticeText.text = _gateRemaining > 0
                ? _localization.Format(GATE_NOTICE_FORMAT, _gateRemaining.ToString("N0", CultureInfo.InvariantCulture))
                : _localization.Text(BAG_FULL_NOTICE);
        }
    }

    private async UniTaskVoid HideNoticeLaterAsync(CancellationToken _token)
    {
        bool _isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(_noticeSeconds), cancellationToken: _token).SuppressCancellationThrow();
        if (!_isCanceled && _noticeText != null)
        {
            _noticeText.gameObject.SetActive(false);
        }
    }

    // 가득 차면 빨갛게: 도끼가 안 휘둘러지는 이유를 알 수 있게 한다.
    private void PaintBag()
    {
        if (!_hasBagNormalColor)
        {
            _bagNormalColor = _bagText.color;
            _hasBagNormalColor = true;
        }

        bool _isFull = _bagCapacity > 0 && _bagCount >= _bagCapacity;
        _bagText.color = _isFull ? _bagFullColor : _bagNormalColor;
    }

    // 회수 막대 길이를 가방 글자 폭에 맞춘다(둘 다 오른쪽 끝에 붙어 있다).
    private void FitRecallBar()
    {
        if (_recallBar == null || !_recallBar.activeSelf)
        {
            return;
        }

        RectTransform _rect = (RectTransform)_recallBar.transform;
        _rect.sizeDelta = new Vector2(_bagText.preferredWidth, _rect.sizeDelta.y);
    }

    // 숫자는 오른쪽 정렬이라 길이에 따라 왼쪽 끝이 움직인다. 아이콘을 숫자 왼쪽 끝 바로 앞에 붙인다(돈과 나무 수가 같이 쓴다).
    private void PlaceIcon(TMP_Text _text, RectTransform _icon)
    {
        if (_text == null || _icon == null)
        {
            return;
        }

        Vector2 _position = _icon.anchoredPosition;
        _position.x = -(_text.preferredWidth + _moneyIconGap);
        _icon.anchoredPosition = _position;
    }

    private void OnDestroy()
    {
        if (_goldenText != null)
        {
            _goldenText.DOKill();
            _goldenText.rectTransform.DOKill();
        }

        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        _languageSubscription?.Dispose();
    }
}
