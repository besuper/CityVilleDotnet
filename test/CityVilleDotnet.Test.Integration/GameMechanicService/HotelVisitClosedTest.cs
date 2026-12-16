using AwesomeAssertions;
using CityVilleDotnet.Api.Services.GameMechanicService;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.Quest;
using CityVilleDotnet.Test.Integration.Fixtures;
using Microsoft.EntityFrameworkCore;

namespace CityVilleDotnet.Test.Integration.GameMechanicService;

[Collection("Database")]
public class HotelVisitClosedTest(DatabaseFixture fixture) : IntegrationTest(fixture)
{
    [Fact]
    public async Task HotelVisitClosed_GrantVip_GrantsGuestOfThisHotel()
    {
        var owner = Faker.Player();
        var guest = Faker.HotelGuest(hotelId: 42, guestSnuid: 100);
        owner.HotelGuests.Add(guest);

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new HotelVisitClosedRequest { ObjectId = 42, Action = new HotelVisitClosedActionRequest { Operation = "grantVIP", GuestId = 100 } };

        var response = await new HotelVisitClosed(Context).HandlePacket(request, owner.Id, TestContext.Current.CancellationToken);

        response["errorType"].Should().Be(0);
        guest.VipStatus.Should().Be(HotelVipStatus.Granted);
    }

    [Fact]
    public async Task HotelVisitClosed_GrantVip_UnknownGuest_Throws()
    {
        var owner = Faker.Player();
        owner.HotelGuests.Add(Faker.HotelGuest(hotelId: 42, guestSnuid: 100));

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);

        var request = new HotelVisitClosedRequest { ObjectId = 43, Action = new HotelVisitClosedActionRequest { Operation = "grantVIP", GuestId = 100 } };

        var act = () => new HotelVisitClosed(Context).HandlePacket(request, owner.Id, TestContext.Current.CancellationToken);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task HotelVisitClosed_GrantVip_ProgressesOwnerQuest()
    {
        var owner = Faker.Player();
        owner.HotelGuests.Add(Faker.HotelGuest(hotelId: 42, guestSnuid: 100));
        owner.Quests.Add(Faker.Quest(name: "qm_test_single_events", length: 5));

        await Context.AddAsync(owner, TestContext.Current.CancellationToken);
        await Context.SaveChangesAsync(TestContext.Current.CancellationToken);
        Context.ChangeTracker.Clear();

        var request = new HotelVisitClosedRequest { ObjectId = 42, Action = new HotelVisitClosedActionRequest { Operation = "grantVIP", GuestId = 100 } };

        await new HotelVisitClosed(Context).HandlePacket(request, owner.Id, TestContext.Current.CancellationToken);

        Context.ChangeTracker.Clear();

        var quest = await Context.Set<Quest>().FirstAsync(x => x.Name == "qm_test_single_events", TestContext.Current.CancellationToken);
        quest.Progress.Should().Equal(0, 0, 0, 1, 0);
    }
}
