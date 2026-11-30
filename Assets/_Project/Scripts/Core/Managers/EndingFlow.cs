using System;
using Cysharp.Threading.Tasks;
using R3;
using UnityEngine;
using VContainer.Unity;

// 엔딩 씬의 버튼 처리: 숲으로 돌아가거나(진행은 그대로) 게임을 끈다.
public sealed class EndingFlow : IStartable, IDisposable
{
    private readonly IEndingView _view;
    private readonly ISceneLoader _sceneLoader;
    private readonly CompositeDisposable _disposables = new();

    public EndingFlow(IEndingView _view, ISceneLoader _sceneLoader)
    {
        this._view = _view;
        this._sceneLoader = _sceneLoader;
    }

    public void Start()
    {
        // 씬 전환은 한 번만.
        _view.OnBackClicked.Take(1).Subscribe(_ => _sceneLoader.LoadAsync(SceneId.Game).Forget()).AddTo(_disposables);
        _view.OnQuitClicked.Subscribe(_ => Quit()).AddTo(_disposables);
    }

    public void Dispose()
    {
        _disposables.Dispose();
    }

    private static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
