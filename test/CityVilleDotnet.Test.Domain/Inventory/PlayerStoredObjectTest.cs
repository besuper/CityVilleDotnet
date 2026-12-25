using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.InventoryItem;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Inventory;

[Collection("Domain")]
public class PlayerStoredObjectTest
{
    private const string Storage = "deco_2";
    private const string PlotName = "test_plot";

    private static CityVilleDotnet.Domain.Entities.InventoryItem AddStoredPlot(Faker faker, CityVilleDotnet.Domain.Entities.Player player, int id, int worldFlatId, int tempId = -1, string? contractName = null)
    {
        var plot = faker.WorldObject(itemName: PlotName, className: BuildingClassType.Plot, contractName: contractName, state: WorldObjectState.Planted, tempId: tempId, worldFlatId: worldFlatId);
        var item = faker.InventoryItem(itemName: PlotName, storageType: Storage, storedObject: plot);
        item.Id = id;
        player.InventoryItems.Add(item);

        return item;
    }

    [Fact]
    public void Player_AddItem_SameNameStoredObjects_KeepsOneLinePerObject()
    {
        var faker = new Faker();
        var player = faker.Player();
        var first = faker.WorldObject(itemName: PlotName, className: BuildingClassType.Plot);
        var second = faker.WorldObject(itemName: PlotName, className: BuildingClassType.Plot);

        player.AddItem(PlotName, 1, Storage, first);
        player.AddItem(PlotName, 1, Storage, second);

        var stored = player.InventoryItems.Where(x => x.StorageType == Storage).ToList();
        stored.Should().OnlyContain(x => x.Amount == 1);
        stored.Select(x => x.StoredObject).Should().Equal(first, second);
    }

    [Fact]
    public void Player_FindStoredItem_ObjectPlacedThisSession_MatchesTempId()
    {
        var faker = new Faker();
        var player = faker.Player();
        var expected = AddStoredPlot(faker, player, id: 1, worldFlatId: 10, tempId: 16777300);
        AddStoredPlot(faker, player, id: 2, worldFlatId: 11, tempId: 16777301);

        player.FindStoredItem(PlotName, 16777300).Should().BeSameAs(expected);
    }

    [Fact]
    public void Player_FindStoredItem_ObjectLoadedFromServer_MatchesWorldFlatId()
    {
        var faker = new Faker();
        var player = faker.Player();
        var expected = AddStoredPlot(faker, player, id: 1, worldFlatId: 10);
        AddStoredPlot(faker, player, id: 2, worldFlatId: 11);

        player.FindStoredItem(PlotName, 10).Should().BeSameAs(expected);
    }

    [Fact]
    public void Player_FindStoredItem_TempIdReusedByLaterSession_ReturnsLatest()
    {
        var faker = new Faker();
        var player = faker.Player();
        AddStoredPlot(faker, player, id: 1, worldFlatId: 10, tempId: 16777300);
        var expected = AddStoredPlot(faker, player, id: 2, worldFlatId: 11, tempId: 16777300);

        player.FindStoredItem(PlotName, 16777300).Should().BeSameAs(expected);
    }

    [Fact]
    public void Player_FindStoredItem_UnknownId_FallsBackOnName()
    {
        var faker = new Faker();
        var player = faker.Player();
        var expected = AddStoredPlot(faker, player, id: 1, worldFlatId: 10);

        player.FindStoredItem(PlotName, 999).Should().BeSameAs(expected);
    }

    [Fact]
    public void Player_RemoveStoredItem_MergedLine_KeepsItUntilTheLastOne()
    {
        var faker = new Faker();
        var player = faker.Player();
        var item = faker.InventoryItem(itemName: PlotName, amount: 2, storageType: Storage);
        player.InventoryItems.Add(item);

        player.RemoveStoredItem(item).Should().BeNull();
        item.Amount.Should().Be(1);
        player.InventoryItems.Should().Contain(item);

        player.RemoveStoredItem(item).Should().BeSameAs(item);
        player.InventoryItems.Should().NotContain(item);
    }

    [Fact]
    public void Player_ToStorageComponentDto_StoredPlots_SendsEachCrop()
    {
        var faker = new Faker();
        var player = faker.Player();
        AddStoredPlot(faker, player, id: 1, worldFlatId: 10, contractName: "test_crop_slow");
        AddStoredPlot(faker, player, id: 2, worldFlatId: 11, contractName: "test_greenhouse_contract");

        var storage = player.ToStorageComponentDto().Storage[Storage][Storage].Storage;

        storage[PlotName].Should().BeAssignableTo<IEnumerable<WorldObjectDto>>()
            .Which.Select(x => x.ContractName).Should().Equal("test_crop_slow", "test_greenhouse_contract");
    }
}
