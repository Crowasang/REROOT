// 협동 세션이 끝나 메인 화면으로 돌아왔을 때 보여 줄 이유("Host left" 등)를 맡아 둔다.
public interface ICoopSession
{
    /// <summary>맡겨 둔 이유(영어 원문)를 꺼내고 비운다. 없으면 빈 문자열.</summary>
    string TakePendingMessage();
}
