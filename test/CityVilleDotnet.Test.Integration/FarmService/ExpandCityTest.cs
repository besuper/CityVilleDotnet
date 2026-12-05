using AwesomeAssertions;
using CityVilleDotnet.Api.Services.FarmService;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Test.Integration.Fixtures;
using FluorineFx;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace CityVilleDotnet.Test.Integration.FarmService;

[Collection("Database")]
public class ExpandCityTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string ExpansionItemName = "expansion_18x18";
    private const string TreeItemName = "tree_oak";

    [Fact]
    public async Task ExpandCity_ValidRequest()
    {
        var permit = Faker.InventoryItem(itemName: "permits", amount: 5);
        var world = Faker.World();
        var user = Faker.Player(world: world);
        user.SetGold(20000);
        user.InventoryItems.Add(permit);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var request = new ExpandCityRequest
        {
            ItemName = ExpansionItemName,
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees =
            [
                new ExpandCityTree { Id = 1, ItemName = TreeItemName, X = 42, Y = 42 },
                new ExpandCityTree { Id = 2, ItemName = TreeItemName, X = 44, Y = 44 }
            ]
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var data = response["data"] as ASObject;
        data.Should().NotBeNull();

        var remappedTrees = data["trees"] as List<object>;
        remappedTrees.Should().NotBeNull();
        remappedTrees.Should().HaveCount(2);

        var mapRect = await Context.Set<MapRect>().FirstOrDefaultAsync(m => m.X == 40 && m.Y == 40, TestContext.Current.CancellationToken);

        mapRect.Should().NotBeNull();
        mapRect.Width.Should().Be(18);
        mapRect.Height.Should().Be(18);

        var trees = await Context.Set<WorldObject>()
            .Where(o => o.ItemName == TreeItemName)
            .ToListAsync(TestContext.Current.CancellationToken);

        trees.Should().HaveCount(2);

        var updatedPlayer = await Context.Set<Player>().FirstOrDefaultAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        updatedPlayer!.ExpansionsPurchased.Should().Be(1);
        updatedPlayer.Gold.Should().Be(0);

        var updatedPermit = await Context.Set<InventoryItem>().FirstOrDefaultAsync(i => i.Name == "permits", TestContext.Current.CancellationToken);

        // First expansion requires 1 permit, so 5 - 1 = 4
        updatedPermit.Should().NotBeNull();
        updatedPermit.Amount.Should().Be(4);
    }

    [Fact]
    public async Task ExpandCity_NoTrees()
    {
        var permit = Faker.InventoryItem(itemName: "permits", amount: 5);
        var world = Faker.World();
        var user = Faker.Player(world: world);
        user.SetGold(20000);
        user.InventoryItems.Add(permit);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var request = new ExpandCityRequest
        {
            ItemName = ExpansionItemName,
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees = []
        };

        var response = await handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var mapRect = await Context.Set<MapRect>().FirstOrDefaultAsync(m => m.X == 40 && m.Y == 40, TestContext.Current.CancellationToken);

        mapRect.Should().NotBeNull();

        var trees = await Context.Set<WorldObject>()
            .Where(o => o.ItemName == TreeItemName)
            .ToListAsync(TestContext.Current.CancellationToken);

        trees.Should().BeEmpty();
    }

    [Fact]
    public async Task ExpandCity_NotEnoughPermits_ThrowsException()
    {
        var world = Faker.World();
        var user = Faker.Player(world: world);
        user.SetGold(20000);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var request = new ExpandCityRequest
        {
            ItemName = ExpansionItemName,
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees = []
        };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.ForceReload);
    }

    [Fact]
    public async Task ExpandCity_NotExistingItem_ThrowsException()
    {
        var permit = Faker.InventoryItem(itemName: "permits", amount: 5);
        var world = Faker.World();
        var user = Faker.Player(world: world);
        user.SetGold(20000);
        user.InventoryItems.Add(permit);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var request = new ExpandCityRequest
        {
            ItemName = "unknown",
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees = []
        };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<Exception>().WithMessage("*Can't find item*");
    }

    [Fact]
    public async Task ExpandCity_NotEnoughMoney()
    {
        var permit = Faker.InventoryItem(itemName: "permits", amount: 5);
        var world = Faker.World();
        var user = Faker.Player(world: world);
        user.SetGold(150);
        user.InventoryItems.Add(permit);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var request = new ExpandCityRequest
        {
            ItemName = ExpansionItemName,
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees =
            [
                new ExpandCityTree { Id = 1, ItemName = TreeItemName, X = 42, Y = 42 },
                new ExpandCityTree { Id = 2, ItemName = TreeItemName, X = 44, Y = 44 }
            ]
        };

        var act = () => handler.HandlePacket(request, user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);

        var updatedPlayer = await Context.Set<Player>().FirstOrDefaultAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        updatedPlayer.Should().NotBeNull();
        updatedPlayer.Gold.Should().Be(150);
    }

    [Fact]
    public async Task ExpandCity_TierAboveTable_UsesLastRowAndSavesTier()
    {
        var user = Faker.Player();
        user.SetGold(20000);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "permits", amount: 3));
        IncrementExpansions(user, 10);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var response = await handler.HandlePacket(CreateRequest(ExpansionItemName), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedPlayer = await Context.Set<Player>().Include(x => x.Worlds).FirstAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        updatedPlayer.ExpansionsPurchased.Should().Be(11);
        updatedPlayer.GetWorldByType(WorldType.Main)!.LastExpansionTier.Should().Be(11);
        (await Context.Set<InventoryItem>().AnyAsync(i => i.Name == "permits", TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task ExpandCity_Downtown_UsesDowntownPermitsAndSavesTier()
    {
        var user = Faker.Player();
        user.AddWorld(Faker.World(type: WorldType.Downtown));
        user.SwitchWorld(WorldType.Downtown);
        user.SetGold(20000);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "permits", amount: 115));
        IncrementExpansions(user, 20);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var response = await handler.HandlePacket(CreateRequest(ExpansionItemName), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedPlayer = await Context.Set<Player>().Include(x => x.Worlds).Include(x => x.InventoryItems).FirstAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        // Downtown tier starts capped at expansionDeltaMax (10), row 10 of appraisal_downtown requires 110 permits
        updatedPlayer.CountInventoryItem("permits").Should().Be(5);
        updatedPlayer.ExpansionsPurchased.Should().Be(21);
        updatedPlayer.GetWorldByType(WorldType.Downtown)!.LastExpansionTier.Should().Be(10);
        updatedPlayer.GetWorldByType(WorldType.Main)!.LastExpansionTier.Should().Be(0);
    }

    [Fact]
    public async Task ExpandCity_Downtown_NotEnoughPermits_ThrowsForceReload()
    {
        var user = Faker.Player();
        user.AddWorld(Faker.World(type: WorldType.Downtown));
        user.SwitchWorld(WorldType.Downtown);
        user.SetGold(20000);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "permits", amount: 109));
        IncrementExpansions(user, 20);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var act = () => handler.HandlePacket(CreateRequest(ExpansionItemName), user.Id, TestContext.Current.CancellationToken);

        (await act.Should().ThrowAsync<DomainException>()).Which.Reason.Should().Be(GameErrorType.ForceReload);
    }

    [Fact]
    public async Task ExpandCity_FreeExpansion_SkipsPermitsAndCoins_ConsumesFreeExpansion()
    {
        var user = Faker.Player();
        user.SetGold(150);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "free_expansions", amount: 1));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var response = await handler.HandlePacket(CreateRequest(ExpansionItemName), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedPlayer = await Context.Set<Player>().FirstAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        updatedPlayer.Gold.Should().Be(150);
        updatedPlayer.ExpansionsPurchased.Should().Be(1);
        (await Context.Set<InventoryItem>().AnyAsync(i => i.Name == "free_expansions", TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task ExpandCity_PierExpansion_SkipsPermits()
    {
        var user = Faker.Player();
        user.SetGold(150);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "permits", amount: 1));
        IncrementExpansions(user, 2);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new ExpandCity(Context, NullLogger<ExpandCity>.Instance);
        var response = await handler.HandlePacket(CreateRequest("expand_12_12_special"), user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        var updatedPlayer = await Context.Set<Player>().Include(x => x.InventoryItems).FirstAsync(u => u.Id == user.Id, TestContext.Current.CancellationToken);

        updatedPlayer.CountInventoryItem("permits").Should().Be(1);
        updatedPlayer.Gold.Should().Be(50);
        updatedPlayer.ExpansionsPurchased.Should().Be(3);
    }

    private static ExpandCityRequest CreateRequest(string itemName)
    {
        return new ExpandCityRequest
        {
            ItemName = itemName,
            Coordinates = new ExpandCityCoordinates { X = 40, Y = 40 },
            Trees = []
        };
    }

    private static void IncrementExpansions(Player player, int count)
    {
        for (var i = 0; i < count; i++)
        {
            player.IncrementExpansionsPurchased();
        }
    }
}