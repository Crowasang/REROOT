using System;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 협동 HUD 뷰. 팀 돈(오른쪽 위), 가방(왼쪽 아래), 분쇄기 넣기 안내(가운데, 꽉 차면 "Grinder full"), 목재 순간이동(오른쪽 아래). 값을 받아 지금 언어로 그린다.
// 참가 코드는 방송 화면에 새지 않도록 HUD에 두지 않고 ESC 화면(LeavePanel)에서만 보인다.
public class CoopHud : MonoBehaviour, ICoopHudView
{
    public const string BAG_FORMAT = "Bag {0}/{1}";
    public const string GRIND_PROMPT = "Hold E to feed";
    public const string GRINDER_FULL = "Grinder full";
    public const string WARP_READY = "Q Warp";
    public const string WARP_COOLDOWN_FORMAT = "Q {0}s";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _moneyText;
    [SerializeField] private TMP_Text _bagText;
    [SerializeField] private TMP_Text _promptText;
    [Tooltip("목재 순간이동(Q) 안내(오른쪽 아래)")]
    [SerializeField] private TMP_Text _warpText;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private int _money;
    private int _bagCount;
    private int _bagCapacity;
    private bool _isGrinderFull;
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

    public void SetGrindPrompt(bool _isVisible, bool _isFull)
    {
        _isGrinderFull = _isFull;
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
        _bagText.text = _localization.Format(BAG_FORMAT, ShortNumber.Format(_bagCount), ShortNumber.Format(_bagCapacity));
        _promptText.text = _localization.Text(_isGrinderFull ? GRINDER_FULL : GRIND_PROMPT);
        if (_warpText != null)
        {
            _warpText.text = _warpSecondsLeft > 0
                ? _localization.Format(WARP_COOLDOWN_FORMAT, _warpSecondsLeft)
                : _localization.Text(WARP_READY);
        }
    }

    private void OnDestroy()
    {
        _languageSubscription?.Dispose();
    }
}
