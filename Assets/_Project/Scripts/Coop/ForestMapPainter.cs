using System;
using System.Collections.Generic;
using R3;
using UnityEngine;
using Object = UnityEngine.Object;

// 숲 지도 그림. 숲 칸 하나 = 픽셀 하나(한 변 약 1,000픽셀). 없는 칸(가운데 빈터)은 투명,
// 서 있는 나무는 가운데에서 멀수록 초록 → 보라, 쓰러진 자리는 흙색. 쓰러진 유물 나무 번호도 모은다.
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

    /// <summary>숲 전체를 다시 그린다(깔림·불러오기·참가 때).</summary>
    public void PaintAll()
    {
        if (!EnsureTexture())
        {
            return;
        }

        ForestGrid _grid = _forest.Grid;
        Array.Clear(_pixels, 0, _pixels.Length);
        for (int _slot = 0; _slot < _grid.SlotCount; _slot++)
        {
            if (_grid.Exists(_slot))
            {
                SetPixel(_slot, ColorOf(_slot));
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
        _isDirty = true;
        return true;
    }

    private Color32 ColorOf(int _slot)
    {
        if (!_forest.IsStanding(_slot))
        {
            return _settings.FelledColor;
        }

        ForestGrid _grid = _forest.Grid;
        Vector2 _center = new(_grid.Area.center.x, _grid.Area.center.z);
        float _t = Mathf.Clamp01(Vector2.Distance(_grid.CellCenter(_slot), _center) / _settings.FarDistance);
        return Color.Lerp(_settings.StandingNearColor, _settings.StandingFarColor, _t);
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
