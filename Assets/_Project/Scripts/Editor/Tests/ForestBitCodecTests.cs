using NUnit.Framework;

// 쓰러짐 비트 압축: 왕복하면 그대로이고, 뭉쳐 쓰러진 숲은 아주 작아진다(중간 참가·저장용).
public class ForestBitCodecTests
{
    [Test]
    public void Codec_RoundTrip()
    {
        var _random = new System.Random(42);
        byte[] _noise = new byte[5_000];
        _random.NextBytes(_noise);
        CollectionAssert.AreEqual(_noise, ForestBitCodec.Decode(ForestBitCodec.Encode(_noise), _noise.Length));

        // 100만 비트 중 앞 10%가 쓰러짐
        byte[] _clustered = new byte[125_000];
        for (int _i = 0; _i < 12_500; _i++)
        {
            _clustered[_i] = 0xFF;
        }

        _clustered[60_000] = 0x10;
        byte[] _encoded = ForestBitCodec.Encode(_clustered);
        Assert.Less(_encoded.Length, 1024);
        CollectionAssert.AreEqual(_clustered, ForestBitCodec.Decode(_encoded, _clustered.Length));
    }

    [Test]
    public void Codec_Empty_RoundTrip()
    {
        byte[] _empty = new byte[0];
        CollectionAssert.AreEqual(_empty, ForestBitCodec.Decode(ForestBitCodec.Encode(_empty), 0));
    }
}
