// 게임에서 쓰는 효과음 종류. 실제 소리 파일은 SoundLibrary에서 연결한다.
public enum SoundId
{
    Swing,
    Chop,
    TreeFall,
    Reward,
    UiClick,
    TimeUp,
    Cleared,
    // 새 값은 항상 맨 뒤에 붙인다. 중간에 넣으면 SoundLibrary에 저장된 번호가 밀린다.
    UpgradeBuy,
    Feed,
    Jump,
    Land,
    // 길을 여는 도끼가 땅에 박히는 소리(그 자리에서)
    GiantAxe,
    // 정화의 물결이 퍼지는 소리(쓴 사람 자리에서)
    CleansingWave,
    // 세계수: 절반 넘게 맞으면 칠 때마다 삐걱(그 자리에서), 쓰러지며 우지끈, 땅에 부딪힘(화면 전체)
    WorldTreeCreak,
    WorldTreeFall,
    WorldTreeImpact,
    // 큰 통나무가 구르기 시작하는 소리(그 자리에서)
    RollingLog,
}
