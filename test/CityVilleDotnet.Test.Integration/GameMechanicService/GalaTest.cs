using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test_gala_1 mirrors gala_level_1: it opens as a business (380 goods, 380 customers) once q_test_gala_3 is finished
[Collection("Database")]
public class GalaTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int GalaId = 1;
    private const int PlacedTempId = 16777300;

    private async Task<Player> SeedPlayer(WorldObject gala, QuestType questType)
    {
        var player = Faker.Player(world: Faker.World(objects: [gala]));
        player.Quests.Add(Faker.Quest(name: "q_test_gala_3", length: 1, questType: questType));
        player.SetGoods(500);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private WorldObject CreateGala()
    {
        return Faker.WorldObject(itemName: "test_gala_1", className: BuildingClassType.Party, x: 10, y: 10, worldFlatId: GalaId);
    }

    private async Task LoadGame(Guid playerId)
    {
        var response = await new InitUser(Context, new ConfigurationBuilder().Build()).HandlePacket([], playerId, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
    }

    private async Task Supply(Guid playerId, int objectId = GalaId)
    {
        var response = await new SupplyState(Context).HandlePacket(new SupplyStateRequest { ObjectId = objectId }, playerId, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();
    }

    private async Task SendCustomers(Guid playerId, int count)
    {
        var visit = new ASObject { ["count"] = count, ["operation"] = "visit", ["type"] = "harvestState" };
        var request = new ProcessVisitsBatchRequest { Content = new ASObject { [GalaId.ToString()] = new ASObject { ["harvestState"] = visit } } };

        await new ProcessVisitsBatch(Context, NullLogger<ProcessVisitsBatch>.Instance).HandlePacket(request, playerId, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();
    }

    private Task<Player> GetPlayer(Guid playerId)
    {
        return Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);
    }

    private Task<WorldObject> GetGala()
    {
        return Context.Set<WorldObject>().AsNoTracking().SingleAsync(x => x.ItemName == "test_gala_1", TestContext.Current.CancellationToken);
    }

    [Theory]
    [InlineData(QuestType.Completed)]
    [InlineData(QuestType.Expired)]
    public async Task Gala_QuestFinished_CanBeSuppliedReloadedAndHarvested(QuestType questType)
    {
        var player = await SeedPlayer(CreateGala(), questType);

        await LoadGame(player.Id);
        await Supply(player.Id);

        (await GetPlayer(player.Id)).Goods.Should().Be(120);
        (await GetGala()).State.Should().Be(WorldObjectState.Open);

        await SendCustomers(player.Id, 100);
        await LoadGame(player.Id);

        var openGala = await GetGala();
        openGala.State.Should().Be(WorldObjectState.Open);
        openGala.ToDto().MechanicData["harvestState"].Should().BeEquivalentTo(new { Customers = 100, CustomersReq = 380 });

        await SendCustomers(player.Id, 280);

        (await GetGala()).State.Should().Be(WorldObjectState.ClosedHarvestable);

        var energyBefore = (await GetPlayer(player.Id)).Energy;
        var response = await new HarvestState(Context, new ConfigurationBuilder().Build()).HandlePacket(new HarvestStateRequest { ObjectId = GalaId }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await GetPlayer(player.Id)).Energy.Should().Be(energyBefore - 1);

        var harvestedGala = await GetGala();
        harvestedGala.State.Should().Be(WorldObjectState.Closed);
        harvestedGala.Visits.Should().Be(0);
    }

    [Fact]
    public async Task Gala_QuestStillActive_CannotBeSupplied()
    {
        var player = await SeedPlayer(CreateGala(), QuestType.Active);
        await LoadGame(player.Id);

        var act = () => Supply(player.Id);

        await act.Should().ThrowAsync<Exception>().WithMessage("No supplyState mechanic*");
        (await GetGala()).MechanicPackName.Should().Be("test_gala_prebiz");
        (await GetPlayer(player.Id)).Goods.Should().Be(500);
    }

    [Fact]
    public async Task Gala_ConstructionFinished_CanBeSuppliedWithoutReload()
    {
        var gala = CreateGala();
        gala.SetAsConstructionSite("construction_3x3_2stage", 2);
        gala.AddConstructionStage();
        gala.AddConstructionStage();
        var player = await SeedPlayer(gala, QuestType.Completed);

        var response = await new Finish(Context).HandlePacket(new FinishRequest { Building = new BuildingFinishRequest { Id = GalaId } }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        await Supply(player.Id);

        (await GetGala()).State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public async Task Gala_PlacedFromStorage_CanBeSuppliedWithoutReload()
    {
        var player = await SeedPlayer(CreateGala(), QuestType.Completed);
        var storeRequest = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest { Id = GalaId },
            Storage = [new StorageDetails { Key = "party", Origin = "store" }]
        };
        await new SendToStorage(Context).HandlePacket(storeRequest, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var placeRequest = new PlaceFromStorageRequest
        {
            Building = new BuildingPlaceFromStorageRequest
            {
                ItemName = "test_gala_1",
                Id = PlacedTempId,
                ClassName = BuildingClassType.Party,
                State = WorldObjectState.Static,
                Position = new PerformActionPositionRequest { X = 20, Y = 20 }
            }
        };
        await new PlaceFromStorage(Context).HandlePacket(placeRequest, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await Supply(player.Id, PlacedTempId);

        (await GetGala()).State.Should().Be(WorldObjectState.Open);
    }
}
