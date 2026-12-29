// 협동 씬으로 넘어가기(NGO 씬 관리). 호스트가 부르면 참가자도 같은 씬으로 따라온다.
public interface ICoopSceneSwitcher
{
    /// <summary>지금 화면이 협동 씬인지.</summary>
    bool IsInCoopScene { get; }

    void LoadCoopScene();
}
