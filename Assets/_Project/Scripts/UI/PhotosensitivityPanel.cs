using R3;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using VContainer;

// 번쩍임 경고 화면(메인 화면을 다 덮는다). 메뉴 REROOT/Build Photosensitivity Warning이 만든다.
// 마우스는 화면 전체 버튼으로 받는다. 누르는 순간 닫으면 같은 클릭이 아래 메뉴 버튼까지 눌러 버린다.
public class PhotosensitivityPanel : MonoBehaviour, IPhotosensitivityView
{
    [SerializeField] private Button _continueButton;

    private readonly Subject<Unit> _keyPressed = new();
    private InputAction _anyKey;

    public Observable<Unit> OnContinue => _continueButton.OnClickAsObservable().Merge(_keyPressed);

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void SetVisible(bool _isVisible)
    {
        gameObject.SetActive(_isVisible);
    }

    private void OnEnable()
    {
        _anyKey ??= CreateAnyKey();
        _anyKey.Enable();
    }

    private void OnDisable()
    {
        _anyKey?.Disable();
    }

    private void OnDestroy()
    {
        _anyKey?.Dispose();
        _keyPressed.Dispose();
    }

    private InputAction CreateAnyKey()
    {
        InputAction _action = new("AnyKey", InputActionType.Button);
        _action.AddBinding("<Keyboard>/anyKey");
        _action.AddBinding("<Gamepad>/buttonSouth");
        _action.AddBinding("<Gamepad>/start");
        _action.performed += _ => _keyPressed.OnNext(Unit.Default);
        return _action;
    }
}
