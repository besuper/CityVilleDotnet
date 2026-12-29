using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

// See test_greenhouse (numCrop 8) in TestData/gameSettings.xml and qm_test_plot_events, qm_test_greenhouse_harvest in TestData/questSettings.xml
[Collection("Database")]
public class GreenHouseHarvestTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Theory]
    [InlineData("""{"forecast":[1]}""", 8)]
    [InlineData("""{"forecast":[0]}""", 0)]
    public async Task GreenHouseHarvest_GrownCrop_ProgressesQuestsByCropCount(string forecast, int expectedInWeather)
    {
        var greenHouse = Faker.WorldObject(itemName: "test_greenhouse", className: BuildingClassType.GreenHouse, contractName: "test_greenhouse_contract", state: WorldObjectState.Grown, worldFlatId: 42);
        var player = Faker.Player(world: Faker.World(objects: [greenHouse]));
        player.Quests.Add(Faker.Quest(name: "qm_test_plot_events", length: 5));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        GameSettingsManager.Instance.LoadWeatherForecast(forecast);

        try
        {
            await new GreenHouseHarvest(Context, new ConfigurationBuilder().Build()).HandlePacket(new GreenHouseHarvestRequest { ObjectId = 42 }, player.Id, TestContext.Current.CancellationToken);
        }
        finally
        {
            GameSettingsManager.Instance.LoadWeatherForecast("""{"forecast":[0]}""");
        }

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_plot_events", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(expectedInWeather, 0, 8, 8, 0);
    }

    [Fact]
    public async Task GreenHouseHarvest_GrownCrop_ProgressesPlotAndBuildingHarvestQuests()
    {
        var greenHouse = Faker.WorldObject(itemName: "test_greenhouse", className: BuildingClassType.GreenHouse, contractName: "test_greenhouse_contract", state: WorldObjectState.Grown, worldFlatId: 42);
        var player = Faker.Player(world: Faker.World(objects: [greenHouse]));
        player.Quests.Add(Faker.Quest(name: "qm_test_greenhouse_harvest", length: 8));

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new GreenHouseHarvest(Context, new ConfigurationBuilder().Build()).HandlePacket(new GreenHouseHarvestRequest { ObjectId = 42 }, player.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_greenhouse_harvest", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(8, 8, 8, 8, 8, 1, 1, 0);
    }
}
