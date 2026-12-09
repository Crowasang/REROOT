// 협동 판 상태. Playing = 나무를 베는 중, Rerooting = REROOT 화면(씨앗 강화, 호스트가 Start를 누를 때까지), Ended = 엔딩 뒤.
public enum CoopRunState
{
    Playing,
    Rerooting,
    // 100만 그루를 다 벴다(엔딩). REROOT·나무 세기를 하지 않는다. 세이브에 남아 다시 열어도 엔딩 뒤 상태다.
    Ended,
}
