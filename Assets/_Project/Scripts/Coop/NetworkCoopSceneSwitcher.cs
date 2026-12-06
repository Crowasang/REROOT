using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// NGO 씬 관리로 협동 씬을 불러온다(호스트만). 참가자는 접속할 때 NGO가 호스트의 씬으로 맞춰 준다(중간 참가 포함).
public sealed class NetworkCoopSceneSwitcher : ICoopSceneSwitcher
{
    private static readonly string COOP_SCENE_NAME = SceneLoader.GetSceneName(SceneId.Coop);

    private readonly NetworkManager _networkManager;

    public NetworkCoopSceneSwitcher(NetworkManager _networkManager)
    {
        this._networkManager = _networkManager;
    }

    public bool IsInCoopScene => SceneManager.GetActiveScene().name == COOP_SCENE_NAME;

    public void LoadCoopScene()
    {
        SceneEventProgressStatus _status = _networkManager.SceneManager.LoadScene(COOP_SCENE_NAME, LoadSceneMode.Single);
        if (_status != SceneEventProgressStatus.Started)
        {
            Debug.LogWarning($"[NetworkCoopSceneSwitcher] 협동 씬을 불러오지 못함: {_status}");
        }
    }
}
