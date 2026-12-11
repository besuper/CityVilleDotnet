using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.Hotel;

// TestData farming: NPCMultipliers_residence_hotel=3, NPCMultipliers_harvest_ship_any=2, others default to 1
[Collection("Domain")]
public class WorldObjectHotelTest
{
    [Fact]
    public void WorldObject_IsHotel_HotelClass_ReturnsTrue()
    {
        var faker = new Faker();

        faker.WorldObject(className: BuildingClassType.Hotel).IsHotel().Should().BeTrue();
        faker.WorldObject(className: BuildingClassType.Business).IsHotel().Should().BeFalse();
    }

    [Fact]
    public void WorldObject_AddCustomerSource_SameSourceTwice_SumsCounts()
    {
        var faker = new Faker();
        var hotel = faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel);

        hotel.AddCustomerSource("friend", 10);
        hotel.AddCustomerSource("friend", 5);
        hotel.AddCustomerSource("purchased", 3);

        hotel.CustomerSources.Should().HaveCount(2);
        hotel.CustomerSources.Single(x => x.Source == "friend").Count.Should().Be(15);
    }

    [Fact]
    public void WorldObject_TrackCustomerSources_TrackingHotel_AppliesNpcMultipliers()
    {
        var faker = new Faker();
        var hotel = faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel);

        hotel.TrackCustomerSources(new Dictionary<string, int> { ["residence"] = 2, ["harvest_ship"] = 3, ["business"] = 4 });

        hotel.CustomerSources.ToDictionary(x => x.Source, x => x.Count).Should().BeEquivalentTo(new Dictionary<string, int>
        {
            ["residence"] = 6,
            ["harvest_ship"] = 6,
            ["business"] = 4
        });
    }

    [Fact]
    public void WorldObject_TrackCustomerSources_ItemWithoutTracking_DoesNothing()
    {
        var faker = new Faker();
        var hotel = faker.WorldObject(itemName: "test_resort_hotel", className: BuildingClassType.Hotel);

        hotel.TrackCustomerSources(new Dictionary<string, int> { ["residence"] = 2 });

        hotel.CustomerSources.Should().BeEmpty();
    }

    [Fact]
    public void FarmingSettings_GetNpcMultiplier_TakesHighestMatchingAttribute()
    {
        var farming = GameSettingsManager.Instance.GetSettings();

        farming.GetNpcMultiplier("residence", "hotel").Should().Be(3);
        farming.GetNpcMultiplier("harvest_ship", "hotel").Should().Be(2);
        farming.GetNpcMultiplier("business", "hotel").Should().Be(1);
    }

    [Fact]
    public void WorldObject_ToDto_OpenHotelWithSources_SendsCustomerSources()
    {
        var faker = new Faker();
        var hotel = faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open);
        hotel.AddCustomerSource("friend", 10);

        var harvestState = hotel.ToDto().MechanicData["harvestState"].Should().BeOfType<CustomerHarvestStateDto>().Subject;

        harvestState.CustomersReq.Should().Be(100);
        harvestState.CustomerSources.Should().BeEquivalentTo(new Dictionary<string, int> { ["friend"] = 10 });
    }

    [Fact]
    public void WorldObject_ToDto_OpenHotelWithoutSources_SendsNoCustomerSources()
    {
        var faker = new Faker();
        var hotel = faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: WorldObjectState.Open);

        var harvestState = hotel.ToDto().MechanicData["harvestState"].Should().BeOfType<CustomerHarvestStateDto>().Subject;

        harvestState.CustomerSources.Should().BeNull();
    }
}
