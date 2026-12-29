using System;
using System.Collections.Generic;
using UnityEngine;

// 번역표. 영어 원문을 키로 쓰고 한국어 문장을 붙인다. 화면 글자·강화 이름·설명·스테이지 이름이 모두 여기 있다.
// 자리 채우기는 string.Format 형식({0})을 그대로 쓴다. 영어 원문이 바뀌면 이 표의 키도 같이 바꿔야 한다.
[CreateAssetMenu(fileName = "LocalizationTable", menuName = "REROOT/Localization Table")]
public class LocalizationTable : ScriptableObject
{
    [Serializable]
    public struct Entry
    {
        [SerializeField, TextArea] private string _english;
        [SerializeField, TextArea] private string _korean;

        public Entry(string _english, string _korean)
        {
            this._english = _english;
            this._korean = _korean;
        }

        public string English => _english;
        public string Korean => _korean;
    }

    [SerializeField] private List<Entry> _entries = new();

    private Dictionary<string, string> _korean;

    public IReadOnlyList<Entry> Entries => _entries;

    /// <summary>영어 원문에 해당하는 한국어 문장. 없거나 비어 있으면 false.</summary>
    public bool TryGetKorean(string _english, out string _text)
    {
        if (_korean == null)
        {
            _korean = new Dictionary<string, string>();
            foreach (Entry _entry in _entries)
            {
                if (!string.IsNullOrEmpty(_entry.English) && !string.IsNullOrEmpty(_entry.Korean))
                {
                    _korean[_entry.English] = _entry.Korean;
                }
            }
        }

        return _korean.TryGetValue(_english, out _text);
    }

    // 에디터에서 표를 고치면 다음에 다시 만든다.
    private void OnValidate()
    {
        _korean = null;
    }
}
