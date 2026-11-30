using NUnit.Framework;
using R3;

// 엔딩 화면: 숲으로 돌아가기
public class EndingFlowTests
{
    private sealed class FakeEndingView : IEndingView
    {
        public readonly Subject<Unit> BackClicks = new();
        public readonly Subject<Unit> QuitClicks = new();
        public Observable<Unit> OnBackClicked => BackClicks;
        public Observable<Unit> OnQuitClicked => QuitClicks;
    }

    [Test]
    public void Back_LoadsGameSceneOnce()
    {
        FakeEndingView _view = new();
        FakeSceneLoader _loader = new();
        EndingFlow _flow = new(_view, _loader);
        _flow.Start();

        _view.BackClicks.OnNext(Unit.Default);
        _view.BackClicks.OnNext(Unit.Default);
        _flow.Dispose();

        CollectionAssert.AreEqual(new[] { SceneId.Game }, _loader.Loaded);
    }
}
