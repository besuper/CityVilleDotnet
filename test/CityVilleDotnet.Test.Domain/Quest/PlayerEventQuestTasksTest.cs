using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_single_events and qm_test_plot_events in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerEventQuestTasksTest
{
    [Theory]
    [InlineData("supplyResortBusiness", 0)]
    [InlineData("upgradeHotelGuest", 1)]
    [InlineData("acceptHotelVIPStatus", 2)]
    [InlineData("grantVIPHotelAccess", 3)]
    [InlineData("sawFlashMob", 4)]
    public void Player_HandleQuestsProgress_SingleEvent_ProgressesMatchingTaskByOne(string action, int taskIndex)
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_single_events", length: 5);
        player.Quests.Add(quest);
        var expected = new int[5];
        expected[taskIndex] = 2;

        player.HandleQuestsProgress(action);
        player.HandleQuestsProgress(action);

        quest.Progress.Should().Equal(expected);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestPlotInWeather_ProgressesCurrentWeatherByAmount()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plot_events", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestPlotInWeather", className: "showers", amount: 8);

        quest.Progress.Should().Equal(8, 0, 0, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestPlotsInGreenHouse_ProgressesListedCropAndAnyPlotByAmount()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plot_events", length: 5);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestPlotsInGreenHouse", itemName: "test_greenhouse_contract", amount: 8);

        quest.Progress.Should().Equal(0, 0, 8, 8, 0);
    }
}
