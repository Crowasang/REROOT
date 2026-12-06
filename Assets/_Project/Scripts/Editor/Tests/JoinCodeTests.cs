using NUnit.Framework;

public class JoinCodeTests
{
    [TestCase("ab12cd", "AB12CD")]
    [TestCase(" AB 12-CD ", "AB12CD")]
    [TestCase("", "")]
    [TestCase(null, "")]
    public void Normalize_RemovesSpacesAndHyphensAndUppercases(string _input, string _expected)
    {
        Assert.AreEqual(_expected, JoinCode.Normalize(_input));
    }

    [TestCase("AB12CD", true)]
    [TestCase("ABCDE", false)]
    [TestCase("ABCDEFG", false)]
    [TestCase("AB12C!", false)]
    [TestCase("ab12cd", false)]
    [TestCase("", false)]
    [TestCase(null, false)]
    public void IsValid_OnlySixUppercaseLettersOrDigits(string _code, bool _expected)
    {
        Assert.AreEqual(_expected, JoinCode.IsValid(_code));
    }
}
