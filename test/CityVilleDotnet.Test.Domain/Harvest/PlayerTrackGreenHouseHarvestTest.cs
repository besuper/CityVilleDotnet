using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Harvest;

// See qm_test_greenhouse_harvest in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerTrackGreenHouseHarvestTest
{
    [Fact]
    public void Player_TrackGreenHouseHarvest_ProgressesCropTasksByCountAndBuildingTasksByOne()
    {
        var faker = new Faker();
        var player = faker.Player();
        var greenHouse = faker.WorldObject(itemName: "test_greenhouse", className: BuildingClassType.GreenHouse);
        var quest = faker.Quest(name: "qm_test_greenhouse_harvest", length: 8);
        player.Quests.Add(quest);

        player.TrackGreenHouseHarvest(greenHouse, "test_greenhouse_contract", 8);

        quest.Progress.Should().Equal(8, 8, 8, 8, 8, 1, 1, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestWithoutAmount_ProgressesByOne()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_greenhouse_harvest", length: 8);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestPlotByName", itemName: "test_greenhouse_contract");
        player.HandleQuestsProgress("harvestByClass", className: "Plot");

        quest.Progress.Should().Equal(1, 1, 0, 0, 1, 0, 0, 0);
    }
}
