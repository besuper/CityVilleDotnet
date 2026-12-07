using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// See test_party in TestData/gameSettings.xml: its test_party_biz pack (40 goods) carries the supplyState mechanic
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
        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var act = () => new SupplyState(Context).HandlePacket(new SupplyStateRequest { ObjectId = PartyId }, player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }
}
