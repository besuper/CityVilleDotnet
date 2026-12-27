using AwesomeAssertions;
using CityVilleDotnet.Api.Services.UserService;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.MapRect;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Factory.Traveler;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.UserService;

// See qm_test_consume_items in TestData/questSettings.xml
[Collection("Database")]
public class PingFeedQuestsTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    private const string QuestName = "qm_test_consume_items";

    [Fact]
    public async Task PingFeedQuests_ConsumeItemsAtInit_SavesProgressAndDeletesItems()
    {
        var user = Faker.Player();
        user.Quests.Add(Faker.Quest(name: QuestName, length: 2));
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "test_pamphlet", amount: 3));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new PingFeedQuests(Context);

        var response = await handler.HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == QuestName, TestContext.Current.CancellationToken);
        quest.QuestType.Should().Be(QuestType.Active);
        quest.Progress.Should().Equal(3, 0);

        var hasItem = await Context.Set<InventoryItem>().AnyAsync(x => x.Name == "test_pamphlet", TestContext.Current.CancellationToken);
        hasItem.Should().BeFalse();
    }

    [Fact]
    public async Task PingFeedQuests_ConsumeItemsAtInit_CompletesQuestWhenAllTasksDone()
    {
        var user = Faker.Player();
        var quest = Faker.Quest(name: QuestName, length: 2);
        quest.Progress[1] = 5;
        user.Quests.Add(quest);
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "test_pamphlet", amount: 2));
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "test_flyer", amount: 3));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new PingFeedQuests(Context);

        var response = await handler.HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var updatedQuest = await Context.Set<Quest>().FirstAsync(x => x.Name == QuestName, TestContext.Current.CancellationToken);
        updatedQuest.QuestType.Should().Be(QuestType.Completed);

        var player = await Context.Set<Player>()
            .Include(x => x.InventoryItems)
            .FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.InventoryItems.Should().NotContain(x => x.Name == "test_pamphlet" || x.Name == "test_flyer");
    }

    // qm_test_lakefront_canal: tuned gate of 6 materials at level 1, consumes them all and rewards test_canal_coupon
    [Fact]
    public async Task PingFeedQuests_ItemGateComplete_CompletesQuestConsumesItemsAndGivesCoupon()
    {
        var user = Faker.Player(world: Faker.World(objects: [Faker.WorldObject()]));
        user.Quests.Add(Faker.Quest(name: "qm_test_lakefront_canal", length: 1));
        user.InventoryItems.Add(Faker.InventoryItem(itemName: "test_gate_material", amount: 6));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new PingFeedQuests(Context);

        var response = await handler.HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>()
            .Include(x => x.Quests)
            .Include(x => x.InventoryItems)
            .Include(x => x.Coupons)
            .FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Quests.Should().ContainSingle(x => x.Name == "qm_test_lakefront_canal").Which.QuestType.Should().Be(QuestType.Completed);
        player.InventoryItems.Should().NotContain(x => x.Name == "test_gate_material");
        player.HasCoupon("test_canal_coupon").Should().BeTrue();
    }

    [Fact]
    public async Task PingFeedQuests_GetExpansionByCoord_SavesProgress()
    {
        var world = Faker.World(mapRects: [Faker.MapRect(x: 48, y: -84, width: 12, height: 12)], objects: [Faker.WorldObject()]);
        var user = Faker.Player(world: world);
        user.Quests.Add(Faker.Quest(name: "qm_test_lakefront_expansion", length: 2));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var handler = new PingFeedQuests(Context);

        var response = await handler.HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_lakefront_expansion", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(1, 0);
    }

    // qm_test_hotels: 2 businesses in the resort of an open hotel + an already shared check-in feed
    [Fact]
    public async Task PingFeedQuests_OpenHotelWithResortBusinesses_CompletesHotelQuest()
    {
        var world = Faker.World(objects:
        [
            Faker.WorldObject(itemName: "test_resort_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open, x: 0, y: 0, worldFlatId: 1),
            Faker.WorldObject(itemName: "test_resort_shop", className: BuildingClassType.Business, x: 4, y: 1, worldFlatId: 2),
            Faker.WorldObject(itemName: "test_resort_shop", className: BuildingClassType.Business, x: 2, y: 4, worldFlatId: 3)
        ]);
        var user = Faker.Player(world: world);
        var quest = Faker.Quest(name: "qm_test_hotels", length: 3);
        quest.Progress[2] = 1;
        user.Quests.Add(quest);

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var response = await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);

        Context.ChangeTracker.Clear();

        var updatedQuest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_hotels", TestContext.Current.CancellationToken);
        updatedQuest.QuestType.Should().Be(QuestType.Completed);
        updatedQuest.Progress.Should().Equal(2, 1, 1);
    }

    [Fact]
    public async Task PingFeedQuests_ClosedHotel_KeepsHotelQuestActive()
    {
        var world = Faker.World(objects:
        [
            Faker.WorldObject(itemName: "test_resort_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Closed, x: 0, y: 0, worldFlatId: 1),
            Faker.WorldObject(itemName: "test_resort_shop", className: BuildingClassType.Business, x: 4, y: 1, worldFlatId: 2)
        ]);
        var user = Faker.Player(world: world);
        user.Quests.Add(Faker.Quest(name: "qm_test_hotels", length: 3));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_hotels", TestContext.Current.CancellationToken);
        quest.QuestType.Should().Be(QuestType.Active);
        quest.Progress.Should().Equal(1, 0, 0);
    }

    // qm_test_player_state: countTicketObjectsByType, getFlag, testSeenFlag
    [Fact]
    public async Task PingFeedQuests_TicketsFlagsAndSeenFlags_CompletesPlayerStateQuest()
    {
        var user = Faker.Player(world: Faker.World(objects: [Faker.WorldObject(itemName: "test_filler")]));
        user.Quests.Add(Faker.Quest(name: "qm_test_player_state", length: 3));

        for (var i = 0; i < 4; i++)
        {
            user.AddItem("test_ticket_add");
        }

        user.SetFlag("test_quest_flag", 5);
        user.SetSeenFlag("test_quest_seen");

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_player_state", TestContext.Current.CancellationToken);
        quest.QuestType.Should().Be(QuestType.Completed);
        quest.Progress.Should().Equal(12, 5, 1);
    }

    [Fact]
    public async Task PingFeedQuests_GardenAndCrewGates_LoadsSlotsAndCrew()
    {
        var garden = Faker.WorldObject(itemName: "test_garden_rose", className: BuildingClassType.Garden, worldFlatId: 1);
        garden.FillSlot(0, "test_flower", 2);
        garden.FillSlot(1, "test_flower", 2);
        var hood = Faker.WorldObject(itemName: "test_crew_hood", className: BuildingClassType.Neighborhood, worldFlatId: 2);
        var broadway = Faker.WorldObject(itemName: "test_broadway", className: BuildingClassType.Municipal, worldFlatId: 3);

        for (var i = 0; i < 4; i++)
        {
            hood.AddCrewMember(null);
            broadway.AddCrewMember(null);
        }

        var user = Faker.Player(world: Faker.World(objects: [garden, hood, broadway]));
        user.AddItem("test_gate_material", 2);
        user.Quests.Add(Faker.Quest(name: "qm_test_garden", length: 2));
        user.Quests.Add(Faker.Quest(name: "qm_test_crew_gate", length: 1));
        user.Quests.Add(Faker.Quest(name: "qm_test_broadway", length: 1));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var player = await Context.Set<Player>().Include(x => x.Quests).FirstAsync(x => x.Id == user.Id, TestContext.Current.CancellationToken);
        player.Quests.Single(x => x.Name == "qm_test_garden").Progress.Should().Equal(2, 2);
        player.Quests.Single(x => x.Name == "qm_test_crew_gate").Progress.Should().Equal(1);
        player.Quests.Single(x => x.Name == "qm_test_broadway").Progress.Should().Equal(2);
    }

    [Fact]
    public async Task PingFeedQuests_DowntownAppraisal_IncludesSavedBonus()
    {
        var tower = Faker.WorldObject(itemName: "test_appraised_tower", className: BuildingClassType.Municipal);
        tower.AddBonusAppraisal(20, "test_appraisal");
        var user = Faker.Player(world: Faker.World(objects: [tower], type: WorldType.Downtown));
        user.SwitchWorld(WorldType.Downtown);
        user.Quests.Add(Faker.Quest(name: "qm_test_downtown_value", length: 1));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_downtown_value", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(120);
    }

    [Fact]
    public async Task PingFeedQuests_CountVacationFriendHelps_LoadsTravelers()
    {
        var plane = Faker.WorldObject(itemName: "test_vacation_plane", className: BuildingClassType.Airplane, contractName: "test_destination", state: WorldObjectState.Planted);
        plane.AddTraveler(Faker.Traveler());
        plane.AddTraveler(Faker.FriendTraveler());
        var user = Faker.Player(world: Faker.World(objects: [plane]));
        user.Quests.Add(Faker.Quest(name: "qm_test_vacation", length: 2));

        await Context.AddAsync(user, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        await new PingFeedQuests(Context).HandlePacket([], user.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_vacation", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(0, 2);
    }
}
