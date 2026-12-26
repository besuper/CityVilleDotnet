using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.FranchiseLocation;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectHarvestCycleTest
{
    private const long OneHourMs = 3_600_000;

    [Fact]
    public void WorldObject_CanHarvest_ResidenceJustPlanted_ReturnsFalse()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime());

        residence.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_CanHarvest_ResidenceAfterGrowTime_ReturnsTrue()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime() - OneHourMs);

        residence.CanHarvest().Should().BeTrue();
    }

    [Fact]
    public void WorldObject_Harvest_GrownResidence_ReplantsAtActionTime()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "res_cottage3", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime() - OneHourMs);
        var actionTime = ServerUtils.GetCurrentTime();

        var (coinYield, _) = residence.Harvest(actionTime);

        coinYield.Should().Be(20);
        residence.State.Should().Be(WorldObjectState.Planted);
        residence.PlantTime.Should().Be(actionTime);
        residence.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_Harvest_GrownPlot_PlowsAndClearsContract()
    {
        var faker = new Faker();
        var plot = faker.WorldObject(itemName: "plot_crop", className: BuildingClassType.Plot, contractName: "plot_strawberries", state: WorldObjectState.Grown);

        var (coinYield, _) = plot.Harvest();

        coinYield.Should().Be(50);
        plot.State.Should().Be(WorldObjectState.Plowed);
        plot.ContractName.Should().BeNull();
        plot.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_OpenBusiness_Closed_OpensWithNoVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);

        business.OpenBusiness(playerLevel: 1);

        business.State.Should().Be(WorldObjectState.Open);
        business.Visits.Should().Be(0);
        business.NeverOpened.Should().BeFalse();
        business.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_OpenBusiness_AlreadyOpen_ThrowsException()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Open);

        var act = () => business.OpenBusiness(playerLevel: 1);

        act.Should().Throw<Exception>();
    }

    [Fact]
    public void WorldObject_UpdateVisits_BelowCommodityReq_StaysOpen()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(playerLevel: 1);

        business.UpdateVisits(14);

        business.State.Should().Be(WorldObjectState.Open);
        business.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_UpdateVisits_OpenWithoutVisits_StartsFromZero()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Open);

        business.UpdateVisits(4);

        business.Visits.Should().Be(4);
    }

    [Fact]
    public void WorldObject_UpdateVisits_ReachesCommodityReq_BecomesClosedHarvestable()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(playerLevel: 1);

        business.UpdateVisits(15);

        business.State.Should().Be(WorldObjectState.ClosedHarvestable);
        business.CanHarvest().Should().BeTrue();
    }

    [Fact]
    public void WorldObject_UpdateVisits_AlreadyClosedHarvestable_IsIgnored()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(playerLevel: 1);
        business.UpdateVisits(15);

        business.UpdateVisits(5);

        business.State.Should().Be(WorldObjectState.ClosedHarvestable);
        business.Visits.Should().Be(15);
    }

    [Fact]
    public void WorldObject_Harvest_Business_ClosesAndResetsVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(playerLevel: 1);
        business.UpdateVisits(15);

        business.Harvest();

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);
        business.CanHarvest().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_HarvestFranchise_ClosedHarvestableBusiness_KeepsOwnHarvest()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(playerLevel: 1);
        business.UpdateVisits(15);
        business.SetFranchiseLocation(faker.FranchiseLocation(commodityLeft: 10), faker.Random.String2(64));

        business.HarvestFranchise(playerLevel: 1);

        business.IsFranchiseSupplied().Should().BeFalse();
        business.State.Should().Be(WorldObjectState.ClosedHarvestable);
        business.Visits.Should().Be(15);
        business.CanHarvest().Should().BeTrue();
    }

    [Fact]
    public void WorldObject_Plow_PlantedPlot_ClearsContract()
    {
        var faker = new Faker();
        var plot = faker.WorldObject(itemName: "plot_crop", className: BuildingClassType.Plot, contractName: "plot_strawberries", state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime());

        plot.Plow();

        plot.State.Should().Be(WorldObjectState.Plowed);
        plot.ContractName.Should().BeNull();
        plot.PlantTime.Should().BeNull();
    }

    [Fact]
    public void WorldObject_UpgradeBuilding_Business_CanBeHarvestedThenReopened()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        var gameItem = GameSettingsManager.Instance.GetItem("test_bus_upgradable")!;

        business.UpgradeBuilding(gameItem, "test_bus_upgradable_2");

        business.CanHarvest().Should().BeTrue();

        business.Harvest();

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);

        business.OpenBusiness(playerLevel: 1);

        business.State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public void WorldObject_UpgradeBuilding_TicketBoothJustPlanted_CanBeHarvested()
    {
        var faker = new Faker();
        var booth = faker.WorldObject(itemName: "test_ticket_booth_2", className: BuildingClassType.Municipal, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime());
        var gameItem = GameSettingsManager.Instance.GetItem("test_ticket_booth_2")!;

        booth.CanHarvest().Should().BeFalse();

        booth.UpgradeBuilding(gameItem.GetFirstDeriveItem(gameItem), "test_ticket_booth_3");

        booth.ItemName.Should().Be("test_ticket_booth_3");
        booth.CanHarvest().Should().BeTrue();
    }
}
