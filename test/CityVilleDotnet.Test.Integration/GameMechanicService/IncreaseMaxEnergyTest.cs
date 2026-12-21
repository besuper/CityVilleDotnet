using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluentValidation.TestHelper;
using FluorineFx;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class IncreaseMaxEnergyTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const int DecoTempId = 16777217;

    private async Task<Player> SeedDeco(string itemName)
    {
        var deco = Faker.WorldObject(itemName: itemName, className: BuildingClassType.Decoration, tempId: DecoTempId, worldFlatId: 5);
        var player = Faker.Player(world: Faker.World(objects: [deco]));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        return player;
    }

    private Task<ASObject> Execute(Player player, string gameMode)
    {
        var request = new IncreaseMaxEnergyRequest { ObjectId = DecoTempId, GameMode = gameMode };

        return new IncreaseMaxEnergy(Context).HandlePacket(request, player.Id, TestContext.Current.CancellationToken);
    }

    private async Task<Player> LoadPlayer(Player player)
    {
        Context.ChangeTracker.Clear();

        return await Context.Set<Player>().AsNoTracking().SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
    }

    [Fact]
    public async Task IncreaseMaxEnergy_BuildCompleteThenSell_AddsThenRemovesBonus()
    {
        var player = await SeedDeco("test_deco_max_energy");

        var placeResponse = await Execute(player, "OnBuildComplete");

        placeResponse["errorType"].Should().Be(0);
        var playerWithDeco = await LoadPlayer(player);
        playerWithDeco.EnergyMax.Should().Be(player.EnergyMax + 1);
        playerWithDeco.OnePlusEnergy.Should().BeTrue();

        var sellResponse = await Execute(player, "sellObject");

        sellResponse["errorType"].Should().Be(0);
        var playerWithoutDeco = await LoadPlayer(player);
        playerWithoutDeco.EnergyMax.Should().Be(player.EnergyMax);
        playerWithoutDeco.OnePlusEnergy.Should().BeFalse();
    }

    [Fact]
    public async Task IncreaseMaxEnergy_ItemWithoutMechanic_ThrowsAndKeepsEnergyMax()
    {
        var player = await SeedDeco("test_city_sign");

        var act = () => Execute(player, "OnBuildComplete");

        await act.Should().ThrowAsync<Exception>().WithMessage("No increaseMaxEnergy mechanic found for test_city_sign*");
        (await LoadPlayer(player)).EnergyMax.Should().Be(player.EnergyMax);
    }

    [Theory]
    [InlineData("OnBuildComplete", true)]
    [InlineData("sellObject", true)]
    [InlineData("GMPlay", false)]
    [InlineData("", false)]
    public void IncreaseMaxEnergyRequestValidator_GameMode_AcceptsOnlyClientEvents(string gameMode, bool expected)
    {
        var result = new IncreaseMaxEnergyRequestValidator().TestValidate(new IncreaseMaxEnergyRequest { GameMode = gameMode });

        result.IsValid.Should().Be(expected);
    }
}
