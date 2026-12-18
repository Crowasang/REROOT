using UnityEngine;
using VContainer;

// 접속 중 로딩 화면(Root, 씬이 바뀌어도 남는다). 어두운 배경에 "Loading..."과 조작키 표를 띄운다.
// 고정 글자는 LocalizedText로 번역한다. 보일 때만 아래 화면의 클릭을 막는다.
public class LoadingScreenView : MonoBehaviour, ILoadingScreenView
{
    [SerializeField] private GameObject _window;

    [Inject]
    public void Construct(ILocalizationService _localization)
    {
        LocalizedText.BindAll(this, _localization);
    }

    public void SetVisible(bool _isVisible)
    {
        _window.SetActive(_isVisible);
    }
}
