using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;

namespace CityVilleDotnet.Test.Domain.Inventory;

[Collection("Domain")]
public class PlayerFindStoredItemTest
{
    [Fact]
    public void Player_FindStoredItem_ExactName_ReturnsIt()
    {
        var faker = new Faker();
        var player = faker.Player();
        var stored = faker.InventoryItem(itemName: "test_road-2", storageType: "deco_2");
        player.InventoryItems.Add(faker.InventoryItem(itemName: "road", storageType: "deco_2"));
        player.InventoryItems.Add(stored);

        player.FindStoredItem("test_road-2").Should().BeSameAs(stored);
    }

    [Fact]
    public void Player_FindStoredItem_ReshapedRoad_ReturnsStoredRoad()
    {
        var faker = new Faker();
        var player = faker.Player();
        var stored = faker.InventoryItem(itemName: "road", storageType: "deco_2");
        player.InventoryItems.Add(stored);

        player.FindStoredItem("test_road-2").Should().BeSameAs(stored);
    }

    [Fact]
    public void Player_FindStoredItem_RoadOnlyInInventory_ReturnsNull()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.InventoryItems.Add(faker.InventoryItem(itemName: "road"));

        player.FindStoredItem("test_road-2").Should().BeNull();
    }

    [Fact]
    public void Player_FindStoredItem_NotRoad_DoesNotReturnStoredRoad()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.InventoryItems.Add(faker.InventoryItem(itemName: "road", storageType: "deco_2"));

        player.FindStoredItem("test_bus_goods").Should().BeNull();
    }

    [Fact]
    public void Player_AddItem_ReshapedRoadInStorage_StacksOnStoredRoad()
    {
        var faker = new Faker();
        var player = faker.Player();
        player.AddItem("road", 15, "deco_2");

        player.AddItem("test_road-2", 2, "deco_2");

        player.InventoryItems.Should().ContainSingle(x => x.StorageType == "deco_2")
            .Which.Should().BeEquivalentTo(new { Name = "road", Amount = 17 });
    }
}
