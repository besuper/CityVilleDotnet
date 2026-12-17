using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Domain.GameEntities;
using CityVilleDotnet.Factory.WorldObject;

namespace CityVilleDotnet.Test.Domain.WorldObject;

// See test_party and test_gondola_station in TestData/gameSettings.xml
[Collection("Domain")]
public class WorldObjectStaticStateDtoTest
{
    [Fact]
    public void WorldObject_OpenBusiness_GondolaStation_Opens()
    {
        var faker = new Faker();
        var station = faker.WorldObject(itemName: "test_gondola_station", className: BuildingClassType.GondolaStation);

        station.OpenBusiness(1);

        station.State.Should().Be(WorldObjectState.Open);
    }

    [Fact]
    public void WorldObject_ToDto_OpenParty_SendsStaticStateAndCustomers()
    {
        var faker = new Faker();
        var party = faker.WorldObject(itemName: "test_party", className: BuildingClassType.Party);
        party.SetMechanicPack("test_party_biz");
        party.OpenBusiness(1);
        party.UpdateVisits(3);

        var dto = party.ToDto();

        dto.State.Should().Be("static");
        var harvestState = dto.MechanicData["harvestState"].Should().BeOfType<CustomerHarvestStateDto>().Subject;
        harvestState.Customers.Should().Be(3);
        harvestState.CustomersReq.Should().Be(40);
    }

    [Fact]
    public void WorldObject_ToDto_OpenGondolaStation_SendsStaticStateAndCommodityAsCustomersReq()
    {
        var faker = new Faker();
        var station = faker.WorldObject(itemName: "test_gondola_station", className: BuildingClassType.GondolaStation);
        station.OpenBusiness(1);
        station.UpdateVisits(5);

        var dto = station.ToDto();

        dto.State.Should().Be("static");
        var harvestState = dto.MechanicData["harvestState"].Should().BeOfType<CustomerHarvestStateDto>().Subject;
        harvestState.Customers.Should().Be(5);
        harvestState.CustomersReq.Should().Be(80);
    }

    [Fact]
    public void WorldObject_ToDto_ClosedGondolaStation_SendsNoHarvestState()
    {
        var faker = new Faker();
        var station = faker.WorldObject(itemName: "test_gondola_station", className: BuildingClassType.GondolaStation);

        var dto = station.ToDto();

        dto.MechanicData["harvestState"].Should().BeNull();
    }

    [Fact]
    public void WorldObject_ToDto_OpenBusiness_SendsItsState()
    {
        var faker = new Faker();
        var business = faker.WorldObject(itemName: "test_mall_shop_a", className: BuildingClassType.Business, state: WorldObjectState.Open);

        var dto = business.ToDto();

        dto.State.Should().Be("open");
    }
}
