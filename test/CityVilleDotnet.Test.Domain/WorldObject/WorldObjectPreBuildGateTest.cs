using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

// test_pre_build_building: pre_build gate (test_gate_material x2, grindable) + build gate (test_gate_material_coin x1, no viral)
[Collection("Domain")]
public class WorldObjectPreBuildGateTest
{
    [Fact]
    public void WorldObject_SetAsConstructionSite_TargetWithPreBuildGate_StartsAtPreGate()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_pre_build_building", className: BuildingClassType.Municipal);

        building.SetAsConstructionSite("construction_3x3_2stage", 2);

        building.CurrentState.Should().Be(ConstructionState.PreGate);
    }

    [Fact]
    public void WorldObject_SetAsConstructionSite_TargetWithoutPreBuildGate_StartsIdle()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_gated_building", className: BuildingClassType.Municipal);

        building.SetAsConstructionSite("construction_3x3_2stage", 2);

        building.CurrentState.Should().Be(ConstructionState.Idle);
    }

    [Fact]
    public void WorldObject_CompletePreGate_AtPreGate_ReturnsTrueAndSetsIdle()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_pre_build_building", className: BuildingClassType.Municipal);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);

        var completed = building.CompletePreGate();

        completed.Should().BeTrue();
        building.CurrentState.Should().Be(ConstructionState.Idle);
    }

    [Fact]
    public void WorldObject_CompletePreGate_NotAtPreGate_ReturnsFalseAndKeepsState()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_gated_building", className: BuildingClassType.Municipal);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);

        var completed = building.CompletePreGate();

        completed.Should().BeFalse();
        building.CurrentState.Should().Be(ConstructionState.Idle);
    }

    [Fact]
    public void WorldObject_ToDto_ConstructionSite_SendsBuildAndPreBuildGatesWithVirals()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_pre_build_building", className: BuildingClassType.Municipal);
        building.SetAsConstructionSite("construction_3x3_2stage", 2);

        var dto = building.ToDto();

        dto.CurrentState.Should().Be((int)ConstructionState.PreGate);
        dto.Gates.Select(x => x.Name).Should().BeEquivalentTo(["pre_build", "build"]);

        var preBuild = dto.Gates.Single(x => x.Name == "pre_build");
        preBuild.Keys.Should().ContainKey("test_gate_material").WhoseValue.Should().Be(2);
        preBuild.Virals.Should().ContainKey("test_gate_material").WhoseValue.Viral.Should().Be("grindable");

        var build = dto.Gates.Single(x => x.Name == "build");
        build.Keys.Should().ContainKey("test_gate_material_coin").WhoseValue.Should().Be(1);
        build.Virals.Should().BeEmpty();
    }

    [Fact]
    public void WorldObject_ToDto_NotAConstructionSite_SendsNoGates()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_pre_build_building", className: BuildingClassType.Municipal);

        var dto = building.ToDto();

        dto.Gates.Should().BeEmpty();
    }
}
