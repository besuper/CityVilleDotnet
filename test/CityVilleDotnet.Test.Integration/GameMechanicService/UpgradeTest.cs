using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class UpgradeTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int DockId = 1;
    private const int CenterTruckId = 2;
    private const int LeftTruckId = 3;

    private async Task<Player> SaveDepot(int parts)
    {
        var dock = Faker.WorldObject(itemName: "test_dock", className: BuildingClassType.Storage, x: 13, y: 13, worldFlatId: DockId);
        dock.SetUpgradeAction(10);
        dock.SetGateBought("upgrade_resource");
        var center = Faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: WorldObjectState.Locked, x: 15, y: 10, worldFlatId: CenterTruckId);
        var left = Faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: WorldObjectState.Locked, x: 10, y: 13, worldFlatId: LeftTruckId);
        var world = Faker.World(objects: [dock, center, left]);
        world.CreateMacroObject("test_dock_macro", "test_dock_macro", [dock, center, left]);
        var player = Faker.Player(world: world);
        player.AddItem("test_dock_part", parts);
        player.Quests.Add(Faker.Quest(name: "qm_test_upgrade_dock", length: 1));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task<ASObject> Upgrade(Guid playerId)
    {
        return new Upgrade(Context).HandlePacket([DockId, "upgrade", "GMPlay", new ASObject { ["operation"] = "onMacroObjectUpgrade" }], playerId, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Guid id)
    {
        Context.ChangeTracker.Clear();

        return Context.Set<Player>().AsNoTracking().AsSplitQuery()
            .Include(x => x.InventoryItems)
            .Include(x => x.Quests)
            .Include(x => x.Worlds)
            .ThenInclude(x => x.MacroObjects)
            .Include(x => x.Worlds)
            .ThenInclude(x => x.Objects)
            .FirstAsync(x => x.Id == id, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task Upgrade_GateComplete_UpgradesDepotUnlocksTrucksAndConsumesParts()
    {
        var player = await SaveDepot(parts: 3);

        var response = await Upgrade(player.Id);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.CountInventoryItem("test_dock_part").Should().Be(1);
        storedPlayer.Quests.First(x => x.Name == "qm_test_upgrade_dock").Progress.Should().Equal(1);

        var world = storedPlayer.GetWorld();
        world.MacroObjects.Should().ContainSingle().Which.ParentItemName.Should().Be("test_dock_macro_2");

        var dock = world.GetBuildingByClientId(DockId);
        dock.ItemName.Should().Be("test_dock_2");
        dock.UpgradeActionCount.Should().Be(0);
        dock.BoughtGateName.Should().BeNull();

        world.GetBuildingByClientId(CenterTruckId).State.Should().Be(WorldObjectState.Plowed);
        world.GetBuildingByClientId(LeftTruckId).State.Should().Be(WorldObjectState.Locked);
    }

    [Fact]
    public async Task Upgrade_MissingParts_ForcesReloadAndSavesNothing()
    {
        var player = await SaveDepot(parts: 1);

        var response = await Upgrade(player.Id);

        response["errorType"].Should().Be((int)GameErrorType.ForceReload);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.CountInventoryItem("test_dock_part").Should().Be(1);

        var world = storedPlayer.GetWorld();
        world.MacroObjects.Should().ContainSingle().Which.ParentItemName.Should().Be("test_dock_macro");
        world.GetBuildingByClientId(DockId).ItemName.Should().Be("test_dock");
        world.GetBuildingByClientId(CenterTruckId).State.Should().Be(WorldObjectState.Locked);
    }
}
