using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.HelperClick;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.SocialPost;
using CityVilleDotnet.Factory.Traveler;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.Airport;

// See test_vacation_plane, test_destination (2 seats, 3 cash each) and test_destination_traveler in TestData/gameSettings.xml
[Collection("Domain")]
public class PlayerTravelerTest
{
    private static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static GameItem Item(string name) => GameSettingsManager.Instance.GetItem(name)!;

    private static CityVilleDotnet.Domain.Entities.WorldObject CreatePlane(Faker faker, int worldFlatId = 5)
    {
        return faker.WorldObject(itemName: "test_vacation_plane", className: BuildingClassType.Airplane, contractName: "test_destination", state: WorldObjectState.Planted, worldFlatId: worldFlatId);
    }

    [Fact]
    public void Player_BuyTraveler_PlantedPlane_AddsTravelerAndRemovesCash()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        var player = faker.Player(world: faker.World(objects: [plane]));
        player.SetCash(10);

        player.BuyTraveler(plane, Item("test_destination"));

        player.Cash.Should().Be(7);
        plane.Travelers.Should().ContainSingle().Which.FriendSnuid.Should().BeNull();
    }

    [Fact]
    public void Player_BuyTraveler_NotEnoughCash_ThrowsException()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        var player = faker.Player(world: faker.World(objects: [plane]));
        player.SetCash(2);

        var act = () => player.BuyTraveler(plane, Item("test_destination"));

        act.Should().Throw<DomainException>();
        player.Cash.Should().Be(2);
    }

    [Fact]
    public void Player_BuyTraveler_FullPlane_ThrowsAndKeepsCash()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        plane.AddTraveler(faker.Traveler());
        plane.AddTraveler(faker.FriendTraveler());
        var player = faker.Player(world: faker.World(objects: [plane]));
        player.SetCash(10);

        var act = () => player.BuyTraveler(plane, Item("test_destination"));

        act.Should().Throw<DomainException>();
        player.Cash.Should().Be(10);
        plane.Travelers.Should().HaveCount(2);
    }

    [Fact]
    public void WorldObject_CanAddTraveler_PlaneWithoutContract_ReturnsFalse()
    {
        var plane = new Faker().WorldObject(itemName: "test_vacation_plane", className: BuildingClassType.Airplane, state: WorldObjectState.Plowed);

        plane.CanAddTraveler().Should().BeFalse();
    }

    [Fact]
    public void Player_HarvestMechanicContract_WithTravelers_PaysBonusPerTravelerAndClearsThem()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        plane.AddTraveler(faker.Traveler());
        plane.AddTraveler(faker.FriendTraveler());
        plane.SetFullGrown();
        var player = faker.Player(world: faker.World(objects: [plane]));
        player.SetGold(0);
        var mechanic = Item("test_vacation_plane").Mechanics!.GetMechanicByGameMode("GMPlay")!.GetMechanicItemByType("contractHarvest")!;

        player.HarvestMechanicContract(plane, Item("test_vacation_plane"), mechanic);

        player.Gold.Should().Be(90);
        plane.Travelers.Should().BeEmpty();
    }

    [Fact]
    public void SocialPost_Help_TravelerPost_AddsTravelerToAuthorAndClickToHelper()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        var author = faker.Player(world: faker.World(objects: [plane]));
        author.Snuid = 11;
        var helper = faker.Player();
        helper.Snuid = 22;
        var quest = faker.Quest(name: "qm_test_vacation", length: 2);
        helper.Quests.Add(quest);
        var post = faker.SocialPost(author: author, key: "test_destination_traveler", now: Now);

        post.Help(helper, Now);

        plane.Travelers.Should().ContainSingle().Which.FriendSnuid.Should().Be(22);
        var click = helper.HelperClicks.Should().ContainSingle().Subject;
        click.FriendSnuid.Should().Be(11);
        click.ContractName.Should().Be("test_destination");
        click.IsSent.Should().BeFalse();
        quest.Progress.Should().Equal(1, 0);
        author.HelperClicks.Should().BeEmpty();
    }

    [Fact]
    public void SocialPost_Help_FullPlane_StillGivesClickToHelper()
    {
        var faker = new Faker();
        var plane = CreatePlane(faker);
        plane.AddTraveler(faker.Traveler());
        plane.AddTraveler(faker.Traveler());
        var author = faker.Player(world: faker.World(objects: [plane]));
        var helper = faker.Player();
        var post = faker.SocialPost(author: author, key: "test_destination_traveler", now: Now);

        post.Help(helper, Now);

        plane.Travelers.Should().HaveCount(2);
        helper.HelperClicks.Should().ContainSingle();
    }

    [Fact]
    public void Player_CollectHelperClickRewards_PaysOncePerFriendAndKeepsUnsentClicks()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.HelperClicks.AddRange([faker.HelperClick(friendSnuid: 1), faker.HelperClick(friendSnuid: 1), faker.HelperClick(friendSnuid: 2)]);
        player.MarkHelperClicksSent();
        var unsentClick = faker.HelperClick(friendSnuid: 3);
        player.HelperClicks.Add(unsentClick);
        var xp = player.Xp;

        player.CollectHelperClickRewards();

        player.Xp.Should().Be(xp + 2);
        player.HelperClicks.Should().Equal(unsentClick);
    }

    [Fact]
    public void Player_HandleQuestsProgress_CountVacationFriendHelps_UsesFullestPlane()
    {
        var faker = new Faker();
        var fullPlane = CreatePlane(faker, 5);
        fullPlane.AddTraveler(faker.FriendTraveler());
        fullPlane.AddTraveler(faker.Traveler());
        var otherPlane = CreatePlane(faker, 6);
        otherPlane.AddTraveler(faker.FriendTraveler());
        var player = faker.Player(world: faker.World(objects: [otherPlane, fullPlane]));
        var quest = faker.Quest(name: "qm_test_vacation", length: 2);
        player.Quests.Add(quest);

        player.HandleQuestsProgress("");

        quest.Progress.Should().Equal(0, 2);
    }

    [Fact]
    public void FriendRewardDto_ToFriendRewardDtos_IgnoresBoughtTravelers()
    {
        var faker = new Faker();
        var friendPlane = CreatePlane(faker, 5);
        friendPlane.AddTraveler(faker.Traveler());
        friendPlane.AddTraveler(faker.FriendTraveler(friendSnuid: 22, helpedAt: 1_750_000_000));
        var boughtPlane = CreatePlane(faker, 6);
        boughtPlane.AddTraveler(faker.Traveler());
        var world = faker.World(objects: [friendPlane, boughtPlane]);

        var rewards = new[] { world }.ToFriendRewardDtos();

        var reward = rewards.Should().ContainSingle(x => x.Key == "test_destination_traveler").Which.Value.Should().ContainSingle().Subject;
        reward.Id.Should().Be(5);
        reward.Helpers.Should().ContainSingle(x => x.Key == "22").Which.Value.TimeHelped.Should().Be(1_750_000_000);
    }

    [Fact]
    public void HelperClickDto_ToHelperClickDtos_SendsOnlySentClicksByFriend()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.HelperClicks.Add(faker.HelperClick(friendSnuid: 22, contractName: "test_destination", clickedAt: 1_750_000_000));
        player.MarkHelperClicksSent();
        player.HelperClicks.Add(faker.HelperClick(friendSnuid: 33));

        var clicks = player.ToHelperClickDtos()["vacationDestination"];

        var click = clicks.Should().ContainSingle(x => x.Key == "i22").Which.Value.Should().ContainSingle().Subject;
        clicks.Should().HaveCount(1);
        click.ContractName.Should().Be("test_destination");
        click.Ts.Should().Be(1_750_000_000);
    }
}
