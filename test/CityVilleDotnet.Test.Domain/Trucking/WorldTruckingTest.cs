using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Trucking;

[Collection("Domain")]
public class WorldTruckingTest
{
    private const int CenterTruckId = 2;
    private const int LeftTruckId = 3;
    private const int RightTruckId = 4;

    private static CityVilleDotnet.Domain.Entities.World CreateDepot(string dockName, WorldObjectState truckState = WorldObjectState.Locked)
    {
        var faker = new Faker();
        var dock = faker.WorldObject(itemName: dockName, className: BuildingClassType.Storage, x: 13, y: 13, worldFlatId: 1);
        var center = faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: truckState, x: 15, y: 10, worldFlatId: CenterTruckId);
        var left = faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: truckState, x: 10, y: 13, worldFlatId: LeftTruckId);
        var right = faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: truckState, x: 19, y: 13, worldFlatId: RightTruckId);
        var world = faker.World(objects: [dock, center, left, right]);
        world.CreateMacroObject("test_dock_macro", "test_dock_macro", [dock, center, left, right]);

        return world;
    }

    [Theory]
    [InlineData("test_dock_2", CenterTruckId)]
    [InlineData("test_dock_3", LeftTruckId)]
    [InlineData("test_dock_4", RightTruckId)]
    public void World_UpgradeMacroObject_UnlocksOnlyTheTrucksOfTheNewLevel(string dockName, int unlockedTruckId)
    {
        var world = CreateDepot(dockName);

        world.UpgradeMacroObject(world.GetBuildingByClientId(1), "test_dock_macro_next");

        world.MacroObjects.Should().ContainSingle().Which.ParentItemName.Should().Be("test_dock_macro_next");
        world.Objects.Where(x => x.State == WorldObjectState.Plowed).Select(x => x.WorldFlatId).Should().Equal(unlockedTruckId);
        world.Objects.Count(x => x.State == WorldObjectState.Locked).Should().Be(2);
    }

    [Fact]
    public void World_UpgradeMacroObject_PlantedTruck_KeepsItsState()
    {
        var world = CreateDepot("test_dock_2", WorldObjectState.Planted);

        world.UpgradeMacroObject(world.GetBuildingByClientId(1), "test_dock_macro_2");

        world.Objects.Count(x => x.State == WorldObjectState.Planted).Should().Be(3);
    }

    [Fact]
    public void World_UpgradeMacroObject_TruckOfAnotherMacroObject_StaysLocked()
    {
        var world = CreateDepot("test_dock_2");
        var otherTruck = new Faker().WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: WorldObjectState.Locked, x: 15, y: 10, worldFlatId: 9);
        world.AddBuilding(otherTruck);

        world.UpgradeMacroObject(world.GetBuildingByClientId(1), "test_dock_macro_2");

        otherTruck.State.Should().Be(WorldObjectState.Locked);
    }

    [Fact]
    public void World_UpgradeMacroObject_WithoutMacroObject_Throws()
    {
        var faker = new Faker();
        var dock = faker.WorldObject(itemName: "test_dock", className: BuildingClassType.Storage);
        var world = faker.World(objects: [dock]);

        var act = () => world.UpgradeMacroObject(dock, "test_dock_macro_2");

        act.Should().Throw<Exception>().WithMessage("No macro object found*");
    }

    [Fact]
    public void World_CountTruckDispatch_CountsOnlyOnTheDepotOfTheTruck()
    {
        var world = CreateDepot("test_dock");
        var otherDock = new Faker().WorldObject(itemName: "test_dock", className: BuildingClassType.Storage, worldFlatId: 9);
        world.AddBuilding(otherDock);
        world.CreateMacroObject("test_dock_macro", "test_dock_macro", [otherDock]);

        world.CountTruckDispatch(world.GetBuildingByClientId(CenterTruckId));
        world.CountTruckDispatch(world.GetBuildingByClientId(LeftTruckId));

        world.GetBuildingByClientId(1).UpgradeActionCount.Should().Be(2);
        world.GetBuildingByClientId(CenterTruckId).UpgradeActionCount.Should().BeNull();
        otherDock.UpgradeActionCount.Should().BeNull();
    }

    [Theory]
    [InlineData("locked", WorldObjectState.Locked)]
    [InlineData("plowed", WorldObjectState.Plowed)]
    public void WorldObject_CreateFromWorldRect_Truck_UsesTheRectState(string rectState, WorldObjectState expected)
    {
        var rectObject = new WorldRectObject { Id = "truck", ItemName = "test_goods_truck", State = rectState };

        var truck = CityVilleDotnet.Domain.Entities.WorldObject.CreateFromWorldRect(rectObject, BuildingClassType.Truck, -1, 0, 0, 0, 1);

        truck.State.Should().Be(expected);
    }
}
