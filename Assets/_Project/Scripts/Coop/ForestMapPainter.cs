using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using Object = UnityEngine.Object;

// 숲 지도 그림. 숲 칸 하나 = 픽셀 하나(한 변 약 1,000픽셀). 없는 칸(가운데 빈터)은 투명,
// 서 있는 나무는 가운데에서 멀수록 초록 → 보라(확대하면 한 그루씩 보이게 칸마다 밝기를 조금 다르게), 쓰러진 자리는 흙색.
// 쓰러진 유물 나무 번호와, 지도 배율을 정할 벤 자리 거리도 모은다.
// 픽셀은 메모리에만 바꾸고 Upload에서 한 번에 올린다(후반엔 1초에 수만 그루가 쓰러진다).
public sealed class ForestMapPainter : IDisposable
{
    private readonly IForest _forest;
    private readonly ForestMapSettings _settings;
    private readonly List<int> _foundRelics = new();
    private readonly HashSet<int> _foundRelicSet = new();
    private readonly CompositeDisposable _disposables = new();
    private Texture2D _texture;
    private Color32[] _pixels;
    // 가운데에서 거리(칸 간격 단위)마다 쓰러진 나무 수
    private int[] _felledByRing;
    private int _felledCount;
    private bool _isDirty;

    public ForestMapPainter(IForest _forest, ForestMapSettings _settings)
    {
        this._forest = _forest;
        this._settings = _settings;
        _forest.OnSpawned.Subscribe(_ => PaintAll()).AddTo(_disposables);
        _forest.OnTreeFelled.Subscribe(_hit => PaintFelled(_hit.Index)).AddTo(_disposables);
    }

    public Texture2D Texture
    {
        get
        {
            EnsureTexture();
            return _texture;
        }
    }

    /// <summary>쓰러진 유물 나무 번호(쓰러진 차례)</summary>
    public IReadOnlyList<int> FoundRelics => _foundRelics;

    /// <summary>쓰러진 나무 가운데 share(0~1)만큼이 들어오는 숲 가운데부터의 반지름(m). 멀리 한 줄로 벤 길에 지도가 끌려가지 않게 비율로 잰다. 벤 게 없으면 0.</summary>
    public float ClearedRadius(float _share)
    {
        if (_felledCount == 0)
        {
            return 0f;
        }

        int _goal = Mathf.CeilToInt(_felledCount * Mathf.Clamp01(_share));
        int _sum = 0;
        for (int _ring = 0; _ring < _felledByRing.Length; _ring++)
        {
            _sum += _felledByRing[_ring];
            if (_sum >= _goal)
            {
                return (_ring + 1) * _forest.Grid.Spacing;
            }
        }

        return _felledByRing.Length * _forest.Grid.Spacing;
    }

    /// <summary>숲 전체를 다시 그린다(깔림·불러오기·참가 때).</summary>
    public void PaintAll()
    {
        if (!EnsureTexture())
        {
            return;
        }

        ForestGrid _grid = _forest.Grid;
        Array.Clear(_pixels, 0, _pixels.Length);
        Array.Clear(_felledByRing, 0, _felledByRing.Length);
        _felledCount = 0;
        for (int _slot = 0; _slot < _grid.SlotCount; _slot++)
        {
            if (_grid.Exists(_slot))
            {
                SetPixel(_slot, ColorOf(_slot));
                if (!_forest.IsStanding(_slot))
                {
                    CountFelled(_slot);
                }
            }
        }

        _foundRelics.Clear();
        _foundRelicSet.Clear();
        foreach (int _relic in _forest.RelicSlots)
        {
            if (!_forest.IsStanding(_relic))
            {
                AddRelic(_relic);
            }
        }

        _isDirty = true;
    }

    /// <summary>쓰러진 칸 픽셀 하나만 흙색으로 바꾼다.</summary>
    public void PaintFelled(int _index)
    {
        if (!EnsureTexture() || !_forest.Grid.Exists(_index))
        {
            return;
        }

        SetPixel(_index, _settings.FelledColor);
        CountFelled(_index);
        if (_forest.IsRelic(_index))
        {
            AddRelic(_index);
        }

        _isDirty = true;
    }

    /// <summary>바뀐 픽셀을 텍스처에 올린다. 바뀐 게 없으면 아무것도 안 한다.</summary>
    public void Upload()
    {
        if (!_isDirty || _texture == null)
        {
            return;
        }

        _texture.SetPixels32(_pixels);
        _texture.Apply(false);
        _isDirty = false;
    }

    public void Dispose()
    {
        _disposables.Dispose();
        if (_texture == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            Object.Destroy(_texture);
        }
        else
        {
            Object.DestroyImmediate(_texture);
        }

        _texture = null;
    }

    private bool EnsureTexture()
    {
        if (_texture != null)
        {
            return true;
        }

        ForestGrid _grid = _forest.Grid;
        if (_grid == null)
        {
            return false;
        }

        int _size = ForestMapCoords.SizeOf(_grid.Area, _grid.Spacing);
        _texture = new Texture2D(_size, _size, TextureFormat.RGBA32, false)
        {
            name = "ForestMap",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Clamp,
        };
        _pixels = new Color32[_size * _size];
        // 모서리까지 거리(한 변의 0.71배)가 들어가는 크기
        _felledByRing = new int[_size + 1];
        _isDirty = true;
        return true;
    }

    private Color32 ColorOf(int _slot)
    {
        if (!_forest.IsStanding(_slot))
        {
            return _settings.FelledColor;
        }

        Color _color = Color.Lerp(_settings.StandingNearColor, _settings.StandingFarColor, Mathf.Clamp01(DistanceOf(_slot) / _settings.FarDistance));
        float _light = 1f - _settings.TreeShade * ShadeOf(_slot);
        return new Color(_color.r * _light, _color.g * _light, _color.b * _light, _color.a);
    }

    private float DistanceOf(int _slot)
    {
        Bounds _area = _forest.Grid.Area;
        return Vector2.Distance(_forest.Grid.CellCenter(_slot), new Vector2(_area.center.x, _area.center.z));
    }

    // 나무 번호로 정하는 0~1 값(같은 나무는 늘 같다). 이웃 번호끼리도 고르게 흩어진다.
    private static float ShadeOf(int _slot)
    {
        uint _hash = (uint)_slot * 2654435761u;
        _hash ^= _hash >> 15;
        return (_hash & 255u) / 255f;
    }

    private void CountFelled(int _slot)
    {
        int _ring = Mathf.Min(_felledByRing.Length - 1, (int)(DistanceOf(_slot) / _forest.Grid.Spacing));
        _felledByRing[_ring]++;
        _felledCount++;
    }

    private void SetPixel(int _slot, Color32 _color)
    {
        ForestGrid _grid = _forest.Grid;
        Vector2Int _pixel = ForestMapCoords.PixelOf(_grid.CellCenter(_slot), _grid.Area, _grid.Spacing);
        _pixels[_pixel.y * _texture.width + _pixel.x] = _color;
    }

    private void AddRelic(int _index)
    {
        if (_foundRelicSet.Add(_index))
        {
            _foundRelics.Add(_index);
        }
    }
}
