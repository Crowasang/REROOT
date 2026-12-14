// 협동 판 상태. Playing = 나무를 베는 중, Rerooting = REROOT 화면(씨앗 강화, 호스트가 Start를 누를 때까지), Ended = 엔딩 뒤, Cleared = 숲을 다 벴고 세계수를 기다림, Planting = 세계수가 쓰러져 씨앗 심기 연출 중.
// 숫자로 저장·동기화되므로 새 값은 맨 뒤에 붙인다.
public enum CoopRunState
{
    Playing,
    Rerooting,
    // 세계수(100만 번째)까지 벴다(엔딩). REROOT·나무 세기를 하지 않는다. 세이브에 남아 다시 열어도 엔딩 뒤 상태다.
    Ended,
    // 숲 나무(999,999그루)를 다 벴다. 보라 안개가 걷히고 북쪽 벽이 열려 세계수를 기다린다. REROOT·나무 세기를 하지 않는다. 세이브에 남는다.
    Cleared,
    // 세계수가 쓰러져 씨앗 심기 연출 중(모두 조작 못 함). 연출이 끝나면 Ended. 세이브에는 Cleared로 남는다(호스트가 나가면 다시 세계수를 벤다).
    Planting,
}
