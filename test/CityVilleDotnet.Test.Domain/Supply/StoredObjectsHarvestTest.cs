using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using WorldEntity = CityVilleDotnet.Domain.Entities.World;
using WorldObjectEntity = CityVilleDotnet.Domain.Entities.WorldObject;

namespace CityVilleDotnet.Test.Domain.Supply;

// See test_harvest_* in TestData/gameSettings.xml
// test_harvest_hood: 1 harvest energy, 1 energy discount with 2 residences, +50% coins - test_harvest_house: 2 harvest energy, 100 coins
[Collection("Domain")]
public class StoredObjectsHarvestTest
{
    private static GameItem Item(string name)
    {
        return GameSettingsManager.Instance.GetItem(name)!;
    }

    private static (WorldEntity World, WorldObjectEntity Hood, List<WorldObjectEntity> Houses) Setup(Faker faker, int houseCount)
    {
        var hood = faker.WorldObject(itemName: "test_harvest_hood", className: BuildingClassType.Neighborhood, worldFlatId: 1);
        var houses = Enumerable.Range(0, houseCount).Select(i => faker.WorldObject(itemName: "test_harvest_house", worldFlatId: 10 + i)).ToList();
        var world = faker.World(objects: [hood, .. houses]);

        foreach (var house in houses)
        {
            world.StoreObject(hood, Item("test_harvest_hood"), house);
        }

        return (world, hood, houses);
    }

    [Fact]
    public void WorldObject_GetStoredObjectsHarvestEnergyCost_Neighborhood_AddsResidencesCost()
    {
        var faker = new Faker();
        var (world, hood, _) = Setup(faker, 1);

        hood.GetStoredObjectsHarvestEnergyCost(Item("test_harvest_hood"), world.Objects).Should().Be(1 + 2);
    }

    [Fact]
    public void WorldObject_GetStoredObjectsHarvestEnergyCost_FilledSlots_AppliesDiscount()
    {
        var faker = new Faker();
        var (world, hood, _) = Setup(faker, 2);

        hood.GetStoredObjectsHarvestEnergyCost(Item("test_harvest_hood"), world.Objects).Should().Be(1 + 2 + 2 - 1);
    }

    [Fact]
    public void WorldObject_GetStoredObjectsHarvestEnergyCost_SuperNeighborhood_TakesTwoThirdsOfResidencesCost()
    {
        var faker = new Faker();
        var (world, hood, _) = Setup(faker, 2);
        var superHood = faker.WorldObject(itemName: "test_storage_superhood", className: BuildingClassType.SuperNeighborhood, worldFlatId: 2);
        world.Objects.Add(superHood);
        world.StoreObject(superHood, Item("test_storage_superhood"), hood);

        superHood.GetStoredObjectsHarvestEnergyCost(Item("test_storage_superhood"), world.Objects).Should().Be((2 + 2) * 2 / 3);
    }

    [Fact]
    public void WorldObject_GetHarvestedStoredObjects_SuperNeighborhood_ReturnsResidencesOfItsNeighborhoods()
    {
        var faker = new Faker();
        var (world, hood, houses) = Setup(faker, 2);
        var superHood = faker.WorldObject(itemName: "test_storage_superhood", className: BuildingClassType.SuperNeighborhood, worldFlatId: 2);
        world.Objects.Add(superHood);
        world.StoreObject(superHood, Item("test_storage_superhood"), hood);

        superHood.GetHarvestedStoredObjects(world.Objects).Should().Equal(houses);
    }

    [Fact]
    public void Player_CollectStoredObjectsRewards_Neighborhood_PaysEachResidenceWithBonus()
    {
        var faker = new Faker();
        var (world, hood, _) = Setup(faker, 2);
        var player = faker.Player(world: world);
        var goldBefore = player.Gold;

        player.CollectStoredObjectsRewards(Item("test_harvest_hood"), hood.GetHarvestedStoredObjects(world.Objects));

        player.Gold.Should().Be(goldBefore + 2 * 150);
    }

    [Fact]
    public void Player_CollectStoredObjectsRewards_CountSelf_AlsoPaysTheContainer()
    {
        var faker = new Faker();
        var house = faker.WorldObject(itemName: "test_harvest_house");
        var player = faker.Player(world: faker.World(objects: [house]));
        var goldBefore = player.Gold;

        player.CollectStoredObjectsRewards(Item("test_harvest_center"), [house]);

        player.Gold.Should().Be(goldBefore + 100 + 7);
    }
}
