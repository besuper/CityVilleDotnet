using AwesomeAssertions;
using CityVilleDotnet.Api.Services.AutomationService;
using CityVilleDotnet.Api.Services.WorldService;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.WorldService;

// See test_gift_residence and test_gift_validation in TestData/gameSettings.xml
[Collection("Database")]
public class HarvestGiftTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const long OneHourMs = 3_600_000;
    private const int ResidenceId = 1;

    [Theory]
    [InlineData(true, true, 0, 1)]
    [InlineData(true, true, 2, 3)]
    [InlineData(true, true, 3, 3)]
    [InlineData(false, true, 0, 0)]
    [InlineData(true, false, 0, 0)]
    public async Task Harvest_GiftResidence_DropsGiftOnlyWhenValid(bool isUnlocked, bool hasTree, int ownedGifts, int expectedGifts)
    {
        var playerId = await SeedPlayerAsync(isUnlocked, hasTree, ownedGifts);
        var handler = new Harvest(Context, NullLogger<Harvest>.Instance, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(new HarvestRequest { Building = new BuildingHarvestRequest { Id = ResidenceId } }, playerId, TestContext.Current.CancellationToken);

        await AssertGiftsAsync(response, playerId, expectedGifts, expectedRolls: expectedGifts - ownedGifts);
    }

    [Fact]
    public async Task AutoCollectRent_GiftResidence_DropsGift()
    {
        var playerId = await SeedPlayerAsync(isUnlocked: true, hasTree: true, ownedGifts: 0);
        var handler = new AutoCollectRent(Context, new ConfigurationBuilder().Build());

        var response = await handler.HandlePacket(new AutoCollectRentRequest { MapResourceIds = [ResidenceId] }, playerId, TestContext.Current.CancellationToken);

        await AssertGiftsAsync(response, playerId, expectedGifts: 1, expectedRolls: 1);
    }

    private async Task<Guid> SeedPlayerAsync(bool isUnlocked, bool hasTree, int ownedGifts)
    {
        var residence = Faker.WorldObject(itemName: "test_gift_residence", className: BuildingClassType.Residence, state: WorldObjectState.Planted, plantTime: ServerUtils.GetCurrentTime() - OneHourMs, worldFlatId: ResidenceId);
        var objects = new List<WorldObject> { residence };

        if (hasTree)
        {
            objects.Add(Faker.WorldObject(itemName: "test_gift_tree", className: BuildingClassType.Decoration, worldFlatId: 2));
        }

        var player = Faker.Player(world: Faker.World(objects: objects));
        player.SetLevel(2);

        if (isUnlocked)
        {
            player.SetCash(10);
            player.UnlockEarlyFeature("test_early_unlock_flat");
        }

        if (ownedGifts > 0)
        {
            player.AddItem("test_gift_material", ownedGifts);
        }

        await Context.AddAsync(player, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        // The handler must load the tree and the unlock by itself
        Context.ChangeTracker.Clear();

        return player.Id;
    }

    private async Task AssertGiftsAsync(ASObject response, Guid playerId, int expectedGifts, int expectedRolls)
    {
        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(x => x.Id == playerId, TestContext.Current.CancellationToken);

        player.CountInventoryItem("test_gift_material").Should().Be(expectedGifts);
        player.RollCounter.Should().Be(expectedRolls);
    }
}
