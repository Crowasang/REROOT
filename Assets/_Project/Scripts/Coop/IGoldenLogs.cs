using R3;

// 내가 황금 통나무를 얻은 순간(내 화면에서만). 금색 통나무·골드 글자·소리가 구독한다.
public interface IGoldenLogs
{
    Observable<GoldenLogHit> OnGoldenLog { get; }
}
