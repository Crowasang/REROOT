using R3;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 스테이지 목록 창의 한 줄. 번호·이름·상태(고름 / 잠김 / REROOT n)를 그리고 클릭을 알린다.
public class StageListRow : MonoBehaviour
{
    [SerializeField] private Button _button;
    [SerializeField] private Image _border;
    [SerializeField] private TMP_Text _numberText;
    [SerializeField] private TMP_Text _nameText;
    [SerializeField] private TMP_Text _statusText;

    [Header("색")]
    [SerializeField] private Color _selectedColor = new(0.95f, 0.78f, 0.4f);
    [SerializeField] private Color _openColor = new(0.45f, 0.85f, 0.4f);
    [SerializeField] private Color _lockedColor = new(0.32f, 0.35f, 0.33f);
    [Tooltip("환생이 더 필요한 스테이지(REROOT 버튼 색)")]
    [SerializeField] private Color _needsPrestigeColor = new(0.35f, 0.8f, 0.72f);
    [SerializeField] private Color _nameColor = new(0.93f, 0.92f, 0.86f);
    [SerializeField] private Color _dimNameColor = new(0.5f, 0.52f, 0.5f);

    public Observable<Unit> OnClicked => _button.OnClickAsObservable();

    /// <summary>displayName: 지금 언어로 바꾼 스테이지 이름. translate: 상태 글자(SELECTED, LOCKED)를 바꿀 번역 함수.</summary>
    public void Set(StageListItem _item, string _displayName, System.Func<string, string> _translate)
    {
        _numberText.text = _item.Number.ToString();
        _nameText.text = _displayName;
        _nameText.color = _item.IsUnlocked ? _nameColor : _dimNameColor;
        _button.interactable = _item.IsUnlocked;

        (string _status, Color _color) = _item switch
        {
            { IsSelected: true } => (_translate("SELECTED"), _selectedColor),
            { IsUnlocked: true } => (string.Empty, _openColor),
            { RequiredPrestiges: > 0 } => ($"REROOT {_item.RequiredPrestiges}", _needsPrestigeColor),
            _ => (_translate("LOCKED"), _lockedColor),
        };
        _statusText.text = _status;
        _statusText.color = _color;
        _border.color = _color;
        _numberText.color = _color;
    }
}
