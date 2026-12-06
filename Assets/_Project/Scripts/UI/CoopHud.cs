using System;
using R3;
using TMPro;
using UnityEngine;
using VContainer;

// 협동 HUD 뷰. 팀 돈(오른쪽 위), 참가 코드(왼쪽 위), 가방(왼쪽 아래), 갈기 안내(가운데). 값을 받아 지금 언어로 그린다.
public class CoopHud : MonoBehaviour, ICoopHudView
{
    public const string BAG_FORMAT = "Bag {0}/{1}";
    public const string GRIND_PROMPT = "Hold E to grind";
    public const string JOIN_CODE_FORMAT = "Code: {0}";

    [SerializeField] private GameObject _root;
    [SerializeField] private TMP_Text _moneyText;
    [SerializeField] private TMP_Text _bagText;
    [SerializeField] private TMP_Text _promptText;
    [Tooltip("참가 코드 문구. 메뉴 REROOT/Coop/Setup Connect UI가 만든다.")]
    [SerializeField] private TMP_Text _joinCodeText;

    private ILocalizationService _localization;
    private IDisposable _languageSubscription;
    private int _money;
    private int _bagCount;
    private int _bagCapacity;
    private string _joinCode = string.Empty;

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
    }

    public void SetJoinCode(string _code)
    {
        _joinCode = _code ?? string.Empty;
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
        _promptText.text = _localization.Text(GRIND_PROMPT);
        if (_joinCodeText != null)
        {
            _joinCodeText.gameObject.SetActive(_joinCode.Length > 0);
            _joinCodeText.text = _localization.Format(JOIN_CODE_FORMAT, _joinCode);
        }
    }

    private void OnDestroy()
    {
        _languageSubscription?.Dispose();
    }
}
