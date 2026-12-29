using System;
using R3;
using TMPro;
using UnityEngine;

// 고정된 화면 글자(버튼, 제목, 안내)를 지금 언어로 바꿔 그린다. 영어 원문을 키로 번역표에서 찾는다.
// 코드가 바꾸는 글자(비용, 남은 시간 등)에는 붙이지 않는다. 그런 글자는 그 화면이 ILocalizationService로 직접 번역한다.
// 화면(뷰)이 주입받은 ILocalizationService를 BindAll로 자식들에게 넘겨 준다.
[RequireComponent(typeof(TMP_Text))]
public class LocalizedText : MonoBehaviour
{
    [Tooltip("영어 원문. 비우면 처음 글자를 원문으로 쓴다.")]
    [SerializeField, TextArea] private string _english;

    private TMP_Text _text;
    private IDisposable _subscription;

    public string English => _english;

    /// <summary>root 아래(꺼진 것 포함)의 LocalizedText를 모두 언어에 묶는다.</summary>
    public static void BindAll(Component _root, ILocalizationService _localization)
    {
        foreach (LocalizedText _text in _root.GetComponentsInChildren<LocalizedText>(true))
        {
            _text.Bind(_localization);
        }
    }

    public void Bind(ILocalizationService _localization)
    {
        _text ??= GetComponent<TMP_Text>();
        if (string.IsNullOrEmpty(_english))
        {
            _english = _text.text;
        }

        _subscription?.Dispose();
        _subscription = _localization.Language.Subscribe(_ => _text.text = _localization.Text(_english));
    }

    private void OnDestroy()
    {
        _subscription?.Dispose();
    }
}
