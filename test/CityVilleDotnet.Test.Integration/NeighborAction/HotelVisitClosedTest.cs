using AwesomeAssertions;
using CityVilleDotnet.Api.Services.NeighborAction;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.NeighborAction;

// test_hotel: floor 1 is the free default floor (bonus 10), floor 2 costs 500 coins (bonus 20)
[Collection("Database")]
public class HotelVisitClosedTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int HotelId = 42;

    private async Task<(Player Visitor, Player Owner, WorldObject Hotel)> Seed(WorldType world = WorldType.Main, bool checkedIn = false)
    {
        var hotel = Faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open, worldFlatId: HotelId);
        var owner = Faker.Player(world: Faker.World(objects: [hotel], type: world));
        var visitor = Faker.Player();
        visitor.VisitWorld(world);

        await Context.AddRangeAsync(new[] { visitor, owner }, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        if (checkedIn)
        {
            owner.HotelGuests.Add(Faker.HotelGuest(hotelId: HotelId, guestSnuid: visitor.Snuid, world: world));
            await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        }

        return (visitor, owner, hotel);
    }

    private static HotelVisitClosedRequest CreateRequest(Player owner, string operation, int? floorId = null, string? message = null)
    {
        return new HotelVisitClosedRequest
        {
            ObjectId = HotelId,
            Action = new HotelVisitClosedActionRequest { Operation = operation, Neighbor = owner.Snuid, FloorId = floorId, GiftIndex = 2, UgcMessage = message }
        };
    }

    private async Task<HotelGuest> LoadGuest(Player visitor)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<HotelGuest>().SingleAsync(x => x.GuestSnuid == visitor.Snuid, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task HotelVisitClosed_HotelVisitOpen_ChecksInVisitorWithMessage()
    {
        var (visitor, owner, hotel) = await Seed();

        var response = await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "hotelVisitOpen", message: "hello"), visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var savedHotel = await Context.Set<WorldObject>().Include(x => x.CustomerSources).SingleAsync(x => x.Id == hotel.Id, TestContext.Current.CancellationToken);
        savedHotel.Visits.Should().Be(10);
        savedHotel.CustomerSources.Should().ContainSingle(x => x.Source == "friend" && x.Count == 10);
        var guest = await LoadGuest(visitor);
        guest.HotelId.Should().Be(HotelId);
        guest.Floor.Should().Be(1);
        guest.Message.Should().Be("hello");
        guest.UgcId.Should().Be(0);
    }

    [Fact]
    public async Task HotelVisitClosed_HotelVisitOpen_VisitedDowntown_ChecksInDowntownHotel()
    {
        var (visitor, owner, _) = await Seed(WorldType.Downtown);

        var response = await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "hotelVisitOpen"), visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await LoadGuest(visitor)).World.Should().Be(WorldType.Downtown);
    }

    [Fact]
    public async Task HotelVisitClosed_HotelVisitOpen_AlreadyCheckedIn_Throws()
    {
        var (visitor, owner, _) = await Seed(checkedIn: true);

        var act = () => new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "hotelVisitOpen"), visitor.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task HotelVisitClosed_UpgradeGuest_PaysFloorAndMovesGuest()
    {
        var (visitor, owner, _) = await Seed(checkedIn: true);
        visitor.SetGold(800);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "upgradeGuest", floorId: 2), visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        visitor.Gold.Should().Be(300);
        var guest = await LoadGuest(visitor);
        guest.Floor.Should().Be(2);
        guest.GotGift.Should().Be(2);
    }

    [Fact]
    public async Task HotelVisitClosed_AcceptVip_GrantedGuest_SetsAccepted()
    {
        var (visitor, owner, _) = await Seed(checkedIn: true);
        owner.GrantHotelVip(WorldType.Main, HotelId, visitor.Snuid);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "acceptVIP"), visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await LoadGuest(visitor)).VipStatus.Should().Be(HotelVipStatus.Accepted);
    }

    [Fact]
    public void HotelVisitClosedRequestValidator_UpgradeGuestWithoutFloor_IsInvalid()
    {
        var request = new HotelVisitClosedRequest { Action = new HotelVisitClosedActionRequest { Operation = "upgradeGuest" } };

        new HotelVisitClosedRequestValidator().Validate(request).IsValid.Should().BeFalse();
    }

    [Theory]
    [InlineData("hotelVisitOpen", null, 0, 0)]
    [InlineData("upgradeGuest", 2, 1, 0)]
    [InlineData("upgradeGuest", 0, 1, 1)]
    [InlineData("acceptVIP", null, 1, 1)]
    public async Task HotelVisitClosed_Operation_ProgressesVisitorHotelQuest(string operation, int? floorId, int upgrades, int vipAccepts)
    {
        var (visitor, owner, _) = await Seed(checkedIn: operation != "hotelVisitOpen");
        visitor.SetGold(1000);
        visitor.SetCash(100);
        visitor.Quests.Add(Faker.Quest(name: "qm_test_single_events", length: 5));

        if (operation == "acceptVIP")
        {
            owner.GrantHotelVip(WorldType.Main, HotelId, visitor.Snuid);
        }

        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, operation, floorId), visitor.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_single_events", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(0, upgrades, vipAccepts, 0, 0);
    }

    [Fact]
    public async Task HotelVisitClosed_HotelVisitOpen_HarvestReadySocialBusiness_ChecksInVisitor()
    {
        var socialBusiness = Faker.WorldObject(itemName: "test_social_business", className: BuildingClassType.SocialBusiness, state: WorldObjectState.ClosedHarvestable, worldFlatId: HotelId);
        var owner = Faker.Player(world: Faker.World(objects: [socialBusiness]));
        var visitor = Faker.Player();

        await Context.AddRangeAsync(new[] { visitor, owner }, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new HotelVisitClosed(Context).HandlePacket(CreateRequest(owner, "hotelVisitOpen"), visitor.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var guest = await LoadGuest(visitor);
        guest.HotelId.Should().Be(HotelId);
        guest.Floor.Should().Be(1);
    }
}
