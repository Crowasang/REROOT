// 쓰러진 나무 목재가 갈 곳(순수). 일꾼이 벴으면 늘 일꾼 가방. 플레이어가 벤 것은 가방, 정화의 물결로 벤 것만 분쇄기.
public static class FellerRoute
{
    public static FellerRouteKind For(bool _isCrew, bool _isWave)
    {
        if (_isCrew)
        {
            return FellerRouteKind.CrewBackpack;
        }

        return _isWave ? FellerRouteKind.Grinder : FellerRouteKind.PlayerBackpack;
    }
}
