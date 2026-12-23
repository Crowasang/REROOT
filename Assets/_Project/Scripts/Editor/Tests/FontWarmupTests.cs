using System.Linq;
using NUnit.Framework;

// 미리 꺼내 둘 글자 고르기: 화면 문장의 글자를 한 번씩, 숫자·영문은 늘.
public class FontWarmupTests
{
    [Test]
    public void CharactersOf_HasEachLetterOnce()
    {
        string _characters = FontWarmup.CharactersOf(new[] { "나무 나무", "가방 {0}" });

        foreach (char _letter in "나무가방{}")
        {
            Assert.AreEqual(1, _characters.Count(_other => _other == _letter), _letter.ToString());
        }
    }

    [Test]
    public void CharactersOf_AlwaysHasNumbersAndLatin()
    {
        // 숫자는 문장에 {0}으로만 있고, 큰 수에는 K·M·B가 붙는다.
        CollectionAssert.IsSubsetOf("0123456789.,/%+-KMBRQ ".ToCharArray(), FontWarmup.CharactersOf(new string[0]).ToCharArray());
    }

    [Test]
    public void CharactersOf_SkipsControlCharactersAndEmptyTexts()
    {
        string _characters = FontWarmup.CharactersOf(new[] { "숲\n지도", null, "" });

        Assert.IsFalse(_characters.Any(char.IsControl));
        StringAssert.Contains("숲", _characters);
    }
}
