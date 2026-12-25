using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class LoadWorldTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int MainHotelId = 42;
    private const int DowntownHotelId = 43;

    private async Task<(Player Visitor, Player Owner)> Seed()
    {
        var owner = Faker.Player(world: Faker.World(objects: [CreateHotel(MainHotelId)]));
        owner.AddWorld(Faker.World(type: WorldType.Downtown, objects: [CreateHotel(DowntownHotelId)]));
        var visitor = Faker.Player();
        visitor.AddWorld(Faker.World(type: WorldType.Downtown));

        await Context.AddRangeAsync(new[] { visitor, owner }, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        owner.HotelGuests.Add(Faker.HotelGuest(hotelId: MainHotelId, guestSnuid: visitor.Snuid, floor: 2, ugcId: 0, message: "hello"));
        owner.HotelGuests.Add(Faker.HotelGuest(hotelId: DowntownHotelId, guestSnuid: visitor.Snuid, world: WorldType.Downtown));
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return (visitor, owner);
    }

    private WorldObject CreateHotel(int id)
    {
        return Faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open, worldFlatId: id);
    }

    private async Task<ASObject> Load(Player player, Player target, WorldType worldType)
    {
        var request = new LoadWorldRequest { TargetUsedId = target.Snuid, Type = worldType };
        var response = await new LoadWorld(Context, NullLogger<LoadWorld>.Instance).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        Context.ChangeTracker.Clear();

        return (ASObject)response["data"];
    }

    private async Task<Player> Reload(Player player)
    {
        return await Context.Set<Player>().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
    }

    private static ASObject GetHotels(ASObject data)
    {
        var hotelOrders = (ASObject)((ASObject)data["orders"])["order_hotel"];

        return (ASObject)((ASObject)hotelOrders["received"])["accepted"];
    }

    [Fact]
    public async Task LoadWorld_VisitCheckedInHotel_SendsGuestWithMessage()
    {
        var (visitor, owner) = await Seed();

        var data = await Load(visitor, owner, WorldType.Main);

        var hotels = GetHotels(data);
        hotels.Should().ContainSingle();
        var guest = (ASObject)((ASObject)hotels[$"h{MainHotelId}"])[visitor.Snuid.ToString()];
        guest["hotelId"].Should().Be(MainHotelId);
        guest["floorId"].Should().Be(2);
        guest["ugcId"].Should().Be(0);
        var ugc = (ASObject)data["ugc"];
        ((ASObject)ugc["0"])["payload"].Should().Be("hello");
        ugc["nextUGCObjID"].Should().Be(1);
    }

    [Fact]
    public async Task LoadWorld_VisitDowntown_SendsOnlyTheGuestsOfTheVisitedWorld()
    {
        var (visitor, owner) = await Seed();

        var data = await Load(visitor, owner, WorldType.Downtown);

        GetHotels(data).Keys.Cast<string>().Should().Equal($"h{DowntownHotelId}");
    }

    [Fact]
    public async Task LoadWorld_Visit_SavesVisitedWorldOnVisitorOnly()
    {
        var (visitor, owner) = await Seed();

        await Load(visitor, owner, WorldType.Downtown);

        var savedVisitor = await Reload(visitor);
        savedVisitor.VisitedWorldType.Should().Be(WorldType.Downtown);
        savedVisitor.LastPlayedWorldType.Should().Be(WorldType.Main);
        var savedOwner = await Reload(owner);
        savedOwner.VisitedWorldType.Should().Be(WorldType.Main);
        savedOwner.LastPlayedWorldType.Should().Be(WorldType.Main);
    }

    [Fact]
    public async Task LoadWorld_OwnWorld_SwitchesPlayedWorldOnly()
    {
        var (visitor, _) = await Seed();

        await Load(visitor, visitor, WorldType.Downtown);

        var savedVisitor = await Reload(visitor);
        savedVisitor.LastPlayedWorldType.Should().Be(WorldType.Downtown);
        savedVisitor.VisitedWorldType.Should().Be(WorldType.Main);
    }
}
