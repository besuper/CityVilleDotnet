using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class BuyConsumableTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task BuyConsumable_CashItem_AddsItemAndDeductsCash()
    {
        var user = Faker.Player();
        user.SetCash(100);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyConsumable(Context);
        var request = new BuyConsumableRequest { ItemName = "test_gate_material", Amount = 2 };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Cash.Should().Be(94);
        player.CountInventoryItem("test_gate_material").Should().Be(2);
    }

    [Fact]
    public async Task BuyConsumable_CoinItem_AddsItemAndDeductsCoins()
    {
        var user = Faker.Player();
        user.SetGold(1000);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyConsumable(Context);
        var request = new BuyConsumableRequest { ItemName = "test_gate_material_coin", Amount = 1 };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Gold.Should().Be(950);
        player.CountInventoryItem("test_gate_material_coin").Should().Be(1);
    }

    [Fact]
    public async Task BuyConsumable_MysteryCollectible_AddsToken()
    {
        var user = Faker.Player();
        user.SetCash(10);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyConsumable(Context);
        var request = new BuyConsumableRequest { ItemName = "test_mystery_loot", Amount = 1 };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Cash.Should().Be(8);
        player.CountInventoryItem("test_mystery_loot").Should().Be(1);
        player.CountInventoryItem("test_mystery_loot_token").Should().Be(1);
    }

    [Fact]
    public async Task BuyConsumable_LastMysteryToken_TradesCollectionInAndDeletesTokens()
    {
        var user = Faker.Player();
        user.SetCash(10);
        user.AddItem("test_mystery_extra_token");

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyConsumable(Context);
        var request = new BuyConsumableRequest { ItemName = "test_mystery_loot", Amount = 1 };

        await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var player = await Context.Set<Player>().Include(x => x.Collections).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Collections.Should().ContainSingle(x => x.Name == "test_mystery_loot_collection" && x.TradeIns == 1);
        (await Context.Set<InventoryItem>().AnyAsync(x => x.Name == "test_mystery_loot_token" || x.Name == "test_mystery_extra_token", TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Theory]
    [InlineData("", 1)]
    [InlineData("test_gate_material", 0)]
    public void BuyConsumable_InvalidRequest_FailsValidation(string itemName, int amount)
    {
        var validator = new BuyConsumableValidator();
        var request = new BuyConsumableRequest { ItemName = itemName, Amount = amount };

        var result = validator.TestValidate(request);

        result.IsValid.Should().BeFalse();
    }
}
