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

// See test_party (test_party_biz pack, 40 goods) and test_farmers_market (BaseOpenMechanic) in TestData/gameSettings.xml, qm_test_farmers_market in TestData/questSettings.xml
[Collection("Database")]
public class SupplyStateTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int PartyId = 1;

    [Fact]
    public async Task SupplyState_PartyWithAvailablePack_PaysGoodsAndOpens()
    {
        var party = Faker.WorldObject(itemName: "test_party", className: BuildingClassType.Party, worldFlatId: PartyId);
        var player = Faker.Player(world: Faker.World(objects: [party]));
        player.SetGoods(100);
        player.RefreshMechanicPack(party);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await new SupplyState(Context).HandlePacket(new SupplyStateRequest { ObjectId = PartyId }, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken)).Goods.Should().Be(60);
        (await Context.Set<WorldObject>().AsNoTracking().SingleAsync(x => x.Id == party.Id, TestContext.Current.CancellationToken)).State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public async Task SupplyState_PartyWithoutAvailablePack_Throws()
    {
        var party = Faker.WorldObject(itemName: "test_party_future", className: BuildingClassType.Party, worldFlatId: PartyId);
        var player = Faker.Player(world: Faker.World(objects: [party]));
        player.RefreshMechanicPack(party);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var act = () => new SupplyState(Context).HandlePacket(new SupplyStateRequest { ObjectId = PartyId }, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task SupplyState_FarmersMarketOpen_StoresCloseTimeAndCountsWithoutGoods()
    {
        var market = Faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource, worldFlatId: PartyId);
        var player = Faker.Player(world: Faker.World(objects: [market]));
        player.SetGoods(100);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new SupplyStateRequest { ObjectId = PartyId, Params = new SupplyStateParamsRequest { Operation = "open" } };
        var response = await new SupplyState(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken)).Goods.Should().Be(100);
        var saved = await Context.Set<WorldObject>().AsNoTracking().Include(x => x.MechanicCounters).SingleAsync(x => x.Id == market.Id, TestContext.Current.CancellationToken);
        saved.HarvestEndTime.Should().NotBeNull();
        saved.GetMechanicCounter("harvestCount").Should().Be(1);
    }

    [Fact]
    public async Task SupplyState_FarmersMarketOpen_CountsFarmersMarketOpeningsByName()
    {
        var market = Faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource, worldFlatId: PartyId);
        var player = Faker.Player(world: Faker.World(objects: [market]));
        var quest = Faker.Quest(name: "qm_test_farmers_market", length: 2);
        player.Quests.Add(quest);
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new SupplyStateRequest { ObjectId = PartyId, Params = new SupplyStateParamsRequest { Operation = "open" } };
        var response = await new SupplyState(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        quest.Progress.Should().Equal(1, 0);
    }

    [Fact]
    public async Task SupplyState_FarmersMarketReset_ClearsCloseTime()
    {
        var market = Faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource, worldFlatId: PartyId);
        market.OpenFarmersMarket(3600, "harvestCount");
        var player = Faker.Player(world: Faker.World(objects: [market]));
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new SupplyStateRequest { ObjectId = PartyId, Params = new SupplyStateParamsRequest { Operation = "reset" } };
        var response = await new SupplyState(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        var saved = await Context.Set<WorldObject>().AsNoTracking().Include(x => x.MechanicCounters).SingleAsync(x => x.Id == market.Id, TestContext.Current.CancellationToken);
        saved.HarvestEndTime.Should().BeNull();
        saved.GetMechanicCounter("harvestCount").Should().Be(1);
    }

    [Fact]
    public async Task SupplyState_FarmersMarketUnknownOperation_Throws()
    {
        var market = Faker.WorldObject(itemName: "test_farmers_market", className: BuildingClassType.SimpleOpenResource, worldFlatId: PartyId);
        var player = Faker.Player(world: Faker.World(objects: [market]));
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new SupplyStateRequest { ObjectId = PartyId, Params = new SupplyStateParamsRequest { Operation = "supply" } };
        var act = () => new SupplyState(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }
}
