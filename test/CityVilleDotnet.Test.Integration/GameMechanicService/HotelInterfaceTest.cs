using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// test_hotel: 100 customers, guestFillCost 10 -> 60 missing guests cost 6 cash
[Collection("Database")]
public class HotelInterfaceTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<(Player Player, WorldObject Hotel)> Seed(int cash)
    {
        var hotel = Faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open, worldFlatId: 42);
        hotel.UpdateVisits(40);
        var player = Faker.Player(world: Faker.World(objects: [hotel]));
        player.SetCash(cash);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return (player, hotel);
    }

    private static HotelInterfaceRequest CreateRequest()
    {
        return new HotelInterfaceRequest { ObjectId = 42, Action = new HotelInterfaceActionRequest { Operation = "buyGuest" } };
    }

    [Fact]
    public async Task HotelInterface_BuyGuest_FillsHotelAndTracksPurchasedSource()
    {
        var (player, hotel) = await Seed(10);

        var response = await new HotelInterface(Context).HandlePacket(CreateRequest(), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        player.Cash.Should().Be(4);
        Context.ChangeTracker.Clear();
        var saved = await Context.Set<WorldObject>().Include(x => x.CustomerSources).SingleAsync(x => x.Id == hotel.Id, TestContext.Current.CancellationToken);
        saved.Visits.Should().Be(100);
        saved.State.Should().Be(WorldObjectState.ClosedHarvestable);
        saved.CustomerSources.Should().ContainSingle(x => x.Source == "purchased" && x.Count == 60);
    }

    [Fact]
    public async Task HotelInterface_BuyGuest_NotEnoughCash_Throws()
    {
        var (player, _) = await Seed(6);

        var act = () => new HotelInterface(Context).HandlePacket(CreateRequest(), player.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
    }
}
