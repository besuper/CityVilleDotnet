using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Energy;

[Collection("Domain")]
public class PlayerBuyEnergyTest
{
    [Fact]
    public void Player_BuyEnergy_Gift_ConsumesInventoryItemAndAddsEnergy()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetCash(10);
        player.SetGold(500);
        player.AddItem("test_energy_gift", 2);

        player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_gift")!, true);

        player.CountInventoryItem("test_energy_gift").Should().Be(1);
        player.Energy.Should().Be(energyMax + 3);
        player.Cash.Should().Be(10);
        player.Gold.Should().Be(500);
    }

    [Fact]
    public void Player_BuyEnergy_GiftNotInInventory_Throws()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyBefore = player.Energy;

        var act = () => player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_gift")!, true);

        act.Should().Throw<Exception>();
        player.Energy.Should().Be(energyBefore);
    }

    [Fact]
    public void Player_BuyEnergy_GiftOfPaidItem_DoesNotCharge()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetCash(10);
        player.AddItem("test_energy_cash");

        player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_cash")!, true);

        player.HasItem("test_energy_cash").Should().BeFalse();
        player.Cash.Should().Be(10);
        player.Energy.Should().Be(energyMax + 10);
    }

    [Fact]
    public void Player_BuyEnergy_CashItem_DeductsCashAndAddsEnergy()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetCash(12);

        player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_cash")!, false);

        player.Cash.Should().Be(7);
        player.Energy.Should().Be(energyMax + 10);
    }

    [Fact]
    public void Player_BuyEnergy_CoinItem_DeductsCoinsAndAddsEnergy()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetCash(10);
        player.SetGold(250);

        player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_coin")!, false);

        player.Gold.Should().Be(150);
        player.Cash.Should().Be(10);
        player.Energy.Should().Be(energyMax + 4);
    }

    [Fact]
    public void Player_BuyEnergy_NotEnoughCash_ThrowsNotEnoughMoney()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetCash(4);

        var act = () => player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_cash")!, false);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        player.Cash.Should().Be(4);
        player.Energy.Should().Be(energyMax);
    }

    [Fact]
    public void Player_BuyEnergy_NotEnoughCoins_ThrowsNotEnoughMoney()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMax = player.GetEnergyMax();
        player.SetEnergy(energyMax);
        player.SetGold(99);

        var act = () => player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_energy_coin")!, false);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        player.Gold.Should().Be(99);
        player.Energy.Should().Be(energyMax);
    }

    [Fact]
    public void Player_BuyEnergy_NoEnergyReward_Throws()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetGold(500);

        var act = () => player.BuyEnergy(GameSettingsManager.Instance.GetItem("test_gate_material_coin")!, false);

        act.Should().Throw<Exception>();
        player.Gold.Should().Be(500);
    }
}
