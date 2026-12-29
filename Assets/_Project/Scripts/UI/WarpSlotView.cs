using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 목재 순간이동(Q) 칸 뷰. 아이콘 위 어두운 덮개(Filled Radial360, 위에서 시작, 반시계로 채움)가 줄어들며
// 밝은 부분이 시계 방향으로 넓어지고, 남은 초를 가운데 숫자로 보인다.
public class WarpSlotView : MonoBehaviour, IWarpSlotView
{
    [SerializeField] private GameObject _slot;
    [SerializeField] private Image _shadeImage;
    [SerializeField] private TMP_Text _secondsText;

    public void SetWarp(bool _isVisible, int _secondsLeft, float _shade)
    {
        _slot.SetActive(_isVisible);
        _shadeImage.fillAmount = _shade;
        _secondsText.gameObject.SetActive(_secondsLeft > 0);
        _secondsText.text = _secondsLeft.ToString();
    }
}
