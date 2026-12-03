using R3;
using UnityEngine;
using VContainer;

// 접속 전에 화면을 비추는 씬 카메라. 내 플레이어가 생기면 꺼지고(1인칭 카메라·AudioListener로 넘김), 사라지면 다시 켜진다.
public class LobbyCamera : MonoBehaviour
{
    [Inject]
    public void Construct(ILocalPlayer _localPlayer)
    {
        _localPlayer.Player.Subscribe(_player => gameObject.SetActive(_player == null)).AddTo(this);
    }
}
