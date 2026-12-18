// 퀘스트 칸에 보일 한 줄. Text는 영어(뷰가 번역한다). Target이 1 이하면 진행 수를 붙이지 않는다.
public readonly struct Quest
{
    public Quest(QuestKey _key, string _text, int _progress = 0, int _target = 0)
    {
        Key = _key;
        Text = _text;
        Progress = _progress;
        Target = _target;
    }

    public QuestKey Key { get; }
    public string Text { get; }
    public int Progress { get; }
    public int Target { get; }
    public bool HasCount => Target > 1;
}
