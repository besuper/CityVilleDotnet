using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.PreyGroup;
using CityVilleDotnet.Factory.PreyHunter;
using CityVilleDotnet.Factory.SocialPost;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Domain.Fixtures;

namespace CityVilleDotnet.Test.Domain.SocialPost;

// See testcops, test_viral_hunter, test_viral_train and test_train in TestData/gameSettings.xml
[Collection("Domain")]
public class SocialPostWallRewardTest
{
    private const string GroupId = "testcops";
    private const string DonutReward = "reward_hunterPrey_testcops_donut";
    private const string DefaultHub = "test_cops_hub";
    private const string SuperheroHub = "test_cops_hub_2";
    private static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void SocialPost_Help_HunterPreyDefaultMode_WakesSleepingHunterOfHelperAndAuthor()
    {
        var faker = new Faker();
        var author = CreatePreyPlayer(faker, DefaultHub, HunterState.Patrolling, HunterState.Sleeping);
        var helper = CreatePreyPlayer(faker, DefaultHub, HunterState.Patrolling, HunterState.Sleeping);
        var authorGoods = author.Goods;
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: author, key: "test_viral_hunter", now: Now);

        var granted = post.Help(helper, Now);

        granted.Should().ContainSingle().Which.Type.Should().Be(DonutReward);
        GetHunters(helper).Should().OnlyContain(x => x.State == HunterState.Patrolling);
        GetHunters(author).Should().OnlyContain(x => x.State == HunterState.Patrolling);
        helper.Goods.Should().Be(helperGoods);
        author.Goods.Should().Be(authorGoods);
    }

    [Fact]
    public void SocialPost_Help_HunterPreyDefaultMode_WakesOnlyFirstSleepingHunter()
    {
        var faker = new Faker();
        var helper = CreatePreyPlayer(faker, DefaultHub, HunterState.Sleeping, HunterState.Sleeping);
        var post = faker.SocialPost(author: CreatePreyPlayer(faker, DefaultHub), key: "test_viral_hunter", now: Now);

        post.Help(helper, Now);

        GetHunters(helper).Single(x => x.Position == 0).State.Should().Be(HunterState.Patrolling);
        GetHunters(helper).Single(x => x.Position == 1).State.Should().Be(HunterState.Sleeping);
    }

    [Fact]
    public void SocialPost_Help_HunterPreyNoSleepingHunter_GrantsNothing()
    {
        var faker = new Faker();
        var helper = CreatePreyPlayer(faker, DefaultHub, HunterState.Patrolling);
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: CreatePreyPlayer(faker, DefaultHub), key: "test_viral_hunter", now: Now);

        var granted = post.Help(helper, Now);

        granted.Should().BeEmpty();
        helper.Goods.Should().Be(helperGoods);
        post.Helpers.Should().ContainSingle();
    }

    [Fact]
    public void SocialPost_Help_HunterPreyHelperWithoutGroup_GrantsNothing()
    {
        var faker = new Faker();
        var helper = faker.Player();
        var post = faker.SocialPost(author: CreatePreyPlayer(faker, DefaultHub), key: "test_viral_hunter", now: Now);

        var granted = post.Help(helper, Now);

        granted.Should().BeEmpty();
        post.Helpers.Should().ContainSingle();
    }

    [Fact]
    public void SocialPost_Help_HunterPreySuperheroMode_GrantsGoodsToHelperAndAuthor()
    {
        var faker = new Faker();
        var author = CreatePreyPlayer(faker, SuperheroHub, HunterState.Sleeping);
        var helper = CreatePreyPlayer(faker, SuperheroHub, HunterState.Sleeping);
        var authorGoods = author.Goods;
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: author, key: "test_viral_hunter", now: Now);

        var granted = post.Help(helper, Now);

        var reward = granted.Should().ContainSingle().Subject;
        reward.Type.Should().Be("reward_goods");
        reward.Amount.Should().Be(25);
        helper.Goods.Should().Be(helperGoods + 25);
        author.Goods.Should().Be(authorGoods + 25);
        GetHunters(helper).Should().OnlyContain(x => x.State == HunterState.Sleeping);
        GetHunters(author).Should().OnlyContain(x => x.State == HunterState.Sleeping);
    }

    [Fact]
    public void SocialPost_Help_HunterPreySuperheroHubInAnotherWorld_GrantsGoods()
    {
        var faker = new Faker();
        var helper = CreatePreyPlayer(faker, DefaultHub, HunterState.Sleeping);
        helper.AddWorld(faker.World(type: WorldType.Downtown, objects: [faker.WorldObject(itemName: SuperheroHub)]));
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: CreatePreyPlayer(faker, DefaultHub), key: "test_viral_hunter", now: Now);

        var granted = post.Help(helper, Now);

        granted.Should().ContainSingle().Which.Type.Should().Be("reward_goods");
        helper.Goods.Should().Be(helperGoods + 25);
        GetHunters(helper).Should().OnlyContain(x => x.State == HunterState.Sleeping);
    }

    [Fact]
    public void SocialPost_Help_HunterPreyAfterMaxHostRewards_OnlyRewardsHelpers()
    {
        var faker = new Faker();
        var author = CreatePreyPlayer(faker, SuperheroHub);
        var authorGoods = author.Goods;
        var post = faker.SocialPost(author: author, key: "test_viral_hunter", now: Now);
        var helpers = Enumerable.Range(0, 3).Select(_ => CreatePreyPlayer(faker, SuperheroHub)).ToList();
        var helperGoods = helpers.Select(x => x.Goods).ToList();

        helpers.ForEach(x => post.Help(x, Now));

        author.Goods.Should().Be(authorGoods + 50);
        helpers.Select(x => x.Goods).Should().Equal(helperGoods.Select(x => x + 25));
    }

    [Fact]
    public void SocialPost_Create_TrainPost_StoresAuthorWorld()
    {
        var faker = new Faker();
        var author = faker.Player();
        author.AddWorld(faker.World(type: WorldType.Downtown));
        author.SwitchWorld(WorldType.Downtown);

        var post = faker.SocialPost(author: author, key: "test_viral_train", now: Now);

        post.IsTrainRequest().Should().BeTrue();
        post.GetTrainWorld().Should().Be(WorldType.Downtown);
    }

    [Fact]
    public void SocialPost_Help_TrainPost_AddsHelperStopAndGrantsGoods()
    {
        var faker = new Faker();
        var author = CreateTrainPlayer(faker);
        var helper = CreateHelper(faker, 101);
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: author, key: "test_viral_train", now: Now);

        var granted = post.Help(helper, Now);

        granted.Should().ContainSingle().Which.Type.Should().Be("reward_goods");
        helper.Goods.Should().Be(helperGoods + 25);
        GetTrainStops(author, WorldType.Main).Should().Equal(101);
    }

    [Fact]
    public void SocialPost_Help_TrainPostAuthorSwitchedWorld_AddsStopToPostWorldTrain()
    {
        var faker = new Faker();
        var author = CreateTrainPlayer(faker);
        author.AddWorld(faker.World(type: WorldType.Downtown));
        author.GetWorldByType(WorldType.Downtown)!.StartTrainOrder("test_train", TrainOperationType.Sell, "goods", 0);
        author.SwitchWorld(WorldType.Downtown);
        var post = faker.SocialPost(author: author, key: "test_viral_train", now: Now);
        author.SwitchWorld(WorldType.Main);
        var helper = CreateHelper(faker, 101);

        post.Help(helper, Now);

        GetTrainStops(author, WorldType.Downtown).Should().Equal(101);
        GetTrainStops(author, WorldType.Main).Should().BeEmpty();
    }

    [Fact]
    public void SocialPost_Help_TrainPostFullTrain_StillRewardsHelper()
    {
        var faker = new Faker();
        var author = CreateTrainPlayer(faker);
        var post = faker.SocialPost(author: author, key: "test_viral_train", now: Now);
        var helpers = Enumerable.Range(101, 3).Select(snuid => CreateHelper(faker, snuid)).ToList();
        var helperGoods = helpers.Select(x => x.Goods).ToList();

        helpers.ForEach(x => post.Help(x, Now));

        GetTrainStops(author, WorldType.Main).Should().Equal(101, 102);
        helpers.Select(x => x.Goods).Should().Equal(helperGoods.Select(x => x + 25));
    }

    [Fact]
    public void SocialPost_Help_TrainPostNoTrainRunning_StillRewardsHelper()
    {
        var faker = new Faker();
        var author = faker.Player();
        var helper = CreateHelper(faker, 101);
        var helperGoods = helper.Goods;
        var post = faker.SocialPost(author: author, key: "test_viral_train", now: Now);

        post.Help(helper, Now);

        helper.Goods.Should().Be(helperGoods + 25);
        author.GetWorldByType(WorldType.Main)!.TrainOrder.Should().BeNull();
    }

    private static CityVilleDotnet.Domain.Entities.Player CreatePreyPlayer(Faker faker, string hub, params HunterState[] hunters)
    {
        var player = faker.Player(world: faker.World(objects: [faker.WorldObject(itemName: hub)]));
        player.PreyGroups.Add(faker.PreyGroup(groupId: GroupId, hunters: hunters.Select((state, position) => faker.PreyHunter(position: position, state: state)).ToList()));

        return player;
    }

    private static CityVilleDotnet.Domain.Entities.Player CreateTrainPlayer(Faker faker)
    {
        var player = faker.Player();
        player.GetWorldByType(WorldType.Main)!.StartTrainOrder("test_train", TrainOperationType.Sell, "goods", 0);

        return player;
    }

    private static CityVilleDotnet.Domain.Entities.Player CreateHelper(Faker faker, int snuid)
    {
        var helper = faker.Player();
        helper.Snuid = snuid;

        return helper;
    }

    private static List<CityVilleDotnet.Domain.Entities.PreyHunter> GetHunters(CityVilleDotnet.Domain.Entities.Player player)
    {
        return player.PreyGroups.Single(x => x.GroupId == GroupId).Hunters;
    }

    private static List<int> GetTrainStops(CityVilleDotnet.Domain.Entities.Player player, WorldType world)
    {
        return player.GetWorldByType(world)!.TrainOrder!.Workers.Select(x => x.Zid).ToList();
    }
}
