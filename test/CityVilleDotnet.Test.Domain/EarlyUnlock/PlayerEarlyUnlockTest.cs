using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Factory.Player;

namespace CityVilleDotnet.Test.Domain.EarlyUnlock;

[Collection("Domain")]
public class PlayerEarlyUnlockTest
{
    [Fact]
    public void Player_UnlockEarlyFeature_ExperimentCost_RemovesCashAndAddsBonusItem()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(20);

        player.UnlockEarlyFeature("test_early_unlock");

        player.Cash.Should().Be(5);
        player.CountInventoryItem("test_res_base").Should().Be(1);
        player.EarlyUnlocks.Should().ContainSingle(x => x.Name == "test_early_unlock");
    }

    [Fact]
    public void Player_UnlockEarlyFeature_FlatCost_RemovesCash()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(10);

        player.UnlockEarlyFeature("test_early_unlock_flat");

        player.Cash.Should().Be(0);
        player.EarlyUnlocks.Should().ContainSingle(x => x.Name == "test_early_unlock_flat");
    }

    [Fact]
    public void Player_UnlockEarlyFeature_AlreadyUnlocked_ThrowsInvalidState()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(20);
        player.UnlockEarlyFeature("test_early_unlock_flat");

        var act = () => player.UnlockEarlyFeature("test_early_unlock_flat");

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        player.Cash.Should().Be(10);
    }

    [Fact]
    public void Player_UnlockEarlyFeature_Unknown_ThrowsInvalidData()
    {
        var faker = new Faker();
        var player = faker.Player();

        var act = () => player.UnlockEarlyFeature("test_unknown_early_unlock");

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidData);
    }

    [Fact]
    public void Player_UnlockEarlyFeature_NotEnoughCash_ThrowsAndDoesNotUnlock()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetCash(14);

        var act = () => player.UnlockEarlyFeature("test_early_unlock");

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        player.EarlyUnlocks.Should().BeEmpty();
        player.CountInventoryItem("test_res_base").Should().Be(0);
    }
}
