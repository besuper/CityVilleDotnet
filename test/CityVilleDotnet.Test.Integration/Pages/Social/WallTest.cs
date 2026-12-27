using System.Security.Claims;
using AwesomeAssertions;
using CityVilleDotnet.Api.Common.Identity;
using CityVilleDotnet.Api.Common.Social;
using CityVilleDotnet.Api.Pages.Social;
using CityVilleDotnet.Api.Resources;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.PreyGroup;
using CityVilleDotnet.Factory.PreyHunter;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace CityVilleDotnet.Test.Integration.Pages.Social;

// See testcops, test_viral_hunter, test_viral_train and test_train in TestData/gameSettings.xml
[Collection("Database")]
public class WallTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string GroupId = "testcops";

    [Fact]
    public async Task Wall_OnPostHelp_HunterPreyDefaultMode_WakesHunterOfHelperAndAuthor()
    {
        var author = CreatePreyPlayer("test_cops_hub");
        var helper = CreatePreyPlayer("test_cops_hub");
        var postId = await SeedPost(author, helper, "test_viral_hunter");

        await HelpAsync(helper, postId);

        GetHunterStates(await ReloadAsync(author)).Should().Equal(HunterState.Patrolling);
        GetHunterStates(await ReloadAsync(helper)).Should().Equal(HunterState.Patrolling);
    }

    [Fact]
    public async Task Wall_OnPostHelp_HunterPreySuperheroHubInAnotherWorld_GrantsGoodsToHelperAndAuthor()
    {
        var author = CreatePreyPlayer("test_cops_hub");
        author.AddWorld(Faker.World(type: WorldType.Downtown, objects: [Faker.WorldObject(itemName: "test_cops_hub_2")]));
        var helper = CreatePreyPlayer("test_cops_hub");
        helper.AddWorld(Faker.World(type: WorldType.Downtown, objects: [Faker.WorldObject(itemName: "test_cops_hub_2")]));
        var authorGoods = author.Goods;
        var helperGoods = helper.Goods;
        var postId = await SeedPost(author, helper, "test_viral_hunter");

        await HelpAsync(helper, postId);

        var reloadedAuthor = await ReloadAsync(author);
        var reloadedHelper = await ReloadAsync(helper);
        reloadedAuthor.Goods.Should().Be(authorGoods + 25);
        reloadedHelper.Goods.Should().Be(helperGoods + 25);
        GetHunterStates(reloadedAuthor).Should().Equal(HunterState.Sleeping);
        GetHunterStates(reloadedHelper).Should().Equal(HunterState.Sleeping);
    }

    [Fact]
    public async Task Wall_OnPostHelp_TrainPostAuthorSwitchedWorld_AddsHelperStopToPostWorldTrain()
    {
        var author = Faker.Player();
        author.AddWorld(Faker.World(type: WorldType.Downtown));
        author.GetWorldByType(WorldType.Main)!.StartTrainOrder("test_train", TrainOperationType.Sell, "goods", 0);
        author.GetWorldByType(WorldType.Downtown)!.StartTrainOrder("test_train", TrainOperationType.Sell, "goods", 0);
        author.SwitchWorld(WorldType.Downtown);
        var helper = Faker.Player();
        var helperGoods = helper.Goods;
        var postId = await SeedPost(author, helper, "test_viral_train");
        author.SwitchWorld(WorldType.Main);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await HelpAsync(helper, postId);

        var reloadedAuthor = await ReloadAsync(author);
        reloadedAuthor.GetWorldByType(WorldType.Downtown)!.TrainOrder!.Workers.Select(x => x.Zid).Should().Equal(helper.Snuid);
        reloadedAuthor.GetWorldByType(WorldType.Main)!.TrainOrder!.Workers.Should().BeEmpty();
        (await ReloadAsync(helper)).Goods.Should().Be(helperGoods + 25);
    }

    [Fact]
    public async Task Wall_OnPostHelp_TravelerPost_SavesTravelerAndHelperClick()
    {
        var plane = Faker.WorldObject(itemName: "test_vacation_plane", className: BuildingClassType.Airplane, contractName: "test_destination", state: WorldObjectState.Planted);
        var author = Faker.Player(world: Faker.World(objects: [plane]));
        var helper = Faker.Player();
        var postId = await SeedPost(author, helper, "test_destination_traveler");

        await HelpAsync(helper, postId);

        var storedPlane = await Context.Set<WorldObject>().Include(x => x.Travelers).SingleAsync(x => x.Id == plane.Id, TestContext.Current.CancellationToken);
        storedPlane.Travelers.Should().ContainSingle().Which.FriendSnuid.Should().Be(helper.Snuid);
        var storedHelper = await Context.Set<Player>().Include(x => x.HelperClicks).SingleAsync(x => x.Id == helper.Id, TestContext.Current.CancellationToken);
        storedHelper.HelperClicks.Should().ContainSingle().Which.FriendSnuid.Should().Be(author.Snuid);
    }

    private Player CreatePreyPlayer(string hub)
    {
        var player = Faker.Player(world: Faker.World(objects: [Faker.WorldObject(itemName: hub)]));
        player.PreyGroups.Add(Faker.PreyGroup(groupId: GroupId, hunters: [Faker.PreyHunter(position: 0, state: HunterState.Sleeping)]));

        return player;
    }

    private async Task<int> SeedPost(Player author, Player helper, string key)
    {
        author.Publish(SocialPostType.Feed, key, "{}", null, null, 0, null, null, DateTime.UtcNow);

        await Context.AddRangeAsync([author, helper], TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        return author.SocialPosts.Single().Id;
    }

    private async Task HelpAsync(Player helper, int postId)
    {
        Context.ChangeTracker.Clear();
        var page = CreatePage(helper);

        var result = await page.OnPostHelpAsync(postId, null, false, ct: TestContext.Current.CancellationToken);

        result.Should().BeOfType<RedirectToPageResult>();
        page.TempData.Should().NotContainKey("Error");
        Context.ChangeTracker.Clear();
    }

    private Task<Player> ReloadAsync(Player player)
    {
        return Context.Set<Player>()
            .AsSplitQuery()
            .Include(x => x.Worlds)
            .ThenInclude(x => x.TrainOrder)
            .ThenInclude(x => x!.Workers)
            .Include(x => x.PreyGroups)
            .ThenInclude(x => x.Hunters)
            .SingleAsync(x => x.Id == player.Id, TestContext.Current.CancellationToken);
    }

    private static List<HunterState> GetHunterStates(Player player)
    {
        return player.PreyGroups.Single(x => x.GroupId == GroupId).Hunters.Select(x => x.State).ToList();
    }

    private WallModel CreatePage(Player currentPlayer)
    {
        var localizer = new StringLocalizer<SharedResource>(new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()), NullLoggerFactory.Instance));

        // the renderer only reads lang files for item rewards, none of these virals give one
        var feedTextRenderer = new FeedTextRenderer(null!, NullLogger<FeedTextRenderer>.Instance);

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity([new Claim(PlayerClaims.PlayerId, currentPlayer.Id.ToString())], "Test"))
        };

        return new WallModel(Context, feedTextRenderer, localizer)
        {
            PageContext = new PageContext
            {
                HttpContext = httpContext,
                ViewData = new ViewDataDictionary(new EmptyModelMetadataProvider(), new ModelStateDictionary())
            },
            TempData = new TempDataDictionary(httpContext, new NoTempDataProvider())
        };
    }

    private class NoTempDataProvider : ITempDataProvider
    {
        public IDictionary<string, object> LoadTempData(HttpContext context) => new Dictionary<string, object>();

        public void SaveTempData(HttpContext context, IDictionary<string, object> values)
        {
        }
    }
}
