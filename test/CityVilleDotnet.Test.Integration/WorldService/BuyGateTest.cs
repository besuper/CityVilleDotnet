using AwesomeAssertions;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.WorldService;

[Collection("Database")]
public class BuyGateTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int DockId = 5;

    private async Task<Player> SaveDock(int cash)
    {
        var dock = Faker.WorldObject(itemName: "test_dock", className: BuildingClassType.Storage, worldFlatId: DockId);
        var player = Faker.Player(world: Faker.World(objects: [dock]));
        player.SetCash(cash);
        player.SetPremiumGoods(250);

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private async Task<(int Cash, string? BoughtGateName)> LoadState(Guid playerId)
    {
        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>().AsNoTracking().Include(x => x.Worlds).ThenInclude(x => x.Objects).FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);

        return (player.Cash, player.GetWorld().Objects.Single().BoughtGateName);
    }

    private static BuyGateRequest CreateRequest(string gateName)
    {
        return new BuyGateRequest { Building = new BuyGateBuildingRequest { Id = DockId }, Params = [gateName] };
    }

    [Fact]
    public async Task BuyGate_ResourceGate_ChargesMissingRatioAndPersistsPurchase()
    {
        var player = await SaveDock(cash: 100);

        var response = await new BuyGate(Context).HandlePacket(CreateRequest("upgrade_resource"), player.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        (await LoadState(player.Id)).Should().Be((90, "upgrade_resource"));
    }

    [Fact]
    public async Task BuyGate_NotEnoughCash_ThrowsAndSavesNothing()
    {
        var player = await SaveDock(cash: 9);

        var act = () => new BuyGate(Context).HandlePacket(CreateRequest("upgrade_resource"), player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<DomainException>();
        (await LoadState(player.Id)).Should().Be((9, null));
    }

    [Fact]
    public async Task BuyGate_NotAResourceGate_ThrowsAndSavesNothing()
    {
        var player = await SaveDock(cash: 100);

        var act = () => new BuyGate(Context).HandlePacket(CreateRequest("upgrade_status"), player.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>().WithMessage("Can't find resource gate*");
        (await LoadState(player.Id)).Should().Be((100, null));
    }
}
