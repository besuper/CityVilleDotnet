using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Domain.Fixtures;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.TimedItem;

// Both boosts last 600s, fast energy regenerates every 150s instead of 300s
[Collection("Domain")]
public class PlayerTimedItemTest
{
    private static readonly DateTimeOffset StartTime = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);
    private static readonly GameItem DoubleXp = GameSettingsManager.Instance.GetItem("test_double_xp")!;
    private static readonly GameItem FastEnergy = GameSettingsManager.Instance.GetItem("test_fast_energy")!;

    private static FakeTimeProvider UseFakeTime()
    {
        var time = new FakeTimeProvider(StartTime);
        ServerUtils.TimeProvider = time;

        return time;
    }

    private static CityVilleDotnet.Domain.Entities.Player CreatePlayerWithoutEnergy()
    {
        var player = new Faker().Player();
        player.SetCash(100);
        player.RemoveEnergy(player.GetEnergyMax());

        return player;
    }

    private static int CollectXp(CityVilleDotnet.Domain.Entities.Player player)
    {
        var previousXp = player.Xp;
        player.CollectDoobersRewards("test_xp_building");

        return player.Xp - previousXp;
    }

    [Fact]
    public void Player_ActivateTimedItem_FromInventory_ConsumesItemOnly()
    {
        UseFakeTime();
        var player = new Faker().Player();
        player.SetCash(100);
        player.AddItem("test_double_xp");

        var removedItem = player.ActivateTimedItem(DoubleXp, true);

        removedItem.Should().NotBeNull();
        player.HasItem("test_double_xp").Should().BeFalse();
        player.Cash.Should().Be(100);
        player.DoubleXpEndsAt.Should().Be(StartTime.ToUnixTimeSeconds() + 600);
        player.IsFastEnergyActive().Should().BeFalse();
    }

    [Theory]
    [InlineData("test_double_xp", 90)]
    [InlineData("test_fast_energy", 75)]
    public void Player_ActivateTimedItem_Bought_ChargesCash(string itemName, int expectedCash)
    {
        UseFakeTime();
        var player = new Faker().Player();
        player.SetCash(100);

        player.ActivateTimedItem(GameSettingsManager.Instance.GetItem(itemName)!, false).Should().BeNull();

        player.Cash.Should().Be(expectedCash);
    }

    [Fact]
    public void Player_ActivateTimedItem_NotEnoughCash_ThrowsAndStaysInactive()
    {
        UseFakeTime();
        var player = new Faker().Player();
        player.SetCash(9);

        var act = () => player.ActivateTimedItem(DoubleXp, false);

        act.Should().Throw<DomainException>();
        player.IsDoubleXpActive().Should().BeFalse();
    }

    [Theory]
    [InlineData("test_double_xp")]
    [InlineData("test_fast_energy")]
    public void Player_ActivateTimedItem_AlreadyActive_ThrowsAndKeepsItemUntilTheEnd(string itemName)
    {
        var time = UseFakeTime();
        var item = GameSettingsManager.Instance.GetItem(itemName)!;
        var player = new Faker().Player();
        player.AddItem(itemName, 2);
        player.ActivateTimedItem(item, true);

        time.Advance(TimeSpan.FromSeconds(599));
        var act = () => player.ActivateTimedItem(item, true);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        player.CountInventoryItem(itemName).Should().Be(1);

        time.Advance(TimeSpan.FromSeconds(1));
        act.Should().NotThrow();
        player.CountInventoryItem(itemName).Should().Be(0);
    }

    [Theory]
    [InlineData("test_discount_coupon")]
    [InlineData("test_xp_building")]
    public void Player_ActivateTimedItem_UnsupportedItem_ThrowsAndKeepsItem(string itemName)
    {
        var player = new Faker().Player();
        player.AddItem(itemName);

        var act = () => player.ActivateTimedItem(GameSettingsManager.Instance.GetItem(itemName)!, true);

        act.Should().Throw<ArgumentException>();
        player.HasItem(itemName).Should().BeTrue();
    }

    // Player::processRandomModifiersFromConfig doubles the xp before rounding up: ceil(1.5 * 2) = 3
    [Fact]
    public void Player_CollectDoobersRewards_DoubleXp_DoublesBeforeRoundingUntilTheEnd()
    {
        var time = UseFakeTime();
        var player = new Faker().Player();
        player.SetCash(100);
        CollectXp(player).Should().Be(2);

        player.ActivateTimedItem(DoubleXp, false);
        CollectXp(player).Should().Be(3);

        time.Advance(TimeSpan.FromSeconds(599));
        CollectXp(player).Should().Be(3);

        time.Advance(TimeSpan.FromSeconds(1));
        CollectXp(player).Should().Be(2);
    }

    [Theory]
    [InlineData(149, 0)]
    [InlineData(150, 1)]
    [InlineData(450, 3)]
    [InlineData(599, 3)]
    public void Player_UpdateEnergy_FastEnergy_RegeneratesEvery150Seconds(int elapsedSeconds, int expectedEnergy)
    {
        var time = UseFakeTime();
        var player = CreatePlayerWithoutEnergy();
        player.ActivateTimedItem(FastEnergy, false);

        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        player.UpdateEnergy();

        player.Energy.Should().Be(expectedEnergy);
    }

    // 50s before the boost + 600s boosted = 4 fast cycles and 50s left, which count in the next 300s cycle
    [Theory]
    [InlineData(849, 4)]
    [InlineData(850, 5)]
    [InlineData(1150, 6)]
    public void Player_UpdateEnergy_FastEnergyEndedWhileAway_FinishesAtNormalRate(int elapsedSeconds, int expectedEnergy)
    {
        var time = UseFakeTime();
        var player = CreatePlayerWithoutEnergy();
        time.Advance(TimeSpan.FromSeconds(50));
        player.ActivateTimedItem(FastEnergy, false);

        time.Advance(TimeSpan.FromSeconds(elapsedSeconds));
        player.UpdateEnergy();

        player.Energy.Should().Be(expectedEnergy);
    }

    [Fact]
    public void Player_UpdateEnergy_FastEnergyEndedWhileOnline_MatchesASingleUpdate()
    {
        var time = UseFakeTime();
        var player = CreatePlayerWithoutEnergy();
        time.Advance(TimeSpan.FromSeconds(50));
        player.ActivateTimedItem(FastEnergy, false);

        for (var i = 0; i < 115; i++)
        {
            time.Advance(TimeSpan.FromSeconds(10));
            player.UpdateEnergy();
        }

        player.Energy.Should().Be(6);
    }

    [Fact]
    public void Player_ActivateTimedItem_FastEnergy_KeepsNormalRateBeforeActivation()
    {
        var time = UseFakeTime();
        var player = CreatePlayerWithoutEnergy();

        time.Advance(TimeSpan.FromSeconds(650));
        player.ActivateTimedItem(FastEnergy, false);
        player.Energy.Should().Be(2);

        time.Advance(TimeSpan.FromSeconds(100));
        player.UpdateEnergy();

        player.Energy.Should().Be(3);
    }

    [Fact]
    public void Player_UpdateEnergy_FastEnergy_CapsAtMax()
    {
        var time = UseFakeTime();
        var player = new Faker().Player();
        player.SetCash(100);
        player.RemoveEnergy(1);
        player.ActivateTimedItem(FastEnergy, false);

        time.Advance(TimeSpan.FromSeconds(500));
        player.UpdateEnergy();

        player.Energy.Should().Be(player.GetEnergyMax());
    }

    // TimedItem::loadObject reads [start, end, energyRegeneration, itemName]
    [Fact]
    public void Player_ToTimedItemDto_SendsOnlyActiveItemsWithTheirRealStart()
    {
        var time = UseFakeTime();
        var start = StartTime.ToUnixTimeSeconds();
        var player = new Faker().Player();
        player.SetCash(100);
        player.ToTimedItemDto().Should().BeEmpty();

        player.ActivateTimedItem(DoubleXp, false);
        time.Advance(TimeSpan.FromSeconds(100));
        player.ActivateTimedItem(FastEnergy, false);

        var timedItems = player.ToTimedItemDto();
        timedItems.Keys.Should().BeEquivalentTo("stat_xp", "energyRegen");
        timedItems["stat_xp"].Should().Equal(start, start + 600, 0, "test_double_xp");
        timedItems["energyRegen"].Should().Equal(start + 100, start + 700, 150, "test_fast_energy");

        time.Advance(TimeSpan.FromSeconds(500));
        player.ToTimedItemDto().Keys.Should().Equal("energyRegen");
    }
}
