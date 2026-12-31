using AwesomeAssertions;
using CityVilleDotnet.Api.Services.CollectionsService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.CollectionsService;

[Collection("Database")]
public class OnTradeInTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task OnTradeIn_FirstTradeIn_SavesOneTimeReward()
    {
        var user = Faker.Player();
        user.SetGold(1000);
        user.AddItemToCollection("test_one_time_collection", "test_one_time_a");
        user.AddItemToCollection("test_one_time_collection", "test_one_time_b");

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new OnTradeIn(Context);
        var request = new OnTradeInRequest { CollectionName = "test_one_time_collection" };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).Include(x => x.Collections).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.CountInventoryItem("test_mystery_reward").Should().Be(1);
        player.Gold.Should().Be(1000);
        player.Collections.Should().ContainSingle(x => x.TradeIns == 1);
    }

    [Fact]
    public async Task OnTradeIn_SecondTradeIn_SavesRegularReward()
    {
        var user = Faker.Player();
        user.SetGold(1000);
        user.AddItemToCollection("test_one_time_collection", "test_one_time_a", 2);
        user.AddItemToCollection("test_one_time_collection", "test_one_time_b", 2);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var handler = new OnTradeIn(Context);
        var request = new OnTradeInRequest { CollectionName = "test_one_time_collection" };

        await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).Include(x => x.Collections).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.CountInventoryItem("test_mystery_reward").Should().Be(1);
        player.Gold.Should().Be(1100);
        player.Collections.Should().ContainSingle(x => x.TradeIns == 2);
    }
}
