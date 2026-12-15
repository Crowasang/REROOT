using NUnit.Framework;

// 쓰러진 나무 목재가 갈 곳: 일꾼이 벴으면 늘 일꾼 가방, 플레이어는 마지막 강화가 있으면 분쇄기.
public class FellerRouteTests
{
    [Test]
    public void Crew_AlwaysGoesToCrewBackpack()
    {
        Assert.AreEqual(FellerRouteKind.CrewBackpack, FellerRoute.For(true, true));
        Assert.AreEqual(FellerRouteKind.CrewBackpack, FellerRoute.For(true, false));
    }

    [Test]
    public void Player_WithWoodToGrinder_GoesToGrinder()
    {
        Assert.AreEqual(FellerRouteKind.Grinder, FellerRoute.For(false, true));
    }

    [Test]
    public void Player_Default_GoesToPlayerBackpack()
    {
        Assert.AreEqual(FellerRouteKind.PlayerBackpack, FellerRoute.For(false, false));
    }
}
