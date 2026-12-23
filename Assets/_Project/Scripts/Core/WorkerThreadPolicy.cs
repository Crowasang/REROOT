using System;

// 유니티 작업 스레드 수 규칙(순수). 유니티는 코어 수만큼 만들지만, 이 게임의 일감은 잘고 많아 스레드가 일보다 기다리며 헛도는 데 CPU를 더 쓴다.
// 숲을 볼 때 11개는 평균 1.4코어, 4개는 0.7코어를 썼고 메인 스레드 시간은 같았다(2026-12-23, i5-12400F).
public static class WorkerThreadPolicy
{
    private const int MAX_WORKERS = 4;

    /// <summary>쓸 작업 스레드 수. 원래 적은 PC는 그대로 둔다.</summary>
    public static int Count(int _available) => Math.Min(_available, MAX_WORKERS);
}
