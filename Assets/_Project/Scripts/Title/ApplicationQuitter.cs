using UnityEngine;

// 게임을 끈다. 빌드에서는 Application.Quit, 에디터에서는 플레이 모드를 끝낸다.
public sealed class ApplicationQuitter : IApplicationQuitter
{
    public void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
