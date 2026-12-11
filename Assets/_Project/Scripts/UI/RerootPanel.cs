using DG.Tweening;
using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

// REROOT 화면 뷰. 화면 가득 어두운 배경 위에 받은 씨앗·가진 씨앗·환생 횟수, 씨앗 강화 트리(UpgradeTreeView),
// 호스트에게는 Start 버튼, 참가자에게는 대기 글자를 그린다. 무엇을 보일지는 RerootPresenter가 정한다.
public class RerootPanel : MonoBehaviour, IRerootView
{
    public const string SEEDS_GAINED_FORMAT = "+{0} seeds";
    public const string SEEDS_FORMAT = "Seeds {0}";
    public const string PRESTIGE_FORMAT = "Rerooted {0} times";

    [SerializeField] private GameObject _window;
    [SerializeField] private CanvasGroup _canvasGroup;
    [SerializeField] private float _fadeDuration = 0.4f;
    [SerializeField] private UpgradeTreeView _tree;
    [SerializeField] private TMP_Text _seedsGainedText;
    [SerializeField] private TMP_Text _seedsText;
    [SerializeField] private TMP_Text _prestigeText;
    [SerializeField] private Button _startButton;
    [Tooltip("참가자 화면에서 Start 버튼 자리에 보이는 글자")]
    [SerializeField] private GameObject _waitingNotice;

    private ILocalizationService _localization;
    private int _seedsGained;
    private int _seeds;
    private int _prestigeCount;

    public Observable<UpgradeData> OnNodeClicked => _tree.OnNodeClicked;
    public Observable<Unit> OnStartClicked => _startButton.OnClickAsObservable();

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        this._localization = _localization;
        LocalizedText.BindAll(this, _localization);
        _tree.SetLocalization(_localization);
        _localization.Language.Subscribe(_ => RefreshTexts()).AddTo(this);
    }

    private void OnDisable()
    {
        _canvasGroup.DOKill();
    }

    public void Show()
    {
        _window.SetActive(true);
        _tree.HideTooltip();
        _canvasGroup.DOKill();
        _canvasGroup.alpha = 0f;
        _canvasGroup.DOFade(1f, _fadeDuration);
    }

    public void Hide()
    {
        // 씬이 내려가며 이미 파괴된 뒤에 불릴 수 있다.
        if (this == null)
        {
            return;
        }

        _tree.HideTooltip();
        _canvasGroup.DOKill();
        _window.SetActive(false);
    }

    public void SetSeedsGained(int _seeds)
    {
        _seedsGained = _seeds;
        RefreshTexts();
    }

    public void SetSeeds(int _seeds)
    {
        this._seeds = _seeds;
        _tree.SetBalance(_seeds);
        RefreshTexts();
    }

    public void SetPrestigeCount(int _count)
    {
        _prestigeCount = _count;
        RefreshTexts();
    }

    public void SetHostControls(bool _isHost)
    {
        _startButton.gameObject.SetActive(_isHost);
        _waitingNotice.SetActive(!_isHost);
    }

    public void SetNode(UpgradeData _upgrade, UpgradeNodeState _state, int _level, long _nextCost)
    {
        _tree.SetNode(_upgrade, _state, _level, _nextCost);
    }

    public void PlayPurchased(UpgradeData _upgrade)
    {
        _tree.PlayPurchased(_upgrade);
    }

    public void PlayRejected(UpgradeData _upgrade)
    {
        _tree.PlayRejected(_upgrade);
    }

    private void RefreshTexts()
    {
        _seedsGainedText.text = F(SEEDS_GAINED_FORMAT, ShortNumber.Format(_seedsGained));
        _seedsText.text = F(SEEDS_FORMAT, ShortNumber.Format(_seeds));
        _prestigeText.text = F(PRESTIGE_FORMAT, _prestigeCount);
    }

    private string F(string _englishFormat, params object[] _args) => _localization != null ? _localization.Format(_englishFormat, _args) : string.Format(_englishFormat, _args);
}
