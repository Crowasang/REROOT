using UnityEngine;

// 협동 플레이어가 처음 서는 자리. 숲 가운데(나무를 비워 둔 곳) 둘레에 사람마다 조금씩 떨어진 자리를 준다.
public interface ICoopSpawnPoint
{
    Vector3 PositionFor(ulong _clientId);
}
