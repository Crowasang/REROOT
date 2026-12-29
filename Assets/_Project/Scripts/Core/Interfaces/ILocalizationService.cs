using R3;

// 화면 언어. 영어 원문을 넘기면 지금 언어 문장을 돌려준다(번역이 없으면 영어 그대로).
// 언어가 바뀌면 Language가 알려 주므로, 글자를 그리는 쪽은 구독해서 다시 그린다.
public interface ILocalizationService
{
    ReadOnlyReactiveProperty<Language> Language { get; }

    void SetLanguage(Language _language);

    string Text(string _english);

    // 영어 형식 문장("Wood +{0}")을 번역한 뒤 값을 채운다.
    string Format(string _englishFormat, params object[] _args);
}
