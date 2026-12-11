using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;

namespace CityVilleDotnet.Test.Domain.Hotel;

public class HotelGuestTest
{
    [Fact]
    public void HotelGuest_RequestVip_NotRequested_SetsRequested()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();

        guest.RequestVip();

        guest.VipStatus.Should().Be(HotelVipStatus.Requested);
    }

    [Fact]
    public void HotelGuest_RequestVip_AlreadyRequested_ThrowsException()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();
        guest.RequestVip();

        var act = () => guest.RequestVip();

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void HotelGuest_GrantVip_NotRequested_SetsGranted()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();

        guest.GrantVip();

        guest.VipStatus.Should().Be(HotelVipStatus.Granted);
    }

    [Fact]
    public void HotelGuest_GrantVip_AlreadyAccepted_KeepsAccepted()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();
        guest.GrantVip();
        guest.AcceptVip();

        guest.GrantVip();

        guest.VipStatus.Should().Be(HotelVipStatus.Accepted);
    }

    [Fact]
    public void HotelGuest_AcceptVip_Granted_SetsAccepted()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();
        guest.RequestVip();
        guest.GrantVip();

        guest.AcceptVip();

        guest.VipStatus.Should().Be(HotelVipStatus.Accepted);
    }

    [Fact]
    public void HotelGuest_AcceptVip_NotGranted_ThrowsException()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();
        guest.RequestVip();

        var act = () => guest.AcceptVip();

        act.Should().Throw<DomainException>();
        guest.VipStatus.Should().Be(HotelVipStatus.Requested);
    }

    [Fact]
    public void HotelGuest_MoveToFloor_SetsFloorAndGift()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest(floor: 1);

        guest.MoveToFloor(2, 4);

        guest.Floor.Should().Be(2);
        guest.GotGift.Should().Be(4);
    }

    [Fact]
    public void HotelGuest_SetMessage_ReplacesMessageAndUgcId()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest(ugcId: 1, message: faker.Random.String2(32));
        var message = faker.Random.String2(256);

        guest.SetMessage(5, message);

        guest.UgcId.Should().Be(5);
        guest.Message.Should().Be(message);
    }

    [Fact]
    public void HotelGuest_Report_SameReporterTwice_KeepsOneReport()
    {
        var faker = new Faker();
        var guest = faker.HotelGuest();

        guest.Report(10);
        guest.Report(10);
        guest.Report(11);

        guest.Reported.Should().Equal(10, 11);
    }
}
