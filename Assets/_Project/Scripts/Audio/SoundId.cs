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
}
