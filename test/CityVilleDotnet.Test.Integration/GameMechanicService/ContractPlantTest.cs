using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class ContractPlantTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static ContractPlantRequest CreateRequest(int objectId, string gameMode, string contractName)
    {
        return new ContractPlantRequest
        {
            ObjectId = objectId,
            GameMode = gameMode,
            ExtraData = new ContractPlantExtraData { ContractName = contractName }
        };
    }

    [Fact]
    public async Task ContractPlant_StockExchange_ChargesCoinsPlantsAndProgressesQuest()
    {
        var building = Faker.WorldObject(itemName: "test_stockexchange", className: BuildingClassType.PeepCapacityResource, state: WorldObjectState.Plowed, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.SetGold(2000);
        player.Quests.Add(Faker.Quest(name: "qm_test_stock_exchange", length: 3));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new ContractPlant(Context);

        var response = await handler.HandlePacket(CreateRequest(5, "GMPlant", "test_contract_stock"), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.Quests).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Gold.Should().Be(500);
        storedPlayer.Quests.First(x => x.Name == "qm_test_stock_exchange").Progress.Should().Equal(1, 0, 0);

        var storedBuilding = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        storedBuilding.State.Should().Be(WorldObjectState.Planted);
        storedBuilding.ContractName.Should().Be("test_contract_stock");
    }

    [Fact]
    public async Task ContractPlant_InventoryItemCost_RemovesItemsPlantsAndProgressesQuest()
    {
        var building = Faker.WorldObject(itemName: "test_launchpad", className: BuildingClassType.LaunchPad, state: WorldObjectState.Plowed, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.AddItem("test_rocket_fuel", 5);
        player.Quests.Add(Faker.Quest(name: "qm_test_space_shuttle", length: 2));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new ContractPlant(Context);

        var response = await handler.HandlePacket(CreateRequest(5, "GMPlant", "test_contract_space"), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var storedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.Quests).Include(x => x.InventoryItems).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.CountInventoryItem("test_rocket_fuel").Should().Be(0);
        storedPlayer.Quests.First(x => x.Name == "qm_test_space_shuttle").Progress.Should().Equal(1, 0);

        var storedBuilding = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        storedBuilding.State.Should().Be(WorldObjectState.Planted);
        storedBuilding.ContractName.Should().Be("test_contract_space");
    }

    // test_truck: useMultiplierForContract with harvestMultiplier 200, each plant counts 3
    [Fact]
    public async Task ContractPlant_UseMultiplierForContract_ProgressesPlantMechanicByClassWithMultiplier()
    {
        var truck = Faker.WorldObject(itemName: "test_truck", className: BuildingClassType.Truck, state: WorldObjectState.Plowed, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [truck]));
        player.SetGold(2000);
        player.Quests.Add(Faker.Quest(name: "qm_test_plant_mechanic", length: 1));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new ContractPlant(Context).HandlePacket(CreateRequest(5, "GMPlant", "test_contract_truck"), player.Id, TestContext.Current.CancellationToken);

        var storedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.Quests).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Quests.First(x => x.Name == "qm_test_plant_mechanic").Progress.Should().Equal(3);
    }

    [Fact]
    public async Task ContractPlant_OtherClass_KeepsPlantMechanicByClassProgress()
    {
        var building = Faker.WorldObject(itemName: "test_stockexchange", className: BuildingClassType.PeepCapacityResource, state: WorldObjectState.Plowed, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.SetGold(2000);
        player.Quests.Add(Faker.Quest(name: "qm_test_plant_mechanic", length: 1));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new ContractPlant(Context).HandlePacket(CreateRequest(5, "GMPlant", "test_contract_stock"), player.Id, TestContext.Current.CancellationToken);

        var storedPlayer = await Context.Set<Player>().AsNoTracking().Include(x => x.Quests).FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Quests.First(x => x.Name == "qm_test_plant_mechanic").Progress.Should().Equal(0);
    }

    [Fact]
    public async Task ContractPlant_GameModeWithoutContractPlant_ThrowsAndKeepsBuildingPlowed()
    {
        var building = Faker.WorldObject(itemName: "test_stockexchange", className: BuildingClassType.PeepCapacityResource, state: WorldObjectState.Plowed, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [building]));
        player.SetGold(2000);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new ContractPlant(Context);

        var act = () => handler.HandlePacket(CreateRequest(5, "GMPlay", "test_contract_stock"), player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();

        var storedBuilding = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == building.Id, TestContext.Current.CancellationToken);
        storedBuilding.State.Should().Be(WorldObjectState.Plowed);
    }

    [Fact]
    public async Task ContractPlant_DepotTruck_PaysGoodsAndCountsDispatchOnTheDepot()
    {
        var truck = Faker.WorldObject(itemName: "test_goods_truck", className: BuildingClassType.Truck, state: WorldObjectState.Plowed, worldFlatId: 5);
        var dock = Faker.WorldObject(itemName: "test_dock", className: BuildingClassType.Storage, worldFlatId: 6);
        var world = Faker.World(objects: [truck, dock]);
        world.CreateMacroObject("test_dock_macro", "test_dock_macro", [truck, dock]);
        var player = Faker.Player(world: world);
        player.SetGoods(200);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new ContractPlant(Context).HandlePacket(CreateRequest(5, "GMPlant", "test_goods_truck_contract"), player.Id, TestContext.Current.CancellationToken);

        var storedPlayer = await Context.Set<Player>().AsNoTracking().FirstAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
        storedPlayer.Goods.Should().Be(50);

        var storedTruck = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == truck.Id, TestContext.Current.CancellationToken);
        storedTruck.State.Should().Be(WorldObjectState.Planted);

        var storedDock = await Context.Set<WorldObject>().AsNoTracking().FirstAsync(x => x.Id == dock.Id, TestContext.Current.CancellationToken);
        storedDock.UpgradeActionCount.Should().Be(1);
    }
}
