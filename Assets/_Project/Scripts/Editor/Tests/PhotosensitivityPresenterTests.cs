using NUnit.Framework;
using R3;
using UnityEditor;

// 번쩍임 경고: 게임을 켠 뒤 처음 한 번만 보이고, 넘기면 메인 화면으로 돌아와도 다시 보이지 않는다.
public class PhotosensitivityPresenterTests
{
    private sealed class FakeView : IPhotosensitivityView
    {
        public readonly Subject<Unit> Continue = new();
        public bool IsVisible;

        public Observable<Unit> OnContinue => Continue;

        public void SetVisible(bool _isVisible) => IsVisible = _isVisible;
    }

    [Test]
    public void FirstTitle_ShowsWarning()
    {
        FakeView _view = new();
        using PhotosensitivityPresenter _presenter = new(_view, new LaunchNotice());

        _presenter.Start();

        Assert.IsTrue(_view.IsVisible);
    }

    [Test]
    public void Continue_HidesWarning()
    {
        FakeView _view = new();
        using PhotosensitivityPresenter _presenter = new(_view, new LaunchNotice());
        _presenter.Start();

        _view.Continue.OnNext(Unit.Default);

        Assert.IsFalse(_view.IsVisible);
    }

    [Test]
    public void BackToTitle_DoesNotShowAgain()
    {
        LaunchNotice _notice = new();
        FakeView _first = new();
        using PhotosensitivityPresenter _firstPresenter = new(_first, _notice);
        _firstPresenter.Start();
        _first.Continue.OnNext(Unit.Default);

        FakeView _second = new() { IsVisible = true };
        using PhotosensitivityPresenter _secondPresenter = new(_second, _notice);
        _secondPresenter.Start();

        Assert.IsFalse(_second.IsVisible);
    }

    [TestCase(PhotosensitivityPanelBuilder.TITLE)]
    [TestCase(PhotosensitivityPanelBuilder.BODY)]
    [TestCase(PhotosensitivityPanelBuilder.HINT)]
    public void Text_HasKorean(string _english)
    {
        LocalizationTable _table = AssetDatabase.LoadAssetAtPath<LocalizationTable>("Assets/_Project/Data/Localization/LocalizationTable_01_Default.asset");

        Assert.IsTrue(_table.TryGetKorean(_english, out string _korean) && _korean.Length > 0);
    }
}
