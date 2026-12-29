using System;
using R3;
using UnityEngine;
using VContainer.Unity;
using Object = UnityEngine.Object;

// 맞았지만 아직 서 있는 나무의 번쩍임과 흔들림(모든 화면). 맞은 시각만 작은 텍스처(TreeHitMap)에 적고,
// 정화 셰이더가 그 시각으로 스스로 번쩍이고 흔들린다(PurifyHitReaction.hlsl).
// 나무마다 재질 값을 덮거나 위치를 옮기면 GPU Resident Drawer가 숲 전체 목록을 다시 만들어 한 번 휘두를 때마다 화면이 튄다.
public sealed class TreeHitReactor : IStartable, IDisposable
{
    private static readonly int TIMES_ID = Shader.PropertyToID("_TreeHitTimes");
    private static readonly int PARAMS_ID = Shader.PropertyToID("_TreeHitParams");
    private static readonly int COLOR_ID = Shader.PropertyToID("_TreeHitColor");

    // 이보다 옛날에 맞은 것으로 채워 처음엔 아무 나무도 번쩍이지 않게 한다.
    private const float NEVER = -1000f;

    private readonly IForest _forest;
    private readonly HitFeelSettings _settings;
    private readonly CompositeDisposable _disposables = new();
    private readonly float[] _times = new float[TreeHitMap.SIZE * TreeHitMap.SIZE];
    private Texture2D _texture;
    private bool _isDirty;

    public TreeHitReactor(IForest _forest, HitFeelSettings _settings)
    {
        this._forest = _forest;
        this._settings = _settings;
    }

    public void Start()
    {
        Array.Fill(_times, NEVER);
        _texture = new Texture2D(TreeHitMap.SIZE, TreeHitMap.SIZE, TextureFormat.RFloat, false, true)
        {
            name = "TreeHitTimes",
            filterMode = FilterMode.Point,
            wrapMode = TextureWrapMode.Repeat,
        };
        Upload();

        Shader.SetGlobalTexture(TIMES_ID, _texture);
        Color _color = _settings.TreeFlashColor;
        Shader.SetGlobalVector(COLOR_ID, new Vector4(_color.r, _color.g, _color.b, _settings.TreeFlashStrength));
        Shader.SetGlobalVector(PARAMS_ID, new Vector4(1f / _forest.Grid.Spacing, _settings.TreeFlashSeconds, _settings.TreeShakeSeconds, _settings.TreeShakeDistance));

        _forest.OnTreeHit.Subscribe(HandleHit).AddTo(_disposables);
        // 그리기 바로 앞에서 그 프레임에 맞은 것을 한 번에 올린다.
        Observable.EveryUpdate(UnityFrameProvider.PreLateUpdate).Where(_ => _isDirty).Subscribe(_ => Upload()).AddTo(_disposables);
    }

    private void HandleHit(ForestHit _hit)
    {
        // 쓰러진 나무는 튀어 오르는 연출(TreePopRenderer)이 따로 번쩍인다.
        if (_hit.IsFelled)
        {
            return;
        }

        _times[TreeHitMap.PixelOf(_hit.Position, _forest.Grid.Spacing)] = Time.time;
        _isDirty = true;
    }

    private void Upload()
    {
        _isDirty = false;
        _texture.SetPixelData(_times, 0);
        _texture.Apply(false);
    }

    public void Dispose()
    {
        _disposables.Dispose();
        // 간격 0 = 셰이더가 지도를 읽지 않는다.
        Shader.SetGlobalVector(PARAMS_ID, Vector4.zero);
        if (_texture != null)
        {
            Object.Destroy(_texture);
        }
    }
}
