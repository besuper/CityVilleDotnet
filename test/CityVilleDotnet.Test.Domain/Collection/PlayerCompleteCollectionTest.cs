using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Factory.Player;

namespace CityVilleDotnet.Test.Domain.Collection;

[Collection("Domain")]
public class PlayerCompleteCollectionTest
{
    [Fact]
    public void Player_CompleteCollection_FirstTradeIn_GrantsOneTimeReward()
    {
        var faker = new Faker();
        var player = faker.Player();
        var setting = GameSettingsManager.Instance.GetCollectionByName("test_one_time_collection")!;
        player.AddItemToCollection("test_one_time_collection", "test_one_time_a");
        player.AddItemToCollection("test_one_time_collection", "test_one_time_b");
        var goldBefore = player.Gold;

        player.CompleteCollection(setting);

        player.CountInventoryItem("test_mystery_reward").Should().Be(1);
        player.Gold.Should().Be(goldBefore);

        var collection = player.Collections.Should().ContainSingle().Subject;
        collection.TradeIns.Should().Be(1);
        collection.Completed.Should().Be(1);
    }

    [Fact]
    public void Player_CompleteCollection_SecondTradeIn_GrantsRegularReward()
    {
        var faker = new Faker();
        var player = faker.Player();
        var setting = GameSettingsManager.Instance.GetCollectionByName("test_one_time_collection")!;
        player.AddItemToCollection("test_one_time_collection", "test_one_time_a", 2);
        player.AddItemToCollection("test_one_time_collection", "test_one_time_b", 2);
        var goldBefore = player.Gold;

        player.CompleteCollection(setting);
        player.CompleteCollection(setting);

        player.CountInventoryItem("test_mystery_reward").Should().Be(1);
        player.Gold.Should().Be(goldBefore + 100);

        var collection = player.Collections.Should().ContainSingle().Subject;
        collection.TradeIns.Should().Be(2);
        collection.Completed.Should().Be(2);
    }
}
