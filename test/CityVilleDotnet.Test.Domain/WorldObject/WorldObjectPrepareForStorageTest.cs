using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectPrepareForStorageTest
{
    private static int RequiredLevel => GameSettingsManager.Instance.GetSettings().BusinessUpgradesRequiredLevel;

    [Fact]
    public void WorldObject_PrepareForStorage_OpenBusiness_ClosesAndResetsVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(5);

        business.PrepareForStorage(RequiredLevel);

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_ClosedHarvestable_ClosesAndResetsVisits()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(15);

        business.PrepareForStorage(RequiredLevel);

        business.State.Should().Be(WorldObjectState.Closed);
        business.Visits.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_OpenUpgradable_UndoesOpenUpgradeAction()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);

        business.PrepareForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_OpenBelowRequiredLevel_KeepsUpgradeActions()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Open);
        business.SetUpgradeAction(3);

        business.PrepareForStorage(RequiredLevel - 1);

        business.UpgradeActionCount.Should().Be(3);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_ClosedHarvestable_DecrementsUpgradeActionsEvenBelowRequiredLevel()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(10);
        business.SetUpgradeAction(3);

        business.PrepareForStorage(RequiredLevel - 1);

        business.UpgradeActionCount.Should().Be(2);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_ClosedBusiness_KeepsUpgradeActions()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.SetUpgradeAction(3);

        business.PrepareForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(3);
        business.State.Should().Be(WorldObjectState.Closed);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_UpgradeActionsAtZero_StaysAtZero()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_bus_upgradable", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        business.OpenBusiness(RequiredLevel);
        business.UpdateVisits(10);
        business.SetUpgradeAction(0);

        business.PrepareForStorage(RequiredLevel);

        business.UpgradeActionCount.Should().Be(0);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_PlantedFactory_IsPlowed()
    {
        var faker = new Faker();
        var factory = faker.WorldObject(className: BuildingClassType.Factory, contractName: faker.Random.String2(64), state: WorldObjectState.Planted);

        factory.PrepareForStorage(RequiredLevel);

        factory.State.Should().Be(WorldObjectState.Plowed);
        factory.ContractName.Should().BeNull();
    }

    [Fact]
    public void WorldObject_PrepareForStorage_SocialBusiness_KeepsState()
    {
        var faker = new Faker();
        var socialBusiness = faker.WorldObject(className: BuildingClassType.SocialBusiness, state: WorldObjectState.Open);

        socialBusiness.PrepareForStorage(RequiredLevel);

        socialBusiness.State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public void WorldObject_PrepareForStorage_NotBusiness_KeepsState()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_family_house", className: BuildingClassType.Residence, state: WorldObjectState.Open);

        residence.PrepareForStorage(RequiredLevel);

        residence.State.Should().Be(WorldObjectState.Open);
    }
}
