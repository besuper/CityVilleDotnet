using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.WorldObject;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.Rolls;

[Collection("Domain")]
public class PlayerLootRollTest
{
    [Fact]
    public void Player_CollectDoobersRewards_DefaultTableNotFirst_RollsFirstTable()
    {
        var faker = new Faker();
        var player = faker.Player();
        var goldBefore = player.Gold;

        player.CollectDoobersRewards("test_loot_skyscraper_3");

        player.Gold.Should().Be(goldBefore + 7);
        player.RollCounter.Should().Be(1);
    }

    [Fact]
    public void Player_CollectDoobersRewards_Collectable_AddsItToCollection()
    {
        var faker = new Faker();
        var player = faker.Player();

        player.CollectDoobersRewards("test_collectable_building");

        player.CountCollectableByName("testitem1").Should().Be(1);
        player.InventoryItems.Should().BeEmpty();
    }

    [Fact]
    public void Player_CollectUpgradeLoot_Skyscraper_RollsTableOfNewLevel()
    {
        var faker = new Faker();
        var player = faker.Player();
        var skyscraper = faker.WorldObject(itemName: "test_loot_skyscraper_3", className: BuildingClassType.Skyscraper);
        var goldBefore = player.Gold;

        player.CollectUpgradeLoot(skyscraper, GameSettingsManager.Instance.GetItem("test_loot_skyscraper_1")!);

        player.Gold.Should().Be(goldBefore + 7);
        player.RollCounter.Should().Be(1);
    }

    [Fact]
    public void Player_CollectUpgradeLoot_NoUpgradeLootTable_DoesNotRoll()
    {
        var faker = new Faker();
        var player = faker.Player();
        var skyscraper = faker.WorldObject(itemName: "test_loot_skyscraper_4", className: BuildingClassType.Skyscraper);
        var goldBefore = player.Gold;

        player.CollectUpgradeLoot(skyscraper, GameSettingsManager.Instance.GetItem("test_loot_skyscraper_1")!);

        player.Gold.Should().Be(goldBefore);
        player.RollCounter.Should().Be(0);
    }

    [Fact]
    public void Player_CollectUpgradeLoot_MunicipalCenter_RollsTableOfPreviousLevel()
    {
        var faker = new Faker();
        var player = faker.Player();
        var center = faker.WorldObject(itemName: "test_loot_center_2", className: BuildingClassType.MunicipalCenter);
        var goldBefore = player.Gold;

        player.CollectUpgradeLoot(center, GameSettingsManager.Instance.GetItem("test_loot_center_1")!);

        player.Gold.Should().Be(goldBefore + 7);
        player.RollCounter.Should().Be(1);
    }

    // test_grant_sunset ends on 2026-06-15
    [Fact]
    public void Player_CollectUpgradeLoot_RainbowBeforeSunset_RollsUpgradeLoot()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 6, 1, 0, 0, 0, TimeSpan.Zero));
        var faker = new Faker();
        var player = faker.Player();
        var rainbow = faker.WorldObject(itemName: "test_loot_rainbow_2", className: BuildingClassType.RainbowDecoration);
        var goldBefore = player.Gold;

        player.CollectUpgradeLoot(rainbow, GameSettingsManager.Instance.GetItem("test_loot_rainbow_1")!);

        player.Gold.Should().Be(goldBefore + 7);
        player.RollCounter.Should().Be(1);
    }

    [Fact]
    public void Player_CollectUpgradeLoot_RainbowAfterSunset_RollsSunsetUpgradeLoot()
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 7, 1, 0, 0, 0, TimeSpan.Zero));
        var faker = new Faker();
        var player = faker.Player();
        var rainbow = faker.WorldObject(itemName: "test_loot_rainbow_2", className: BuildingClassType.RainbowDecoration);
        var goldBefore = player.Gold;

        player.CollectUpgradeLoot(rainbow, GameSettingsManager.Instance.GetItem("test_loot_rainbow_1")!);

        player.Gold.Should().Be(goldBefore + 20);
        player.RollCounter.Should().Be(1);
    }

    [Fact]
    public void Player_CollectCustomResidenceRewards_RollsFloorsInSlotOrderThenResidence()
    {
        var faker = new Faker();
        var player = faker.Player();
        var residence = faker.WorldObject(itemName: "test_loot_customres", className: BuildingClassType.CustomResidence);
        residence.FillSlot(1, "test_loot_floor_b", 5);
        residence.FillSlot(0, "test_loot_floor_a", 5);

        player.CollectCustomResidenceRewards(residence);

        player.InventoryItems.Select(x => x.Name).Where(x => x.StartsWith("test_loot_drop_"))
            .Should().Equal("test_loot_drop_a", "test_loot_drop_b", "test_loot_drop_residence");
        player.RollCounter.Should().Be(3);
    }

    // test_loot_permits_center: 2 permits at most, then 10 coins
    [Fact]
    public void Player_CollectCappedHarvestRewards_PermitCapReached_RollsDefaultTable()
    {
        var faker = new Faker();
        var player = faker.Player();
        var item = GameSettingsManager.Instance.GetItem("test_loot_permits_center")!;
        var mechanic = item.GetGameEventMechanic("harvestState")!;
        var goldBefore = player.Gold;

        player.CollectCappedHarvestRewards(item, mechanic, 1);
        player.CollectCappedHarvestRewards(item, mechanic, 1);

        player.Gold.Should().Be(goldBefore);
        player.CountInventoryItem("permits").Should().Be(2);

        player.CollectCappedHarvestRewards(item, mechanic, 1);

        player.Gold.Should().Be(goldBefore + 10);
        player.CountInventoryItem("permits").Should().Be(2);
        player.GetPermitCenterCount().Should().Be(2);
        player.RollCounter.Should().Be(3);
    }

    // test_loot_agency: 1 test_loot_crew at most (cap on the mechanic), then 10 coins
    [Fact]
    public void Player_CollectCappedHarvestRewards_CustomKeyCapReached_RollsDefaultTable()
    {
        var faker = new Faker();
        var player = faker.Player();
        var item = GameSettingsManager.Instance.GetItem("test_loot_agency")!;
        var mechanic = item.GetGameEventMechanic("harvestState")!;
        var goldBefore = player.Gold;

        player.CollectCappedHarvestRewards(item, mechanic, 1);
        player.CollectCappedHarvestRewards(item, mechanic, 1);

        player.Gold.Should().Be(goldBefore + 10);
        player.CountInventoryItem("test_loot_crew").Should().Be(1);
        player.GetItemCapCounts().Should().ContainSingle(x => x.Key == "test_loot_crew:test_loot_agency" && x.Value == 1);
        player.GetPermitCenterCount().Should().Be(0);
        player.RollCounter.Should().Be(2);
    }
}
