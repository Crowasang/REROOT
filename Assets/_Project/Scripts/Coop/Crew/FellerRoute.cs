// 쓰러진 나무 목재가 갈 곳(순수). 일꾼이 벴으면 늘 일꾼 가방(마지막 운반 강화는 일꾼에게 걸지 않는다).
public static class FellerRoute
{
    public static FellerRouteKind For(bool _isCrew, bool _woodToGrinder)
    {
        if (_isCrew)
        {
            return FellerRouteKind.CrewBackpack;
        }

        return _woodToGrinder ? FellerRouteKind.Grinder : FellerRouteKind.PlayerBackpack;
    }
}
