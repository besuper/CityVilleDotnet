using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Energy;

[Collection("Domain")]
public class PlayerOnePlusEnergyTest
{
    [Fact]
    public void Player_SetOnePlusEnergy_Active_IncreasesEnergyMaxOnlyOnce()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMaxBefore = player.EnergyMax;

        player.SetOnePlusEnergy(true);
        player.SetOnePlusEnergy(true);

        player.OnePlusEnergy.Should().BeTrue();
        player.EnergyMax.Should().Be(energyMaxBefore + 1);
    }

    [Fact]
    public void Player_SetOnePlusEnergy_ActiveThenInactive_RestoresEnergyMax()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMaxBefore = player.EnergyMax;
        player.SetOnePlusEnergy(true);

        player.SetOnePlusEnergy(false);

        player.OnePlusEnergy.Should().BeFalse();
        player.EnergyMax.Should().Be(energyMaxBefore);
    }

    [Fact]
    public void Player_SetOnePlusEnergy_InactiveWithoutBonus_KeepsEnergyMax()
    {
        var faker = new Faker();
        var player = faker.Player();
        var energyMaxBefore = player.EnergyMax;

        player.SetOnePlusEnergy(false);

        player.EnergyMax.Should().Be(energyMaxBefore);
    }

    [Fact]
    public void Player_ToDto_SendsOnePlusEnergyAndEnergyMax()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.SetOnePlusEnergy(true);

        var dto = player.ToDto().UserInfo.Player;

        dto.OnePlusEnergy.Should().BeTrue();
        dto.EnergyMax.Should().Be(player.EnergyMax);
    }
}
