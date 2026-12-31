using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectTest
{
    [Fact]
    public void WorldObject_MarkFreeItemGiven_SetsFlag()
    {
        var faker = new Faker();
        var building = faker.WorldObject();

        building.GivenFreeItem.Should().BeFalse();

        building.MarkFreeItemGiven();

        building.GivenFreeItem.Should().BeTrue();
    }

    [Fact]
    public void WorldObject_Rename_SetsCustomName()
    {
        var faker = new Faker();
        var building = faker.WorldObject();
        var name = faker.Random.String2(30);

        building.CustomName.Should().BeNull();

        building.Rename(name);

        building.CustomName.Should().Be(name);
    }

    [Fact]
    public void WorldObject_SetSignMessage_ReplacesMessage()
    {
        var faker = new Faker();
        var sign = faker.WorldObject();
        var message = faker.Random.String2(10);

        sign.SignMessage.Should().BeNull();

        sign.SetSignMessage(faker.Random.String2(10));
        sign.SetSignMessage(message);

        sign.SignMessage.Should().Be(message);
    }

    [Fact]
    public void WorldObject_SetSignMessage_TooLong_TruncatesTo10Characters()
    {
        var faker = new Faker();
        var sign = faker.WorldObject();
        var message = faker.Random.String2(11);

        sign.SetSignMessage(message);

        sign.SignMessage.Should().Be(message[..10]);
    }

    [Fact]
    public void WorldObject_AddBonusPopulation_ClampsToMaxIncrease()
    {
        var faker = new Faker();
        // res_cottage3 population is min=20 max=80, so the bonus is capped at 60
        var residence = faker.WorldObject(itemName: "res_cottage3");

        var applied = residence.AddBonusPopulation(100);

        applied.Should().Be(60);
        residence.GetBonusPopulation().Should().Be(60);
    }

    [Fact]
    public void WorldObject_GetPopulationYields_Multipop_BonusOnlyOnFirstPopulation()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_multipop_house");
        residence.AddBonusPopulation(15);

        var yields = residence.GetPopulationYields();

        yields.Select(x => (x.Population.Id, x.Yield)).Should().Equal(("citizen", 35), ("ghost", 50));
    }

    [Fact]
    public void WorldObject_GetPopulationYields_NotMultipop_ReturnsOnlyFirstPopulation()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_singlepop_house");

        var yields = residence.GetPopulationYields();

        yields.Select(x => (x.Population.Id, x.Yield)).Should().Equal(("citizen", 100));
    }

    [Fact]
    public void WorldObject_AddBonusPopulation_AccumulatesAcrossCalls()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "res_cottage3");

        residence.AddBonusPopulation(10).Should().Be(10);
        residence.AddBonusPopulation(10).Should().Be(10);

        residence.GetBonusPopulation().Should().Be(20);
    }

    [Fact]
    public void WorldObject_AddBonusPopulation_ItemWithoutPopulation_ReturnsZero()
    {
        var faker = new Faker();
        var decoration = faker.WorldObject(itemName: "deco_tree");

        var applied = decoration.AddBonusPopulation(10);

        applied.Should().Be(0);
        decoration.GetBonusPopulation().Should().Be(0);
    }

    [Fact]
    public void WorldObject_StartRemodel_SetsSkinAndResetsBuilds()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_base");

        residence.StartRemodel("test_res_skin");

        residence.IsRemodeling().Should().BeTrue();
        residence.RemodelItemName.Should().Be("test_res_skin");
        residence.RemodelBuilds.Should().Be(0);
    }

    [Fact]
    public void WorldObject_AddRemodelBuild_ReturnsTrueWhenGateIsReached()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_base");
        residence.StartRemodel("test_res_skin");

        residence.AddRemodelBuild().Should().BeFalse();
        residence.AddRemodelBuild().Should().BeFalse();
        residence.AddRemodelBuild().Should().BeTrue();

        residence.RemodelBuilds.Should().Be(3);
    }

    [Fact]
    public void WorldObject_AddRemodelBuild_NotRemodeling_ThrowsException()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_base");

        var act = () => residence.AddRemodelBuild();

        act.Should().Throw<Exception>();
    }

    [Fact]
    public void WorldObject_GetRemodelRequiredBuilds_SkinItem_ResolvesFromBaseItem()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_skin");
        residence.StartRemodel("test_res_skin_premium");

        residence.GetRemodelRequiredBuilds().Should().Be(3);
    }

    [Fact]
    public void WorldObject_FinishRemodel_SwapsItemNameAndReturnsXp()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_base");
        residence.StartRemodel("test_res_skin");

        var xp = residence.FinishRemodel();

        xp.Should().Be(4);
        residence.ItemName.Should().Be("test_res_skin");
        residence.IsRemodeling().Should().BeFalse();
        residence.RemodelBuilds.Should().BeNull();
    }

    [Fact]
    public void WorldObject_FinishRemodel_NotRemodeling_ThrowsException()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_res_base");

        var act = () => residence.FinishRemodel();

        act.Should().Throw<Exception>();
    }

    [Fact]
    public void WorldObject_RollRandomZooAnimal_ReturnsAnimalFromLootTableAndStoresIt()
    {
        var faker = new Faker();
        var enclosure = faker.WorldObject(itemName: "test_enclosure");

        var animal = enclosure.RollRandomZooAnimal();

        animal.Should().BeOneOf("test_animal_common", "test_animal_uncommon", "test_animal_rare");
        enclosure.StorageItems.Should().ContainSingle(x => x.Name == animal);
    }

    [Fact]
    public void WorldObject_RollRandomZooAnimal_NoLootTable_ThrowsException()
    {
        var faker = new Faker();
        var enclosure = faker.WorldObject(itemName: "unknown_enclosure");

        var act = () => enclosure.RollRandomZooAnimal();

        act.Should().Throw<Exception>();
    }

    [Theory]
    [InlineData(BuildingClassType.Residence, WorldObjectState.Planted)]
    [InlineData(BuildingClassType.Municipal, WorldObjectState.Planted)]
    [InlineData(BuildingClassType.Business, WorldObjectState.Closed)]
    [InlineData(BuildingClassType.Factory, WorldObjectState.Plowed)]
    [InlineData(BuildingClassType.Ship, WorldObjectState.Plowed)]
    [InlineData(BuildingClassType.Headquarter, WorldObjectState.Base)]
    [InlineData(BuildingClassType.Decoration, WorldObjectState.Static)]
    public void WorldObject_FinishConstruction_SetsClientConstructedState(BuildingClassType className, WorldObjectState expectedState)
    {
        var faker = new Faker();
        var building = faker.WorldObject(className: className, state: WorldObjectState.Planted);

        building.SetAsConstructionSite("construction_3x3_2stage", 2);
        building.State.Should().Be(WorldObjectState.Static);

        building.FinishConstruction();

        building.ClassName.Should().Be(className);
        building.State.Should().Be(expectedState);
        building.PlantTime.Should().NotBeNull();
    }

    [Fact]
    public void WorldObject_OpenBusiness_TimedSupplyFerryShip_Opens()
    {
        var faker = new Faker();
        var ferry = faker.WorldObject(itemName: "test_ferry_ship", className: BuildingClassType.FerryShip, state: WorldObjectState.Closed);

        ferry.OpenBusiness(1);

        ferry.State.Should().Be(WorldObjectState.Open);
        ferry.PlantTime.Should().NotBeNull();
    }
}
