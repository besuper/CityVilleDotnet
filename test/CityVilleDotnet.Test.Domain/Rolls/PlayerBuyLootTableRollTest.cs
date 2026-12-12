using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Rolls;

// test_mystery_buy costs the cash of test_mystery_buy_cost (5) and always gives 2 test_mystery_loot
[Collection("Domain")]
public class PlayerBuyLootTableRollTest
{
    [Fact]
    public void Player_BuyLootTableRoll_RemovesCashAndAddsLootToInventory()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(10);

        player.BuyLootTableRoll("test_mystery_buy");

        player.Cash.Should().Be(5);
        player.CountInventoryItem("test_mystery_loot").Should().Be(2);
        player.CountInventoryItem("test_mystery_loot_token").Should().Be(1);
        player.FeatureRollCounters.Should().ContainSingle(x => x.Feature == "lootTables" && x.Count == 1);
    }

    [Fact]
    public void Player_BuyLootTableRoll_LastMysteryToken_ReturnsConsumedTokens()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(10);
        player.AddItem("test_mystery_extra_token");

        var removed = player.BuyLootTableRoll("test_mystery_buy");

        removed.Should().ContainSingle(x => x.Name == "test_mystery_extra_token");
        player.HasItem("test_mystery_loot_token").Should().BeFalse();
        player.Collections.Should().ContainSingle(x => x.Name == "test_mystery_loot_collection" && x.TradeIns == 1);
    }

    [Fact]
    public void Player_BuyLootTableRoll_NotEnoughCash_ThrowsNotEnoughMoney()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(4);

        var act = () => player.BuyLootTableRoll("test_mystery_buy");

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        player.Cash.Should().Be(4);
        player.CountInventoryItem("test_mystery_loot").Should().Be(0);
        player.FeatureRollCounters.Should().BeEmpty();
    }

    [Theory]
    [InlineData("test_unknown_loot_table")]
    [InlineData("test_weighted_table")]
    [InlineData("test_mystery_buy_unsupported")]
    public void Player_BuyLootTableRoll_InvalidTable_ThrowsInvalidData(string lootTableName)
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(10);

        var act = () => player.BuyLootTableRoll(lootTableName);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidData);
        player.CountInventoryItem("test_mystery_loot").Should().Be(0);
    }

    [Fact]
    public void LootTable_GetItemForRoll_ReadsHandlerAndAmount()
    {
        var lootTable = GameSettingsManager.Instance.GetLootTable("test_mystery_buy")!;

        var loot = lootTable.GetItemForRoll(0);

        lootTable.BaseItemForCost.Should().Be("test_mystery_buy_cost");
        loot.Handler.Should().Be("addLootToInventory");
        loot.ItemName.Should().Be("test_mystery_loot");
        loot.Amount.Should().Be(2);
    }
}
