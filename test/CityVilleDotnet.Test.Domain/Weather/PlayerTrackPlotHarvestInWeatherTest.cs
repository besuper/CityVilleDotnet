using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using Microsoft.Extensions.Time.Testing;

namespace CityVilleDotnet.Test.Domain.Weather;

// See qm_test_plot_events in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerTrackPlotHarvestInWeatherTest : IDisposable
{
    private const string Sunny = """{"forecast":[0]}""";
    private const string Rainy = """{"forecast":[1]}""";

    public void Dispose()
    {
        GameSettingsManager.Instance.LoadWeatherForecast(Sunny);
    }

    [Fact]
    public void Player_TrackPlotHarvestInWeather_Raining_ProgressesShowersTask()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plot_events", length: 5);
        player.Quests.Add(quest);
        GameSettingsManager.Instance.LoadWeatherForecast(Rainy);

        player.TrackPlotHarvestInWeather();
        player.TrackPlotHarvestInWeather(8);

        quest.Progress.Should().Equal(9, 0, 0, 0, 0);
    }

    [Fact]
    public void Player_TrackPlotHarvestInWeather_Sunny_KeepsProgress()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plot_events", length: 5);
        player.Quests.Add(quest);
        GameSettingsManager.Instance.LoadWeatherForecast(Sunny);

        player.TrackPlotHarvestInWeather();

        quest.Progress.Should().Equal(0, 0, 0, 0, 0);
    }

    // The weather day changes at 07:00 UTC, 2026-01-15 is an even day since the epoch
    [Theory]
    [InlineData(6, 59, false)]
    [InlineData(7, 0, true)]
    public void GameSettingsManager_IsRaining_ChangesForecastDayAtSevenUtc(int hour, int minute, bool expected)
    {
        ServerUtils.TimeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 1, 15, hour, minute, 0, TimeSpan.Zero));
        GameSettingsManager.Instance.LoadWeatherForecast("""{"forecast":[1,0]}""");

        GameSettingsManager.Instance.IsRaining().Should().Be(expected);
    }
}
