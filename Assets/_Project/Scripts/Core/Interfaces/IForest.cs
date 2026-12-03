using R3;

// 벌목할 나무들이 놓인 숲. 세션마다 새로 깔고, 쓰러진 나무와 다 베었는지를 알린다.
public interface IForest
{
    // 아직 다 쓰러지지 않은 나무 수
    int RemainingCount { get; }

    // 나무가 맞을 때마다(쓰러지는 타격 포함, IsFelled로 구분). 효과음, 타격 이펙트가 구독한다.
    Observable<Trees> OnTreeHit { get; }

    // 나무 한 그루가 쓰러지는 연출까지 끝났을 때. 보상, 시간 보너스 등이 구독한다.
    Observable<Trees> OnTreeFelled { get; }

    // 마지막 나무가 쓰러졌을 때. OnTreeFelled 구독자가 모두 처리된 뒤에 발행된다.
    Observable<Unit> OnCleared { get; }

    // 기존 나무를 치우고 스테이지의 나무 2종을 덩어리로 섞어 숲을 새로 깐다.
    void Spawn(StageData _stage);

    // 배치 지터, 회전, 바깥 나무 경계를 모두 이 seed에서 만든다. 같은 seed면 어느 컴퓨터에서든 같은 숲이 깔린다.
    void Spawn(StageData _stage, int _seed);

    // 이번에 깐 전체 나무 수(쓰러진 것 포함)
    int SpawnedCount { get; }

    // 나무의 번호(깔린 순서). 없으면 -1. OnTreeFelled를 받는 동안에는 쓰러진 그 나무의 번호도 돌려준다.
    int IndexOf(Trees _tree);

    // 번호로 나무를 찾는다. 이미 쓰러졌거나 범위 밖이면 null.
    Trees GetAt(int _index);

    // 연출·이벤트(OnTreeHit/OnTreeFelled/OnCleared) 없이 해당 번호 나무의 체력을 맞춘다. 0이면 나무를 바로 치운다.
    // 이미 치워진 칸이나 범위 밖이면 무시한다. 중간 참가자가 서버 체력표를 받을 때 쓴다.
    void SetHealthWithoutEffects(int _index, int _health);
}
