using System.Threading;
using Cysharp.Threading.Tasks;

// 내 둘레 나무가 화면에 나올 준비가 됐는지(로딩 화면을 닫을 때를 정하는 데 쓴다).
public interface INearTrees
{
    /// <summary>지금 자리 둘레의 나무를 다 꺼내고 한 번 그려질 때까지 기다린다.</summary>
    UniTask WaitShownAsync(CancellationToken _token);
}
