using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

[Collection("Database")]
public class BuyTimedItemTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private async Task<Player> SavePlayer(string? itemName = null, int amount = 1)
    {
        var player = Faker.Player();
        player.SetCash(100);

        if (itemName is not null)
        {
            player.AddItem(itemName, amount);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task<ASObject> Buy(Guid playerId, string itemName, bool isGift)
    {
        Context.ChangeTracker.Clear();

        return new BuyTimedItem(Context).HandlePacket([itemName, isGift, 1798207473.36], playerId, TestContext.Current.CancellationToken);
    }

    private Task<Player> LoadPlayer(Guid id)
    {
        Context.ChangeTracker.Clear();

        return Context.Set<Player>().AsNoTracking().Include(x => x.InventoryItems).FirstAsync(x => x.Id == id, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task BuyTimedItem_LastGift_PersistsBoostAndDeletesItem()
    {
        var player = await SavePlayer("test_double_xp");
        var before = ServerUtils.GetCurrentTimeSeconds();

        var response = await Buy(player.Id, "test_double_xp", true);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.DoubleXpEndsAt.Should().BeInRange(before + 600, ServerUtils.GetCurrentTimeSeconds() + 600);
        storedPlayer.FastEnergyEndsAt.Should().Be(0);
        storedPlayer.InventoryItems.Should().BeEmpty();
        storedPlayer.Cash.Should().Be(100);
    }

    [Fact]
    public async Task BuyTimedItem_Bought_ChargesCashAndPersistsFastEnergy()
    {
        var player = await SavePlayer();

        var response = await Buy(player.Id, "test_fast_energy", false);

        response["errorType"].Should().Be(0);

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.IsFastEnergyActive().Should().BeTrue();
        storedPlayer.IsDoubleXpActive().Should().BeFalse();
        storedPlayer.Cash.Should().Be(75);
    }

    [Fact]
    public async Task BuyTimedItem_AlreadyActive_ThrowsAndKeepsSecondItem()
    {
        var player = await SavePlayer("test_double_xp", 2);
        await Buy(player.Id, "test_double_xp", true);
        var endsAt = (await LoadPlayer(player.Id)).DoubleXpEndsAt;

        var act = () => Buy(player.Id, "test_double_xp", true);

        await act.Should().ThrowAsync<DomainException>();

        var storedPlayer = await LoadPlayer(player.Id);
        storedPlayer.CountInventoryItem("test_double_xp").Should().Be(1);
        storedPlayer.DoubleXpEndsAt.Should().Be(endsAt);
    }

    [Fact]
    public async Task BuyTimedItem_GiftNotInInventory_ThrowsAndSavesNothing()
    {
        var player = await SavePlayer();

        var act = () => Buy(player.Id, "test_double_xp", true);

        await act.Should().ThrowAsync<Exception>().WithMessage("Item not found*");
        (await LoadPlayer(player.Id)).DoubleXpEndsAt.Should().Be(0);
    }

    [Theory]
    [InlineData("")]
    [InlineData("test_item_name_that_is_much_longer_than_the_sixty_four_characters_allowed")]
    public void BuyTimedItemRequestValidator_InvalidItemName_Fails(string itemName)
    {
        var result = new BuyTimedItemRequestValidator().TestValidate(new BuyTimedItemRequest { ItemName = itemName });

        result.ShouldHaveValidationErrorFor(x => x.ItemName);
    }
}
