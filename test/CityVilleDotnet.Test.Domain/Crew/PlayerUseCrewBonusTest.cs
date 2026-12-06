using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Crew;

// test_crew_upgrade: gate "build" needs 4 crew members, gate "pre_upgrade" needs 10
[Collection("Domain")]
public class PlayerUseCrewBonusTest
{
    private const string BuildingName = "test_crew_upgrade";
    private const string CrewBonusName = "crew_bonus";

    [Fact]
    public void Player_UseCrewBonus_EnoughBonus_FillsMissingSlotsAndKeepsTheRest()
    {
        var faker = new Faker();
        var player = faker.Player();
        var building = faker.WorldObject(itemName: BuildingName);
        building.AddCrewMember(null);
        player.AddItem(CrewBonusName, 5);

        var removed = player.UseCrewBonus(building, GameSettingsManager.Instance.GetItem(BuildingName)!, "build");

        removed.Should().BeNull();
        building.CrewMembers.Should().HaveCount(4);
        building.CrewMembers.Should().OnlyContain(x => x.Player == null);
        player.CountInventoryItem(CrewBonusName).Should().Be(2);
    }

    [Fact]
    public void Player_UseCrewBonus_ExactAmount_RemovesItemAndReturnsIt()
    {
        var faker = new Faker();
        var player = faker.Player();
        var building = faker.WorldObject(itemName: BuildingName);
        player.AddItem(CrewBonusName, 10);

        var removed = player.UseCrewBonus(building, GameSettingsManager.Instance.GetItem(BuildingName)!, "pre_upgrade");

        removed.Should().NotBeNull();
        removed.Name.Should().Be(CrewBonusName);
        building.CrewMembers.Should().HaveCount(10);
        player.HasItem(CrewBonusName).Should().BeFalse();
    }

    [Fact]
    public void Player_UseCrewBonus_NotEnoughBonus_DoesNothing()
    {
        var faker = new Faker();
        var player = faker.Player();
        var building = faker.WorldObject(itemName: BuildingName);
        building.AddCrewMember(null);
        player.AddItem(CrewBonusName, 2);

        var removed = player.UseCrewBonus(building, GameSettingsManager.Instance.GetItem(BuildingName)!, "build");

        removed.Should().BeNull();
        building.CrewMembers.Should().HaveCount(1);
        player.CountInventoryItem(CrewBonusName).Should().Be(2);
    }

    [Fact]
    public void Player_UseCrewBonus_CrewComplete_DoesNothing()
    {
        var faker = new Faker();
        var player = faker.Player();
        var building = faker.WorldObject(itemName: BuildingName);

        for (var i = 0; i < 4; i++)
        {
            building.AddCrewMember(null);
        }

        player.AddItem(CrewBonusName, 3);

        var removed = player.UseCrewBonus(building, GameSettingsManager.Instance.GetItem(BuildingName)!, "build");

        removed.Should().BeNull();
        building.CrewMembers.Should().HaveCount(4);
        player.CountInventoryItem(CrewBonusName).Should().Be(3);
    }

    [Fact]
    public void Player_UseCrewBonus_GateIsNotCrew_DoesNothing()
    {
        var faker = new Faker();
        var player = faker.Player();
        var building = faker.WorldObject(itemName: "test_crew_hood");
        player.AddItem(CrewBonusName, 5);

        var removed = player.UseCrewBonus(building, GameSettingsManager.Instance.GetItem("test_crew_hood")!, "build");

        removed.Should().BeNull();
        building.CrewMembers.Should().BeEmpty();
        player.CountInventoryItem(CrewBonusName).Should().Be(5);
    }
}
