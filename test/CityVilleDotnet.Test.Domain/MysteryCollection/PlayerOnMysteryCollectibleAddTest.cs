using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.MysteryCollection;

// InventoryCheckManager::onMysteryCollectibleAdd: test_mystery_loot has the check, test_mystery_a does not
// test_mystery_loot_collection: test_mystery_loot_token + test_mystery_extra_token, rewards 100 coins
[Collection("Domain")]
public class PlayerOnMysteryCollectibleAddTest
{
    [Fact]
    public void Player_OnMysteryCollectibleAdd_ItemWithCheck_AddsToken()
    {
        var faker = new Faker();
        var player = faker.Player();

        var removed = player.OnMysteryCollectibleAdd("test_mystery_loot");

        removed.Should().BeEmpty();
        player.CountInventoryItem("test_mystery_loot_token").Should().Be(1);
    }

    [Fact]
    public void Player_OnMysteryCollectibleAdd_ItemWithoutCheck_DoesNothing()
    {
        var faker = new Faker();
        var player = faker.Player();

        var removed = player.OnMysteryCollectibleAdd("test_mystery_a");

        removed.Should().BeEmpty();
        player.HasItem("test_mystery_a_token").Should().BeFalse();
    }

    [Fact]
    public void Player_OnMysteryCollectibleAdd_LastToken_TradesCollectionIn()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.AddItem("test_mystery_extra_token");
        var goldBefore = player.Gold;

        var removed = player.OnMysteryCollectibleAdd("test_mystery_loot");

        removed.Should().ContainSingle(x => x.Name == "test_mystery_extra_token");
        player.HasItem("test_mystery_loot_token").Should().BeFalse();
        player.Gold.Should().Be(goldBefore + 100);
        player.Collections.Should().ContainSingle(x => x.Name == "test_mystery_loot_collection" && x.TradeIns == 1);
    }
}
