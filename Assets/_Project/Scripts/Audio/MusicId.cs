// 배경음 종류. 실제 곡은 SoundLibrary에서 연결한다.
public enum MusicId
{
    Forest,
    // 새 값은 항상 맨 뒤에 붙인다. 중간에 넣으면 SoundLibrary에 저장된 번호가 밀린다.
    Title,
    Credits,
}
