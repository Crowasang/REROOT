using System;
using R3;
using UnityEngine;

// 화면 언어(Root). 처음 켜면 시스템 언어가 한국어일 때 한국어, 아니면 영어. 고른 언어는 세이브에 남는다.
public sealed class LocalizationService : ILocalizationService, ISaveable, IDisposable
{
    private const string ENGLISH_CODE = "en";
    private const string KOREAN_CODE = "ko";

    private readonly LocalizationTable _table;
    private readonly ReactiveProperty<Language> _language;

    public LocalizationService(LocalizationTable _table)
    {
        this._table = _table;
        _language = new ReactiveProperty<Language>(Application.systemLanguage == SystemLanguage.Korean ? global::Language.Korean : global::Language.English);
    }

    public ReadOnlyReactiveProperty<Language> Language => _language;

    public void SetLanguage(Language _value)
    {
        _language.Value = _value;
    }

    public string Text(string _english)
    {
        if (string.IsNullOrEmpty(_english))
        {
            return string.Empty;
        }

        if (_language.Value != global::Language.Korean || _table == null)
        {
            return _english;
        }

        if (_table.TryGetKorean(_english, out string _korean))
        {
            return _korean;
        }

        // 단계 강화 이름("Sharp Axe IV")은 앞부분만 번역하고 로마 숫자는 그대로 붙인다.
        int _space = _english.LastIndexOf(' ');
        if (_space > 0 && IsRomanNumeral(_english.Substring(_space + 1)) && _table.TryGetKorean(_english.Substring(0, _space), out string _baseKorean))
        {
            return _baseKorean + _english.Substring(_space);
        }

        return _english;
    }

    private static bool IsRomanNumeral(string _word)
    {
        if (string.IsNullOrEmpty(_word))
        {
            return false;
        }

        foreach (char _c in _word)
        {
            if (_c != 'I' && _c != 'V' && _c != 'X')
            {
                return false;
            }
        }

        return true;
    }

    public string Format(string _englishFormat, params object[] _args)
    {
        return string.Format(Text(_englishFormat), _args);
    }

    public void Load(SaveData _data)
    {
        // 저장된 적이 없으면(옛 세이브) 시스템 언어로 정한 값을 그대로 둔다.
        if (_data.Language == KOREAN_CODE)
        {
            _language.Value = global::Language.Korean;
        }
        else if (_data.Language == ENGLISH_CODE)
        {
            _language.Value = global::Language.English;
        }
    }

    public void Write(SaveData _data)
    {
        _data.Language = _language.Value == global::Language.Korean ? KOREAN_CODE : ENGLISH_CODE;
    }

    public void Dispose()
    {
        _language.Dispose();
    }
}
