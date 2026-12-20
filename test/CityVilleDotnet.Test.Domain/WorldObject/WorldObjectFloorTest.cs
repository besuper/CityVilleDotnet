using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

[Collection("Domain")]
public class WorldObjectFloorTest
{
    // The database doesn't guarantee the order of the slots
    [Fact]
    public void WorldObject_GetLastFloorItem_UnorderedSlots_ReturnsHighestFloor()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_customres_2", className: BuildingClassType.CustomResidence);
        residence.FillSlot(1, "test_customres_good_floor2", 5);
        residence.FillSlot(0, "test_customres_best_floor1", 5);

        residence.GetLastFloorItem().Name.Should().Be("test_customres_good_floor2");
    }

    [Fact]
    public void WorldObject_GetLastFloorItem_NoFloor_ThrowsException()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.CustomResidence);

        var act = () => residence.GetLastFloorItem();

        act.Should().Throw<Exception>().WithMessage("No floor on object*");
    }

    [Fact]
    public void WorldObject_GetPopulationYields_CustomResidence_AddsFloorPopulations()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.CustomResidence);
        residence.FillSlot(0, "test_customres_good_floor1", 5);

        var (population, yield) = residence.GetPopulationYields().Single();

        population.Minimum.Should().Be(500);
        population.Maximum.Should().Be(920);
        yield.Should().Be(500);
    }

    [Fact]
    public void WorldObject_GetPopulationYields_NotCustomResidence_IgnoresSlots()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.Residence);
        residence.FillSlot(0, "test_customres_good_floor1", 5);

        residence.GetPopulationYields().Single().Yield.Should().Be(100);
    }

    [Fact]
    public void WorldObject_AddBonusPopulation_CustomResidence_FloorsIncreaseCapacity()
    {
        var faker = new Faker();
        var residence = faker.WorldObject(itemName: "test_customres_1", className: BuildingClassType.CustomResidence);
        residence.FillSlot(0, "test_customres_good_floor1", 5);

        var applied = residence.AddBonusPopulation(1000);

        applied.Should().Be(420);
        residence.GetPopulationYields().Single().Yield.Should().Be(920);
    }
}
