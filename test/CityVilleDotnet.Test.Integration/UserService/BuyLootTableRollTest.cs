using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class BuyLootTableRollTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task BuyLootTableRoll_ValidTable_RemovesCashAndAddsLoot()
    {
        var user = Faker.Player();
        user.SetCash(10);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyLootTableRoll(Context);
        var request = new BuyLootTableRollRequest { LootTableName = "test_mystery_buy" };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>()
            .Include(x => x.InventoryItems)
            .Include(x => x.FeatureRollCounters)
            .FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Cash.Should().Be(5);
        player.CountInventoryItem("test_mystery_loot").Should().Be(2);
        player.CountInventoryItem("test_mystery_loot_token").Should().Be(1);
        player.FeatureRollCounters.Should().ContainSingle(x => x.Feature == "lootTables" && x.Count == 1);
    }

    [Fact]
    public async Task BuyLootTableRoll_LastMysteryToken_TradesCollectionInAndDeletesTokens()
    {
        var user = Faker.Player();
        user.SetCash(10);
        user.AddItem("test_mystery_extra_token");

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyLootTableRoll(Context);
        var request = new BuyLootTableRollRequest { LootTableName = "test_mystery_buy" };

        await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var player = await Context.Set<Player>().Include(x => x.Collections).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Collections.Should().ContainSingle(x => x.Name == "test_mystery_loot_collection" && x.TradeIns == 1);
        (await Context.Set<InventoryItem>().AnyAsync(x => x.Name == "test_mystery_loot_token" || x.Name == "test_mystery_extra_token", TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task BuyLootTableRoll_NotEnoughCash_ThrowsNotEnoughMoney()
    {
        var user = Faker.Player();
        user.SetCash(4);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyLootTableRoll(Context);
        var request = new BuyLootTableRollRequest { LootTableName = "test_mystery_buy" };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
    }

    [Theory]
    [InlineData("")]
    [InlineData("test_name_longer_than_sixty_four_characters_for_the_loot_table_name")]
    public void BuyLootTableRoll_InvalidRequest_FailsValidation(string lootTableName)
    {
        var validator = new BuyLootTableRollRequestValidator();
        var request = new BuyLootTableRollRequest { LootTableName = lootTableName };

        var result = validator.TestValidate(request);

        result.IsValid.Should().BeFalse();
    }
}
