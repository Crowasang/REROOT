using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;

// 화면 글자를 로딩 화면 뒤에서 폰트에 미리 넣는다. 폰트는 처음 보는 글자를 그 순간 그려 넣어서,
// 처음 뜨는 숫자나 문장 하나에 한 프레임이 20ms 넘게 끊긴다. 에디터에서는 폰트 에셋이 바뀌므로 하지 않는다.
public sealed class FontWarmup : IEffectWarmup
{
    private const char FIRST_LATIN = ' ';
    private const char LAST_LATIN = '~';

    private readonly TMP_FontAsset _font;
    private readonly LocalizationTable _table;
    private readonly ILocalizationService _localization;

    public FontWarmup(TMP_FontAsset _font, LocalizationTable _table, ILocalizationService _localization)
    {
        this._font = _font;
        this._table = _table;
        this._localization = _localization;
    }

    public void Warm(Vector3 _point, Vector3 _forward)
    {
        if (!Application.isEditor)
        {
            Add(_font, CharactersOf(_table.Entries.Select(_entry => _localization.Text(_entry.English))));
        }
    }

    /// <summary>문장들에 나오는 글자를 한 번씩. 숫자·영문·기호는 문장에 없어도 늘 넣는다(값은 실행 중에 채워진다).</summary>
    public static string CharactersOf(IEnumerable<string> _texts)
    {
        var _characters = new SortedSet<char>();
        for (char _latin = FIRST_LATIN; _latin <= LAST_LATIN; _latin++)
        {
            _characters.Add(_latin);
        }

        foreach (string _text in _texts)
        {
            foreach (char _character in _text ?? string.Empty)
            {
                if (!char.IsControl(_character))
                {
                    _characters.Add(_character);
                }
            }
        }

        return string.Concat(_characters);
    }

    // 이 폰트에 없는 글자(한글)는 대신 쓰는 폰트에 넣는다.
    private static void Add(TMP_FontAsset _font, string _characters)
    {
        if (_font == null || _characters.Length == 0)
        {
            return;
        }

        _font.TryAddCharacters(_characters, out string _missing, true);
        foreach (TMP_FontAsset _fallback in _font.fallbackFontAssetTable)
        {
            Add(_fallback, _missing ?? string.Empty);
        }
    }
}
