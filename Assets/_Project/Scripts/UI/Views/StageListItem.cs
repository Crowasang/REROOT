// 스테이지 목록 창의 한 줄. 화면은 이 값만 보고 그린다.
public readonly struct StageListItem
{
    public StageListItem(int _number, string _name, bool _isUnlocked, bool _isSelected, int _requiredPrestiges)
    {
        Number = _number;
        Name = _name;
        IsUnlocked = _isUnlocked;
        IsSelected = _isSelected;
        RequiredPrestiges = _requiredPrestiges;
    }

    public int Number { get; }
    public string Name { get; }
    public bool IsUnlocked { get; }
    public bool IsSelected { get; }

    // 잠긴 스테이지가 아직 환생이 더 필요하면 그 횟수(REROOT n), 아니면 0.
    public int RequiredPrestiges { get; }
}
