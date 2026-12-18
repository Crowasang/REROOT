// 협동 씬이 준비됐다고 알리는 쪽(CoopLoadingReporter)이 쓴다. 둘 다 오면 로딩 화면이 닫힌다.
public interface ILoadingReporter
{
    void ReportPlayerReady();

    void ReportForestReady();
}
