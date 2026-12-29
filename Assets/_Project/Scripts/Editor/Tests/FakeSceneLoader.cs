using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using R3;

// 씬을 실제로 바꾸지 않고 요청만 기록한다.
internal sealed class FakeSceneLoader : ISceneLoader
{
    public readonly List<SceneId> Loaded = new();
    private readonly ReactiveProperty<bool> _isLoading = new(false);

    public ReadOnlyReactiveProperty<bool> IsLoading => _isLoading;

    public UniTask LoadAsync(SceneId _scene)
    {
        Loaded.Add(_scene);
        return UniTask.CompletedTask;
    }
}
