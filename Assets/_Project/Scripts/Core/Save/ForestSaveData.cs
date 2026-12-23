using System;
using System.Collections.Generic;

// 호스트 세이브에 들어가는 숲 상태. 배치는 seed로 다시 계산하므로 쓰러진 비트(압축 + Base64)와 맞은 나무 체력만 담는다.
// 배치 버전(CoopSettings.ForestLayoutVersion)이 다르면 같은 seed라도 자리가 달라지므로 불러오지 않고 숲만 새로 깐다.
public sealed class ForestSaveData
{
    public int Seed { get; set; }

    public int LayoutVersion { get; set; }

    // ForestBitCodec으로 압축한 쓰러짐 비트를 Base64로. 압축은 처음 읽을 때 한다: 저장할 때는 파일을 쓰는 스레드가 읽으므로 화면이 안 멈춘다.
    public string FelledBits
    {
        get => _felledBits ??= _rawBits != null ? Convert.ToBase64String(ForestBitCodec.Encode(_rawBits)) : null;
        set => _felledBits = value;
    }

    // 맞았지만 서 있는 나무(자리 번호 → 남은 체력)
    public Dictionary<int, int> Damaged { get; set; } = new();

    private string _felledBits;
    // 아직 압축하지 않은 쓰러짐 비트(만든 순간의 사본이라 바뀌지 않는다)
    private byte[] _rawBits;

    public static ForestSaveData From(IForest _forest, int _layoutVersion)
    {
        return new ForestSaveData
        {
            Seed = _forest.Seed,
            LayoutVersion = _layoutVersion,
            _rawBits = _forest.State.GetFelledBits(),
            Damaged = new Dictionary<int, int>(_forest.State.Damaged),
        };
    }

    /// <summary>저장된 숲으로 맞춘다. 비었거나, 배치 버전이 다르거나, 깨졌으면 아무것도 하지 않고 false.</summary>
    public bool TryRestore(IForest _forest, StageData _stage, int _layoutVersion)
    {
        if (LayoutVersion != _layoutVersion || string.IsNullOrEmpty(FelledBits))
        {
            return false;
        }

        byte[] _encoded;
        try
        {
            _encoded = Convert.FromBase64String(FelledBits);
        }
        catch (FormatException)
        {
            return false;
        }

        byte[] _bits = ForestBitCodec.Decode(_encoded, (_forest.Grid.SlotCount + 7) / 8);
        _forest.Restore(_stage, Seed, _bits, Damaged ?? new Dictionary<int, int>());
        return true;
    }

    public ForestSaveData Clone()
    {
        return new ForestSaveData
        {
            Seed = Seed,
            LayoutVersion = LayoutVersion,
            _felledBits = _felledBits,
            _rawBits = _rawBits,
            Damaged = new Dictionary<int, int>(Damaged ?? new Dictionary<int, int>()),
        };
    }
}
