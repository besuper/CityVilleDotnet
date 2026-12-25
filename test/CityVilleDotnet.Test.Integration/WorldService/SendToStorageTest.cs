using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Api.Services.WorldService.Common;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class SendToStorageTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int ObjectId = 1;
    private const int PlacedTempId = 16777300;

    private async Task<Player> SeedFullBusiness()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed, worldFlatId: ObjectId);
        business.OpenBusiness(1);
        business.UpdateVisits(15);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetGoods(100);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task SendObjectToStorage(Player player)
    {
        var request = new SendToStorageRequest
        {
            Building = new BuildingSendToStorageRequest { Id = ObjectId },
            Storage = [new StorageDetails { Key = "business", Origin = "store" }]
        };

        return new SendToStorage(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task SendToStorage_ClosedHarvestableBusiness_StoresItClosedWithoutVisits()
    {
        var player = await SeedFullBusiness();

        await SendObjectToStorage(player);

        Context.ChangeTracker.Clear();
        var stored = await Context.Set<InventoryItem>().AsNoTracking().Include(x => x.StoredObject).SingleAsync(x => x.Name == "test_bus_goods", TestContext.Current.CancellationToken);
        stored.StoredObject!.State.Should().Be(WorldObjectState.Closed);
        stored.StoredObject.Visits.Should().Be(0);
    }

    [Fact]
    public async Task SendToStorage_PlantedFactory_StoresItPlowed()
    {
        var factory = Faker.WorldObject(className: BuildingClassType.Factory, contractName: "test_contract", state: WorldObjectState.Planted, worldFlatId: ObjectId);
        var player = Faker.Player(world: Faker.World(objects: [factory]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await SendObjectToStorage(player);

        Context.ChangeTracker.Clear();
        var stored = await Context.Set<InventoryItem>().AsNoTracking().Include(x => x.StoredObject).SingleAsync(x => x.Name == factory.ItemName, TestContext.Current.CancellationToken);
        stored.StoredObject!.State.Should().Be(WorldObjectState.Plowed);
    }

    [Fact]
    public async Task SendToStorage_ReshapedRoad_StacksOnStoredRoad()
    {
        var road = Faker.WorldObject(itemName: "test_road-2", className: BuildingClassType.Road, state: WorldObjectState.Static, worldFlatId: ObjectId);
        var player = Faker.Player(world: Faker.World(objects: [road]));
        player.AddItem("road", 15, "business");

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await SendObjectToStorage(player);

        Context.ChangeTracker.Clear();
        var stored = await Context.Set<InventoryItem>().AsNoTracking().Where(x => x.StorageType != null).ToListAsync(TestContext.Current.CancellationToken);
        stored.Should().ContainSingle().Which.Should().BeEquivalentTo(new { Name = "road", Amount = 16 });
    }

    [Fact]
    public async Task SendToStorage_ThenPlaceFromStorage_BusinessCanBeOpenedAgain()
    {
        var player = await SeedFullBusiness();
        await SendObjectToStorage(player);
        Context.ChangeTracker.Clear();

        var placeRequest = new PlaceFromStorageRequest
        {
            Building = new BuildingPlaceFromStorageRequest
            {
                ItemName = "test_bus_goods",
                Id = PlacedTempId,
                ClassName = BuildingClassType.Business,
                State = WorldObjectState.Closed,
                Position = new PerformActionPositionRequest { X = 20, Y = 20 }
            }
        };
        await new PlaceFromStorage(Context).HandlePacket(placeRequest, player.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new OpenBusiness(Context).HandlePacket(new OpenBusinessRequest { Building = new BuildingOpenBusiness { Id = PlacedTempId } }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
    }

    [Fact]
    public async Task SendToStorage_SocialBusiness_ChecksOutItsGuestsOnly()
    {
        var socialBusiness = Faker.WorldObject(itemName: "test_social_business", className: BuildingClassType.SocialBusiness, state: WorldObjectState.Open, worldFlatId: ObjectId);
        var player = Faker.Player(world: Faker.World(objects: [socialBusiness]));
        var otherBuildingGuest = Faker.HotelGuest(hotelId: ObjectId + 1);
        player.HotelGuests.AddRange([Faker.HotelGuest(hotelId: ObjectId), otherBuildingGuest]);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await SendObjectToStorage(player);

        Context.ChangeTracker.Clear();
        var guests = await Context.Set<Player>().Where(x => x.Id == player.Id).SelectMany(x => x.HotelGuests).ToListAsync(TestContext.Current.CancellationToken);
        guests.Should().ContainSingle().Which.Id.Should().Be(otherBuildingGuest.Id);
    }
}
