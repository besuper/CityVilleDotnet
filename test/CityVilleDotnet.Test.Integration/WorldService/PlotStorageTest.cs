using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Persistence.Migrations;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Migrations.Operations;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class PlotStorageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string Storage = "deco_2";
    private const string PlotName = "test_plot";
    private const string SlowCrop = "test_crop_slow";
    private const string OtherCrop = "test_greenhouse_contract";

    private readonly double _plantTime = ServerUtils.GetCurrentTime() - 60_000;

    private WorldObject Plot(int id, string? contractName, WorldObjectState state, double? plantTime)
    {
        return Faker.WorldObject(itemName: PlotName, className: BuildingClassType.Plot, contractName: contractName, state: state, plantTime: plantTime, x: id * 10, y: 0, worldFlatId: id);
    }

    private async Task<Player> SeedPlots()
    {
        var player = Faker.Player(world: Faker.World(objects:
        [
            Plot(1, SlowCrop, WorldObjectState.Planted, _plantTime),
            Plot(2, SlowCrop, WorldObjectState.Grown, _plantTime - 1000),
            Plot(3, OtherCrop, WorldObjectState.Planted, _plantTime - 2000),
            Plot(4, null, WorldObjectState.Plowed, null)
        ]));

        await Save(player);

        return player;
    }

    private async Task Save(Player player)
    {
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private async Task SendToStorage(Player player, int id)
    {
        var request = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest { Id = id },
            Storage = [new StorageDetails { Key = Storage, Origin = "store" }]
        };

        await new SendToStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private async Task PlaceFromStorage(Player player, int id)
    {
        var request = new PlaceFromStorageRequest
        {
            Building = new BuildingPlaceFromStorageRequest
            {
                ItemName = PlotName,
                Id = id,
                ClassName = BuildingClassType.Plot,
                State = WorldObjectState.Planted,
                Position = new PerformActionPositionRequest { X = id * 10, Y = 20 }
            }
        };

        await new PlaceFromStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private Task<List<InventoryItem>> GetStoredItems()
    {
        return Context.Set<InventoryItem>().AsNoTracking().Include(x => x.StoredObject).Where(x => x.StorageType != null).OrderBy(x => x.Id).ToListAsync(TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task SendToStorage_PlantedPlots_StoresEachUnderTheBuildingName()
    {
        var player = await SeedPlots();

        foreach (var id in new[] { 1, 2, 3, 4 })
        {
            await SendToStorage(player, id);
        }

        var stored = await GetStoredItems();
        stored.Should().HaveCount(4).And.OnlyContain(x => x.Name == PlotName && x.Amount == 1);
        stored.Select(x => x.StoredObject!.ContractName).Should().Equal(SlowCrop, SlowCrop, OtherCrop, null);
    }

    [Fact]
    public async Task PlaceFromStorage_StoredPlots_RestoresTheRequestedPlot()
    {
        var player = await SeedPlots();

        foreach (var id in new[] { 1, 2, 3, 4 })
        {
            await SendToStorage(player, id);
        }

        foreach (var id in new[] { 3, 1, 4, 2 })
        {
            await PlaceFromStorage(player, id);
        }

        (await GetStoredItems()).Should().BeEmpty();

        var plots = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.ItemName == PlotName).OrderBy(x => x.X).ToListAsync(TestContext.Current.CancellationToken);
        plots.Select(x => (x.X, x.ContractName, x.State, x.PlantTime)).Should().Equal(
            (10, SlowCrop, WorldObjectState.Planted, _plantTime),
            (20, SlowCrop, WorldObjectState.Grown, _plantTime - 1000),
            (30, OtherCrop, WorldObjectState.Planted, _plantTime - 2000),
            (40, null, WorldObjectState.Plowed, null));
    }

    [Fact]
    public async Task PlaceFromStorage_WitheredPlotSentByClient_CanBePlacedAndCleared()
    {
        var plantTime = _plantTime - TimeSpan.FromDays(1).TotalMilliseconds;
        var player = Faker.Player(world: Faker.World(objects: [Plot(1, OtherCrop, WorldObjectState.Planted, plantTime)]));
        await Save(player);
        await SendToStorage(player, 1);

        var building = new ASObject
        {
            ["id"] = 1,
            ["itemName"] = PlotName,
            ["className"] = "Plot",
            ["contractName"] = OtherCrop,
            ["state"] = "withered",
            ["direction"] = 0,
            ["position"] = new ASObject { ["x"] = 33, ["y"] = 45, ["z"] = 0 }
        };

        var placeResponse = await new PlaceFromStorage(Context).HandlePacket(["placeFromStorage", building], player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        placeResponse["errorType"].Should().Be(0);
        (await GetStoredItems()).Should().BeEmpty();

        var placed = await Context.Set<WorldObject>().AsNoTracking().SingleAsync(x => x.ItemName == PlotName, TestContext.Current.CancellationToken);
        placed.X.Should().Be(33);
        placed.Y.Should().Be(45);
        placed.ContractName.Should().Be(OtherCrop);
        placed.PlantTime.Should().Be(plantTime);
        placed.IsWithered().Should().BeTrue();

        var clearRequest = new ClearWitheredRequest { Building = new BuildingClearWitheredRequest { Id = 1 } };
        var clearResponse = await new ClearWithered(Context).HandlePacket(clearRequest, player.Id, TestContext.Current.CancellationToken);

        clearResponse["errorType"].Should().Be(0);
    }

    [Fact]
    public async Task FixStoredPlotNames_PlotStoredUnderItsCrop_CanBePlacedAgain()
    {
        var player = Faker.Player(world: Faker.World(objects: []));
        player.InventoryItems.Add(Faker.InventoryItem(itemName: SlowCrop, amount: 2, storageType: Storage, storedObject: Plot(1, SlowCrop, WorldObjectState.Planted, _plantTime)));
        player.InventoryItems.Add(Faker.InventoryItem(itemName: "road", amount: 15, storageType: Storage));
        player.InventoryItems.Add(Faker.InventoryItem(itemName: SlowCrop, amount: 3));
        await Save(player);

        foreach (var operation in new FixStoredPlotNames().UpOperations.OfType<SqlOperation>())
        {
            await Context.Database.ExecuteSqlRawAsync(operation.Sql, TestContext.Current.CancellationToken);
        }

        var items = await Context.Set<InventoryItem>().AsNoTracking().ToListAsync(TestContext.Current.CancellationToken);
        items.Select(x => (x.Name, x.Amount, x.StorageType)).Should().BeEquivalentTo([(PlotName, 2, Storage), ("road", 15, Storage), (SlowCrop, 3, (string?)null)]);

        await PlaceFromStorage(player, 1);
        await PlaceFromStorage(player, 2);

        (await GetStoredItems()).Should().ContainSingle().Which.Name.Should().Be("road");
        var plots = await Context.Set<WorldObject>().AsNoTracking().Where(x => x.ItemName == PlotName).ToListAsync(TestContext.Current.CancellationToken);
        plots.Should().HaveCount(2).And.OnlyContain(x => x.ContractName == SlowCrop);
    }
}
