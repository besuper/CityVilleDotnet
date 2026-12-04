using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_neighbor_help, qm_test_upgrade_root and qm_test_plant_mechanic in TestData/questSettings.xml
[Collection("Domain")]
public class PlayerNeighborQuestTasksTest
{
    [Theory]
    [InlineData("test_neighbor_crop")]
    [InlineData("test_neighbor_ship")]
    public void Player_HandleQuestsProgress_HarvestNeighborPlotByName_ListedName_ProgressesTask(string itemName)
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_help", length: 4);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestNeighborPlotByName", itemName: itemName);

        quest.Progress.Should().Equal(1, 0, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestNeighborResidence_ByNameAndByRegEx_ProgressesBothTasks()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_help", length: 4);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestNeighborResidenceByName", itemName: "test_neighbor_res");
        player.HandleQuestsProgress("harvestNeighborResidenceByRegEx", itemName: "test_neighbor_res");

        quest.Progress.Should().Equal(0, 1, 1, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_HarvestNeighborResidenceByRegEx_NotMatching_KeepsProgress()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_help", length: 4);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("harvestNeighborResidenceByRegEx", itemName: "test_other_res");

        quest.Progress.Should().Equal(0, 0, 0, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_SendTourNeighborBusinessByRegEx_Matching_ProgressesTask()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_neighbor_help", length: 4);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("sendTourNeighborBusinessByRegEx", itemName: "test_neighbor_bus_2");

        quest.Progress.Should().Equal(0, 0, 0, 1);
    }

    [Theory]
    [InlineData("test_bus_upgradable")]
    [InlineData("test_bus_upgradable_2")]
    public void Player_HandleQuestsProgress_UpgradeItemByRootName_ItemInUpgradeChain_ProgressesTask(string itemName)
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_upgrade_root", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("upgradeItemByName", itemName: itemName);

        quest.Progress.Should().Equal(1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_UpgradeItemByRootName_ItemOutsideUpgradeChain_KeepsProgress()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_upgrade_root", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("upgradeItemByName", itemName: "test_mun_upgradable_2");

        quest.Progress.Should().Equal(0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_PlantMechanicByClass_MatchingClass_ProgressesByAmount()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plant_mechanic", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("plantMechanicByClass", className: "Truck", amount: 3);

        quest.Progress.Should().Equal(3);
    }

    [Fact]
    public void Player_HandleQuestsProgress_PlantMechanicByClass_OtherClass_KeepsProgress()
    {
        var faker = new Faker();
        var player = faker.Player();
        var quest = faker.Quest(name: "qm_test_plant_mechanic", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("plantMechanicByClass", className: "Aircraftcarrier", amount: 3);

        quest.Progress.Should().Equal(0);
    }
}
