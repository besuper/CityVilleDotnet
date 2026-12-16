using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Quest;

// See qm_test_init_items to qm_test_downtown_value in TestData/questSettings.xml
// The world needs at least one object for the global quest checks to run (Player.IsWorldLoaded)
[Collection("Domain")]
public class PlayerWorldStateQuestTasksTest
{
    private static Player CreatePlayer(Faker faker, WorldType worldType = WorldType.Main, params CityVilleDotnet.Domain.Entities.WorldObject[] objects)
    {
        var player = faker.Player(world: faker.World(objects: [faker.WorldObject(itemName: "test_filler"), ..objects], type: worldType));
        player.SwitchWorld(worldType);

        return player;
    }

    private static CityVilleDotnet.Domain.Entities.WorldObject Garden(Faker faker, string itemName, int flowers)
    {
        var garden = faker.WorldObject(itemName: itemName, className: BuildingClassType.Garden);

        for (var i = 0; i < flowers; i++)
        {
            garden.FillSlot(i, "test_flower", flowers);
        }

        return garden;
    }

    private static CityVilleDotnet.Domain.Entities.WorldObject CrewBuilding(Faker faker, string itemName, int crew)
    {
        var building = faker.WorldObject(itemName: itemName, className: BuildingClassType.Municipal);

        for (var i = 0; i < crew; i++)
        {
            building.AddCrewMember(null);
        }

        return building;
    }

    [Fact]
    public void Player_HandleQuestsProgress_CheckItemsAtInit_SumsListedItems()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_init_items", length: 4);
        player.Quests.Add(quest);
        player.AddItem("test_vote_a", 2);
        player.AddItem("test_vote_b");

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(3, 3, 3, 3);
    }

    [Fact]
    public void Player_HandleQuestsProgress_LowerState_OnlyStickyTasksKeepProgress()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_init_items", length: 4);
        Array.Fill(quest.Progress, 4);
        player.Quests.Add(quest);
        player.AddItem("test_vote_a");

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(4, 4, 1, 1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CheckedTwice_DoesNotCountSameItemsAgain()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_init_items", length: 4);
        player.Quests.Add(quest);
        player.AddItem("test_vote_a", 2);

        player.HandleQuestsProgress("");
        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(2, 2, 2, 2);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CheckTheme_CountsListedActiveThemes()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_theme", length: 1);
        player.Quests.Add(quest);
        player.GetWorld().UpdateTheme("test_snow_night", true);
        player.GetWorld().UpdateTheme("test_other_theme", true);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(1);
    }

    [Fact]
    public void Player_HandleQuestsProgress_GardenFlowers_CountsPlantedFlowersByGardenType()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, objects: [Garden(faker, "test_garden_rose", 2), Garden(faker, "test_garden_tulip", 3)]);
        var quest = faker.Quest(name: "qm_test_garden", length: 2);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(2, 5);
    }

    [Theory]
    [InlineData("test_crew_hood", 4, 0, 1)]
    [InlineData("test_crew_hood", 3, 1, 1)]
    [InlineData("test_crew_hood", 3, 0, 0)]
    [InlineData("test_crew_upgrade", 0, 0, 1)]
    [InlineData("test_filler", 4, 0, 0)]
    public void Player_HandleQuestsProgress_IsMechanicCrewGateComplete_ChecksCrewOrNextLevel(string itemName, int crew, int crewBonus, int expected)
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, objects: [CrewBuilding(faker, itemName, crew)]);
        var quest = faker.Quest(name: "qm_test_crew_gate", length: 1);
        player.Quests.Add(quest);

        if (crewBonus > 0)
        {
            player.AddItem("crew_bonus", crewBonus);
        }

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(expected);
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(2, 0, 1)]
    [InlineData(0, 2, 1)]
    [InlineData(2, 2, 2)]
    [InlineData(1, 1, 0)]
    public void Player_HandleQuestsProgress_BroadwayGateComplete_CountsCompletedGates(int materials, int crew, int expected)
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, objects: [CrewBuilding(faker, "test_broadway", crew)]);
        var quest = faker.Quest(name: "qm_test_broadway", length: 1);
        player.Quests.Add(quest);

        if (materials > 0)
        {
            player.AddItem("test_gate_material", materials);
        }

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(expected);
    }

    [Fact]
    public void Player_HandleQuestsProgress_BroadwayGateComplete_FinishedHotel_SetsThree()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, objects: [faker.WorldObject(itemName: "test_resort_hotel", className: BuildingClassType.Hotel)]);
        var quest = faker.Quest(name: "qm_test_broadway", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(3);
    }

    [Fact]
    public void Player_HandleQuestsProgress_BroadwayGateComplete_NoBuilding_KeepsProgress()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_broadway", length: 1);
        quest.Progress[0] = 2;
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(2);
    }

    // startingEnergyMax is 12 in TestData/gameSettings.xml
    [Fact]
    public void Player_HandleQuestsProgress_CountPlayerResourceCapacityByType_SetsEnergyMaxOnly()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker);
        var quest = faker.Quest(name: "qm_test_resource_capacity", length: 2);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(12, 0);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CompareDowntownAppraisalYield_Downtown_SetsYieldWithBonus()
    {
        var faker = new Faker();
        var tower = faker.WorldObject(itemName: "test_appraised_tower", className: BuildingClassType.Municipal);
        tower.AddBonusAppraisal(20, "test_appraisal");
        var player = CreatePlayer(faker, WorldType.Downtown, tower);
        var quest = faker.Quest(name: "qm_test_downtown_value", length: 1);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(120);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CompareDowntownAppraisalYield_MainWorld_KeepsProgress()
    {
        var faker = new Faker();
        var player = CreatePlayer(faker, objects: [faker.WorldObject(itemName: "test_appraised_tower", className: BuildingClassType.Municipal)]);
        var quest = faker.Quest(name: "qm_test_downtown_value", length: 1);
        quest.Progress[0] = 50;
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(50);
    }
}
