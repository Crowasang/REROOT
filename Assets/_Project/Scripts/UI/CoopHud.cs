using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 협동 HUD 뷰. 팀 돈(오른쪽 위, 숫자 앞에 동전), 가방(왼쪽 아래, 가득 차면 빨강), 분쇄기 넣기 안내(가운데), 목재 순간이동(오른쪽 아래). 값을 받아 지금 언어로 그린다.
// 참가 코드는 방송 화면에 새지 않도록 HUD에 두지 않고 ESC 화면(LeavePanel)에서만 보인다.
public class CoopHud : MonoBehaviour, ICoopHudView
{
    public const string BAG_FORMAT = "Bag {0}/{1}";
    public const string GRIND_PROMPT = "Hold E to feed";
    public const string WARP_READY = "Q Warp";
    public const string WARP_COOLDOWN_FORMAT = "Q {0}s";
    public const string BAG_FULL_NOTICE = "Bag full - can't chop trees";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _moneyText;
    [Tooltip("돈 숫자 바로 앞에 붙는 동전 아이콘(돈 글자의 자식, 오른쪽 위 기준)")]
    [SerializeField] private RectTransform _moneyIcon;
    [Tooltip("동전과 숫자 사이 간격")]
    [SerializeField, Min(0f)] private float _moneyIconGap = 10f;
    [SerializeField] private TMP_Text _bagText;
    [Tooltip("가방이 가득 찼을 때 가방 글자 색(가득 차면 도끼를 휘두를 수 없다)")]
    [SerializeField] private Color _bagFullColor = new(1f, 0.42f, 0.36f, 1f);
    [SerializeField] private TMP_Text _promptText;
    [Tooltip("목재 순간이동(Q) 안내(오른쪽 아래)")]
    [SerializeField] private TMP_Text _warpText;
    [Tooltip("화면 가운데 잠깐 뜨는 안내(가방이 가득 차 나무를 벨 수 없을 때)")]
    [SerializeField] private TMP_Text _noticeText;
    [Tooltip("가운데 안내가 떠 있는 시간(초)")]
    [SerializeField, Min(0.1f)] private float _noticeSeconds = 1.5f;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private int _money;
    private int _bagCount;
    private int _bagCapacity;
    private Color _bagNormalColor;
    private bool _hasBagNormalColor;
    private CancellationTokenSource _noticeCts;
    private int _warpSecondsLeft;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        // 언어가 바뀌면 다시 번역해 그린다.
        _languageSubscription = _localization.Language.Subscribe(_ => Refresh());
    }

    public void SetMoney(int _money)
    {
        this._money = _money;
        Refresh();
    }

    public void SetBackpack(int _count, int _capacity)
    {
        _bagCount = _count;
        _bagCapacity = _capacity;
        Refresh();
    }

    public void SetGrindPrompt(bool _isVisible)
    {
        _promptText.gameObject.SetActive(_isVisible);
        Refresh();
    }

    public void SetWarp(bool _isVisible, int _secondsLeft)
    {
        _warpSecondsLeft = _secondsLeft;
        if (_warpText != null)
        {
            _warpText.gameObject.SetActive(_isVisible);
        }

        Refresh();
    }

    public void ShowBagFullNotice()
    {
        if (_noticeText == null)
        {
            return;
        }

        _noticeText.gameObject.SetActive(true);
        Refresh();
        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        _noticeCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        HideNoticeLaterAsync(_noticeCts.Token).Forget();
    }

    public void SetVisible(bool _isVisible)
    {
        _root.SetActive(_isVisible);
    }

    private void Refresh()
    {
        if (_localization == null)
        {
            return;
        }

        _moneyText.text = ShortNumber.Format(_money);
        PlaceMoneyIcon();
        _bagText.text = _localization.Format(BAG_FORMAT, ShortNumber.Format(_bagCount), ShortNumber.Format(_bagCapacity));
        PaintBag();
        _promptText.text = _localization.Text(GRIND_PROMPT);
        if (_noticeText != null)
        {
            _noticeText.text = _localization.Text(BAG_FULL_NOTICE);
        }

        if (_warpText != null)
        {
            _warpText.text = _warpSecondsLeft > 0
                ? _localization.Format(WARP_COOLDOWN_FORMAT, _warpSecondsLeft)
                : _localization.Text(WARP_READY);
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

    // 숫자는 오른쪽 정렬이라 길이에 따라 왼쪽 끝이 움직인다. 동전을 숫자 왼쪽 끝 바로 앞에 붙인다.
    private void PlaceMoneyIcon()
    {
        if (_moneyIcon == null)
        {
            return;
        }

        Vector2 _position = _moneyIcon.anchoredPosition;
        _position.x = -(_moneyText.preferredWidth + _moneyIconGap);
        _moneyIcon.anchoredPosition = _position;
    }

    private void OnDestroy()
    {
        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        _languageSubscription?.Dispose();
    }
}
