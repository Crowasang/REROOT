using UnityEngine;

// HUD 캔버스 맨 위의 검은 판. 클릭은 막지 않는다(밑의 ESC 메뉴·엔딩 창이 그대로 눌린다).
// 씬에서는 꺼 둔 채(알파 0) 두고, 처음 보일 때 켠다. 꺼진 물체는 Awake가 늦게 돌므로 Awake에서 알파를 건드리지 않는다.
[RequireComponent(typeof(CanvasGroup))]
public class ScreenFadeView : MonoBehaviour, IScreenFadeView
{
    private CanvasGroup _group;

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
