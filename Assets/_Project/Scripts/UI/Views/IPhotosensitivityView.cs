using R3;

// 번쩍임(광과민성) 경고 화면. 아무 키나 화면을 누른 것만 알린다.
public interface IPhotosensitivityView
{
    Observable<Unit> OnContinue { get; }

    void SetVisible(bool _isVisible);
}
