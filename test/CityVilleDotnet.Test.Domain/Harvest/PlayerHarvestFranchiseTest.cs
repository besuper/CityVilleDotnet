using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Harvest;

// test_bus_franchise drops 5 coins and 1 goods per sale, commodityReq is 15
[Collection("Domain")]
public class PlayerHarvestFranchiseTest
{
    // Business::makeDoobers => ceil(coins * npcCount * ratingScale), goods * commodityReq
    [Theory]
    [InlineData(0, 7, 35)]
    [InlineData(1, 7, 42)]
    [InlineData(2, 7, 49)]
    [InlineData(3, 7, 60)]
    [InlineData(4, 7, 70)]
    [InlineData(5, 7, 105)]
    public void Player_HarvestFranchise_StarRating_ScalesCoins(int starRating, int npcCount, int expectedCoins)
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetGoods(0);
        var business = faker.WorldObject(itemName: "test_bus_franchise", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.SetFranchiseLocation(faker.FranchiseLocation(commodityLeft: 15, starRating: starRating), faker.Random.String2(64));
        var coinsBefore = player.Gold;

        player.HarvestFranchise(business, npcCount);

        (player.Gold - coinsBefore).Should().Be(expectedCoins);
        player.Goods.Should().Be(15);
    }

    [Theory]
    [InlineData(-5, 0, 0)]
    [InlineData(0, 0, 0)]
    [InlineData(10, 0, 60)]
    [InlineData(5000, 0, 60)]
    [InlineData(15, 15, 90)]
    [InlineData(5000, 15, 90)]
    public void Player_HarvestFranchise_NpcCount_IsCapped(int npcCount, int visits, int expectedCoins)
    {
        var faker = new Faker();
        var player = faker.Player();
        var business = faker.WorldObject(itemName: "test_bus_franchise", className: BuildingClassType.Business, state: WorldObjectState.Closed);

        if (visits > 0)
        {
            business.OpenBusiness(playerLevel: 1);
            business.UpdateVisits(visits);
        }

        business.SetFranchiseLocation(faker.FranchiseLocation(commodityLeft: 15), faker.Random.String2(64));
        var coinsBefore = player.Gold;

        player.HarvestFranchise(business, npcCount);

        (player.Gold - coinsBefore).Should().Be(expectedCoins);
    }

    [Fact]
    public void Player_HarvestFranchise_StarLevelUp_UsesPreviousRating()
    {
        var faker = new Faker();
        var player = faker.Player();
        var location = faker.FranchiseLocation(commodityLeft: 15, customersServed: 4, starRating: 1);
        var business = faker.WorldObject(itemName: "test_bus_franchise", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.SetFranchiseLocation(location, faker.Random.String2(64));
        var coinsBefore = player.Gold;

        player.HarvestFranchise(business, npcCount: 10);

        location.StarRating.Should().Be(2);
        (player.Gold - coinsBefore).Should().Be(60);
    }
}
