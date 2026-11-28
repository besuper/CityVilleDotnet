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
public class BuyEnergyTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task BuyEnergy_Gift_ConsumesInventoryItemAndAddsEnergy()
    {
        var user = Faker.Player();
        var energyMax = user.GetEnergyMax();
        user.SetEnergy(energyMax);
        user.SetCash(10);
        user.AddItem("test_energy_gift", 2);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_gift", IsGift = true };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.CountInventoryItem("test_energy_gift").Should().Be(1);
        player.Energy.Should().Be(energyMax + 3);
        player.Cash.Should().Be(10);
    }

    [Fact]
    public async Task BuyEnergy_LastGift_RemovesInventoryItem()
    {
        var user = Faker.Player();
        user.AddItem("test_energy_gift");

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_gift", IsGift = true };

        await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.HasItem("test_energy_gift").Should().BeFalse();
    }

    [Fact]
    public async Task BuyEnergy_GiftNotInInventory_Throws()
    {
        var user = Faker.Player();

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_gift", IsGift = true };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public async Task BuyEnergy_CashItem_DeductsCashAndAddsEnergy()
    {
        var user = Faker.Player();
        var energyMax = user.GetEnergyMax();
        user.SetEnergy(energyMax);
        user.SetCash(12);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_cash", IsGift = false };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Cash.Should().Be(7);
        player.Energy.Should().Be(energyMax + 10);
    }

    [Fact]
    public async Task BuyEnergy_CoinItem_DeductsCoinsAndAddsEnergy()
    {
        var user = Faker.Player();
        var energyMax = user.GetEnergyMax();
        user.SetEnergy(energyMax);
        user.SetGold(250);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_coin", IsGift = false };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var player = await Context.Set<Player>().FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Gold.Should().Be(150);
        player.Energy.Should().Be(energyMax + 4);
    }

    [Fact]
    public async Task BuyEnergy_NotEnoughCash_ThrowsNotEnoughMoney()
    {
        var user = Faker.Player();
        user.SetCash(4);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_energy_cash", IsGift = false };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
    }

    [Fact]
    public async Task BuyEnergy_UnknownItem_Throws()
    {
        var user = Faker.Player();

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new BuyEnergy(Context);
        var request = new BuyEnergyRequest { ItemName = "test_unknown_energy", IsGift = false };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>();
    }

    [Fact]
    public void BuyEnergy_EmptyItemName_FailsValidation()
    {
        var validator = new BuyEnergyValidator();
        var request = new BuyEnergyRequest { ItemName = string.Empty };

        var result = validator.TestValidate(request);

        result.IsValid.Should().BeFalse();
    }
}
