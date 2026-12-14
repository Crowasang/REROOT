using UnityEngine;

// HUD 캔버스 맨 위의 검은 판. 클릭은 막지 않는다(밑의 ESC 메뉴·엔딩 창이 그대로 눌린다).
[RequireComponent(typeof(CanvasGroup))]
public class ScreenFadeView : MonoBehaviour, IScreenFadeView
{
    private CanvasGroup _group;

    private void Awake()
    {
        _group = GetComponent<CanvasGroup>();
        _group.blocksRaycasts = false;
        _group.interactable = false;
        SetAlpha(0f);
    }

    public void SetAlpha(float _alpha)
    {
        if (_group == null)
        {
            _group = GetComponent<CanvasGroup>();
        }

        _group.alpha = Mathf.Clamp01(_alpha);
        gameObject.SetActive(_group.alpha > 0f);
    }
}
