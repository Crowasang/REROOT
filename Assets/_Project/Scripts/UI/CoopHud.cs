using System;
using System.Threading;
using Cysharp.Threading.Tasks;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 협동 HUD 뷰. 팀 돈(오른쪽 위, 숫자 앞에 동전), 나무 수(돈 아래, 벤 수 / 목표, 앞에 나무 아이콘), 튜토리얼(나무 수 아래), 가방(왼쪽 아래, 가득 차면 빨강), 분쇄기 넣기 안내(가운데), 목재 순간이동(오른쪽 아래). 값을 받아 지금 언어로 그린다.
// 참가 코드는 방송 화면에 새지 않도록 HUD에 두지 않고 ESC 화면(LeavePanel)에서만 보인다.
public class CoopHud : MonoBehaviour, ICoopHudView, ITreeCountView
{
    public const string BAG_FORMAT = "Bag {0}/{1}";
    public const string GRIND_PROMPT = "Press E to feed";
    public const string WARP_READY = "Q Warp";
    public const string WARP_COOLDOWN_FORMAT = "Q {0}s";
    public const string BAG_FULL_NOTICE = "Bag full - can't chop trees";
    public const string GATE_NOTICE_FORMAT = "Fell every tree to enter ({0} left)";
    public const string TREES_FORMAT = "{0} / {1}";
    public const string TUTORIAL_TITLE_FORMAT = "Tutorial {0}/{1}";
    public const string TUTORIAL_PROGRESS_FORMAT = "{0} / {1}   Reward {2}";
    public const string TUTORIAL_COMPLETE = "Tutorial complete!";
    public const string TUTORIAL_REWARD_FORMAT = "+{0}";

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
    [Tooltip("이번 판에 벤 나무 / 최종 목표(돈 아래, 숫자만, 큰 수는 1M처럼 줄여 쓴다)")]
    [SerializeField] private TMP_Text _treesText;
    [Tooltip("나무 수 숫자 바로 앞에 붙는 나무 아이콘(나무 수 글자의 자식)")]
    [SerializeField] private RectTransform _treesIcon;
    [Header("튜토리얼(오른쪽 위, 나무 수 아래)")]
    [SerializeField] private GameObject _tutorialRoot;
    [SerializeField] private TMP_Text _tutorialTitleText;
    [SerializeField] private TMP_Text _tutorialTaskText;
    [SerializeField] private TMP_Text _tutorialProgressText;
    [Tooltip("단계를 끝냈을 때 잠깐 뜨는 +보상(마지막이면 완료 글도)")]
    [SerializeField] private TMP_Text _tutorialRewardText;
    [SerializeField, Min(0.1f)] private float _tutorialRewardSeconds = 2.5f;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private long _money;
    private int _bagCount;
    private int _bagCapacity;
    private Color _bagNormalColor;
    private bool _hasBagNormalColor;
    private CancellationTokenSource _noticeCts;
    // 가운데 알림에 지금 띄운 것: 0 = 가방 가득, 1 이상 = 세계수 안개 경계(남은 나무 수)
    private int _gateRemaining;
    private int _warpSecondsLeft;
    private int _treesFelled;
    private int _treesTotal;
    private bool _isTutorialVisible;
    private int _tutorialStep;
    private int _tutorialCount;
    private string _tutorialTask;
    private int _tutorialProgress;
    private int _tutorialTarget;
    private long _tutorialReward;
    private long _tutorialEarned;
    private bool _isTutorialLast;
    private CancellationTokenSource _tutorialRewardCts;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        // 언어가 바뀌면 다시 번역해 그린다.
        _languageSubscription = _localization.Language.Subscribe(_ => Refresh());
    }

    public void SetTrees(int _felled, int _total)
    {
        _treesFelled = _felled;
        _treesTotal = _total;
        Refresh();
    }

    public void SetMoney(long _money)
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
        _gateRemaining = 0;
        ShowNotice();
    }

    public void ShowGateNotice(int _remaining)
    {
        _gateRemaining = _remaining;
        ShowNotice();
    }

    // 가운데 알림 글자칸 하나를 가방 가득·세계수 안개 경계가 같이 쓴다. 잠깐 보이고 사라진다.
    private void ShowNotice()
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

    public void SetTutorial(bool _isVisible, int _stepNumber, int _stepCount, string _task, int _progress, int _target, long _reward)
    {
        _isTutorialVisible = _isVisible;
        _tutorialStep = _stepNumber;
        _tutorialCount = _stepCount;
        _tutorialTask = _task;
        _tutorialProgress = _progress;
        _tutorialTarget = _target;
        _tutorialReward = _reward;
        if (_tutorialRoot != null)
        {
            _tutorialRoot.SetActive(_isVisible);
        }

        Refresh();
    }

    public void ShowTutorialReward(long _reward, bool _isLast)
    {
        if (_tutorialRewardText == null)
        {
            return;
        }

        _tutorialEarned = _reward;
        _isTutorialLast = _isLast;
        _tutorialRewardText.gameObject.SetActive(true);
        Refresh();
        _tutorialRewardCts?.Cancel();
        _tutorialRewardCts?.Dispose();
        _tutorialRewardCts = CancellationTokenSource.CreateLinkedTokenSource(destroyCancellationToken);
        HideTutorialRewardLaterAsync(_tutorialRewardCts.Token).Forget();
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
        PlaceIcon(_moneyText, _moneyIcon);
        if (_treesText != null)
        {
            _treesText.text = string.Format(TREES_FORMAT, ShortNumber.Format(_treesFelled), ShortNumber.Format(_treesTotal));
            PlaceIcon(_treesText, _treesIcon);
        }

        _bagText.text = _localization.Format(BAG_FORMAT, ShortNumber.Format(_bagCount), ShortNumber.Format(_bagCapacity));
        PaintBag();
        _promptText.text = _localization.Text(GRIND_PROMPT);
        if (_noticeText != null)
        {
            _noticeText.text = _gateRemaining > 0
                ? _localization.Format(GATE_NOTICE_FORMAT, ShortNumber.Format(_gateRemaining))
                : _localization.Text(BAG_FULL_NOTICE);
        }

        RefreshTutorial();
        if (_warpText != null)
        {
            _warpText.text = _warpSecondsLeft > 0
                ? _localization.Format(WARP_COOLDOWN_FORMAT, _warpSecondsLeft)
                : _localization.Text(WARP_READY);
        }
    }

    private void RefreshTutorial()
    {
        if (_isTutorialVisible && _tutorialTitleText != null)
        {
            _tutorialTitleText.text = _localization.Format(TUTORIAL_TITLE_FORMAT, _tutorialStep, _tutorialCount);
            _tutorialTaskText.text = string.IsNullOrEmpty(_tutorialTask) ? string.Empty : _localization.Text(_tutorialTask);
            _tutorialProgressText.text = _localization.Format(TUTORIAL_PROGRESS_FORMAT, _tutorialProgress, _tutorialTarget, ShortNumber.Format(_tutorialReward));
        }

        if (_tutorialRewardText != null)
        {
            string _earned = string.Format(TUTORIAL_REWARD_FORMAT, ShortNumber.Format(_tutorialEarned));
            _tutorialRewardText.text = _isTutorialLast ? _localization.Text(TUTORIAL_COMPLETE) + "  " + _earned : _earned;
        }
    }

    private async UniTaskVoid HideTutorialRewardLaterAsync(CancellationToken _token)
    {
        bool _isCanceled = await UniTask.Delay(TimeSpan.FromSeconds(_tutorialRewardSeconds), cancellationToken: _token).SuppressCancellationThrow();
        if (!_isCanceled && _tutorialRewardText != null)
        {
            _tutorialRewardText.gameObject.SetActive(false);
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
        _noticeCts?.Cancel();
        _noticeCts?.Dispose();
        _tutorialRewardCts?.Cancel();
        _tutorialRewardCts?.Dispose();
        _languageSubscription?.Dispose();
    }
}
