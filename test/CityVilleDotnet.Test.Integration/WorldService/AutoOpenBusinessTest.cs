using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class AutoOpenBusinessTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private static OpenBusinessRequest CreateRequest(int id)
    {
        return new OpenBusinessRequest
        {
            Building = new BuildingOpenBusiness { Id = id }
        };
    }

    [Fact]
    public async Task AutoOpenBusiness_ClosedBusiness_ConsumesGoodsAndOpens()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetGoods(100);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new AutoOpenBusiness(Context).HandlePacket(CreateRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedBusiness = await Context.Set<WorldObject>().FirstAsync(x => x.Id == business.Id, TestContext.Current.CancellationToken);

        updatedBusiness.State.Should().Be(WorldObjectState.Open);
        player.Goods.Should().Be(85);
    }

    [Fact]
    public async Task AutoOpenBusiness_NotEnoughGoods_ThrowsNotEnoughMoney()
    {
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed);
        var player = Faker.Player(world: Faker.World(objects: [business]));
        player.SetGoods(14);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var act = () => new AutoOpenBusiness(Context).HandlePacket(CreateRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
    }

    // test_resort_hotel: 4x4 at (0, 0) with a resort radius of 6
    [Theory]
    [InlineData(4, 1)]
    [InlineData(20, 0)]
    public async Task AutoOpenBusiness_WithHotel_ProgressesResortQuestOnlyInResort(int businessX, int expected)
    {
        var hotel = Faker.WorldObject(itemName: "test_resort_hotel", className: BuildingClassType.Hotel, x: 0, y: 0, worldFlatId: 1);
        var business = Faker.WorldObject(itemName: "test_bus_goods", className: BuildingClassType.Business, state: WorldObjectState.Closed, x: businessX, y: 1, worldFlatId: 2);
        var player = Faker.Player(world: Faker.World(objects: [hotel, business]));
        player.SetGoods(100);
        player.Quests.Add(Faker.Quest(name: "qm_test_single_events", length: 5));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new AutoOpenBusiness(Context).HandlePacket(CreateRequest(business.WorldFlatId), player.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_single_events", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(expected, 0, 0, 0, 0);
    }
}
