using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectBusinessStorageTest
{
    private static int RequiredLevel => GameSettingsManager.Instance.GetSettings().BusinessUpgradesRequiredLevel;

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_OpenBusiness_ClosesAndResetsVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(5);

        business.PrepareBusinessForStorage(RequiredLevel);

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_ClosedHarvestable_ClosesAndResetsVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(15);

        business.PrepareBusinessForStorage(RequiredLevel);

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_OpenUpgradable_UndoesOpenUpgradeAction()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);

        business.PrepareBusinessForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_OpenBelowRequiredLevel_KeepsUpgradeActions()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Open);
        business.SetUpgradeAction(3);

        business.PrepareBusinessForStorage(RequiredLevel - 1);

        business.UpgradeActionCount.Should().Be(3);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_ClosedHarvestable_DecrementsUpgradeActionsEvenBelowRequiredLevel()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(10);
        business.SetUpgradeAction(3);

        business.PrepareBusinessForStorage(RequiredLevel - 1);

        business.UpgradeActionCount.Should().Be(2);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_ClosedBusiness_KeepsUpgradeActions()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.SetUpgradeAction(3);

        business.PrepareBusinessForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(3);
        business.State.Should().Be(WorldObjectState.Closed);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_UpgradeActionsAtZero_StaysAtZero()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(10);
        business.SetUpgradeAction(0);

        business.PrepareBusinessForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareBusinessForStorage_NotBusiness_KeepsState()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence, state: WorldObjectState.Open);

        residence.PrepareBusinessForStorage(RequiredLevel);

        residence.State.Should().Be(WorldObjectState.Open);
    }
}
