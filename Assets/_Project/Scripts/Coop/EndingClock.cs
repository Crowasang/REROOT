// 엔딩 창에 보일 걸린 시간(순수). 크레딧이 시작될 때 한 번 멈추고, 판이 끝날 때는 그 값을 그대로 쓴다(크레딧 길이를 더하지 않음).
public static class EndingClock
{
    /// <summary>이미 멈춘 값(0보다 큼)이 있으면 그대로, 없으면 지금 걸린 시간</summary>
    public static double Freeze(double _frozen, double _now)
    {
        return _frozen > 0d ? _frozen : _now;
    }
}
