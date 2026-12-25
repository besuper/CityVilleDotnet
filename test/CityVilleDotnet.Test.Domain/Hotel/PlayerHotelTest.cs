using AwesomeAssertions;
using Bogus;
using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.Enums;
using CityVilleDotnet.Factory.HotelGuest;
using CityVilleDotnet.Factory.Player;
using CityVilleDotnet.Factory.World;
using CityVilleDotnet.Factory.WorldObject;
using WorldObjectEntity = CityVilleDotnet.Domain.Entities.WorldObject;

namespace CityVilleDotnet.Test.Domain.Hotel;

// test_hotel: 100 customers, guestFillCost 10, HotelGuestAmount 4, 3 rooms per floor
// floor 0 (VIP): 20 cash, bonus 30 - floor 1 (default, free): bonus 10 - floor 2: 500 coins, bonus 20
[Collection("Domain")]
public class PlayerHotelTest
{
    private const int HotelId = 42;
    private const int OwnerSnuid = 1;
    private const int VisitorSnuid = 2;
    private static readonly DateTime Now = new(2026, 1, 15, 12, 0, 0, DateTimeKind.Utc);

    private static (Player Owner, Player Visitor, WorldObjectEntity Hotel) Setup(Faker faker, WorldObjectState state = WorldObjectState.Open)
    {
        var hotel = faker.WorldObject(itemName: "test_hotel", className: BuildingClassType.Hotel, state: state, worldFlatId: HotelId);
        var owner = faker.Player(world: faker.World(objects: [hotel]));
        owner.Snuid = OwnerSnuid;
        var visitor = faker.Player();
        visitor.Snuid = VisitorSnuid;

        return (owner, visitor, hotel);
    }

    private static HotelGuest CheckedInVisitor(Faker faker, Player owner, int floor = 1, WorldType world = WorldType.Main)
    {
        var guest = faker.HotelGuest(hotelId: HotelId, guestSnuid: VisitorSnuid, floor: floor, world: world);
        owner.HotelGuests.Add(guest);

        return guest;
    }

    private static int CustomerSource(WorldObjectEntity hotel, string source)
    {
        return hotel.CustomerSources.Single(x => x.Source == source).Count;
    }

    [Fact]
    public void Player_CheckInHotelGuest_OpenHotel_AddsGuestOnDefaultFloorWithItsBonus()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);

        owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        var guest = owner.HotelGuests.Should().ContainSingle().Subject;
        guest.HotelId.Should().Be(HotelId);
        guest.GuestSnuid.Should().Be(VisitorSnuid);
        guest.World.Should().Be(WorldType.Main);
        guest.Floor.Should().Be(1);
        guest.UgcId.Should().Be(-1);
        guest.Message.Should().BeNull();
        hotel.Visits.Should().Be(10);
        CustomerSource(hotel, "friend").Should().Be(10);
    }

    [Fact]
    public void Player_CheckInHotelGuest_WithMessage_GivesNextUgcId()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        owner.HotelGuests.Add(faker.HotelGuest(hotelId: HotelId, ugcId: 4, message: faker.Random.String2(32)));
        var message = faker.Random.String2(140);

        owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, message);

        var guest = owner.HotelGuests.Single(x => x.GuestSnuid == VisitorSnuid);
        guest.UgcId.Should().Be(5);
        guest.Message.Should().Be(message);
    }

    [Fact]
    public void Player_CheckInHotelGuest_ClosedHotel_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker, WorldObjectState.Closed);

        var act = () => owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        act.Should().Throw<DomainException>();
        owner.HotelGuests.Should().BeEmpty();
    }

    [Theory]
    [InlineData("test_hotel", BuildingClassType.Hotel, WorldObjectState.ClosedHarvestable, false)]
    [InlineData("test_social_business", BuildingClassType.SocialBusiness, WorldObjectState.ClosedHarvestable, true)]
    [InlineData("test_social_business", BuildingClassType.SocialBusiness, WorldObjectState.Open, true)]
    [InlineData("test_social_business", BuildingClassType.SocialBusiness, WorldObjectState.Closed, false)]
    public void Player_CheckInHotelGuest_BuildingState_OnlyHarvestReadySocialBusinessStaysOpen(string itemName, BuildingClassType className, WorldObjectState state, bool accepted)
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: itemName, className: className, state: state, worldFlatId: HotelId);
        var owner = faker.Player(world: faker.World(objects: [building]));

        var act = () => owner.CheckInHotelGuest(WorldType.Main, building, VisitorSnuid, null);

        if (accepted)
        {
            act.Should().NotThrow();
        }
        else
        {
            act.Should().Throw<DomainException>();
        }

        owner.HotelGuests.Should().HaveCount(accepted ? 1 : 0);
    }

    [Fact]
    public void Player_CheckInHotelGuest_AlreadyCheckedIn_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        CheckedInVisitor(faker, owner, floor: 2);

        var act = () => owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_CheckInHotelGuest_DefaultFloorFull_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        owner.HotelGuests.AddRange(Enumerable.Range(0, 3).Select(_ => faker.HotelGuest(hotelId: HotelId, floor: 1)));

        var act = () => owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_CheckInHotelGuest_HotelGuestAmountReached_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        owner.HotelGuests.AddRange(Enumerable.Range(0, 2).Select(_ => faker.HotelGuest(hotelId: HotelId, floor: 1)));
        owner.HotelGuests.AddRange(Enumerable.Range(0, 2).Select(_ => faker.HotelGuest(hotelId: HotelId, floor: 2)));

        var act = () => owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_CheckInHotelGuest_SameHotelIdInOtherWorld_IgnoresItsGuests()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        owner.HotelGuests.AddRange(Enumerable.Range(0, 3).Select(_ => faker.HotelGuest(hotelId: HotelId, floor: 1, world: WorldType.Downtown)));
        CheckedInVisitor(faker, owner, world: WorldType.Downtown);

        owner.CheckInHotelGuest(WorldType.Main, hotel, VisitorSnuid, null);

        owner.HotelGuests.Should().ContainSingle(x => x.World == WorldType.Main && x.GuestSnuid == VisitorSnuid);
    }

    [Fact]
    public void Player_UpgradeHotelStay_PaidFloor_PaysCoinsAndAddsBonusDifference()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        visitor.SetGold(1000);

        visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 2, 3);

        visitor.Gold.Should().Be(500);
        guest.Floor.Should().Be(2);
        guest.GotGift.Should().Be(3);
        hotel.Visits.Should().Be(10);
        CustomerSource(hotel, "friend").Should().Be(10);
    }

    [Fact]
    public void Player_UpgradeHotelStay_NotEnoughCoins_ThrowsAndKeepsFloor()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        visitor.SetGold(499);

        var act = () => visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 2, 0);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        guest.Floor.Should().Be(1);
        visitor.Gold.Should().Be(499);
    }

    [Fact]
    public void Player_UpgradeHotelStay_VipFloorNotAccepted_PaysCash()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        CheckedInVisitor(faker, owner);
        visitor.SetCash(50);

        visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 0, 0);

        visitor.Cash.Should().Be(30);
    }

    [Fact]
    public void Player_UpgradeHotelStay_VipFloorAccepted_IsFree()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        guest.GrantVip();
        guest.AcceptVip();
        visitor.SetCash(0);

        visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 0, 0);

        visitor.Cash.Should().Be(0);
        guest.Floor.Should().Be(0);
        hotel.Visits.Should().Be(20);
    }

    [Fact]
    public void Player_UpgradeHotelStay_FloorAboveMaxFloors_ThrowsException()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        CheckedInVisitor(faker, owner);

        var act = () => visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 3, 0);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidData);
    }

    [Fact]
    public void Player_UpgradeHotelStay_NotCheckedIn_ThrowsException()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        visitor.SetGold(1000);

        var act = () => visitor.UpgradeHotelStay(owner, WorldType.Main, hotel, 2, 0);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        visitor.Gold.Should().Be(1000);
    }

    [Fact]
    public void Player_RequestHotelVip_CheckedIn_SetsRequestedAndPostsOnTheWall()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner, world: WorldType.Downtown);

        visitor.RequestHotelVip(owner, WorldType.Downtown, hotel, Now);

        guest.VipStatus.Should().Be(HotelVipStatus.Requested);
        var post = visitor.SocialPosts.Should().ContainSingle().Subject;
        post.Type.Should().Be(SocialPostType.HotelVip);
        post.TargetPlayer.Should().Be(owner);
        post.TargetObjectId.Should().Be(HotelId);
        post.TargetWorld.Should().Be(WorldType.Downtown);
    }

    [Fact]
    public void Player_RequestHotelVip_CheckInNotReceivedYet_StillPostsOnTheWall()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);

        visitor.RequestHotelVip(owner, WorldType.Main, hotel, Now);

        visitor.SocialPosts.Should().ContainSingle().Which.Type.Should().Be(SocialPostType.HotelVip);
    }

    [Fact]
    public void Player_RequestHotelVip_AlreadyRequested_ThrowsWithoutPost()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        CheckedInVisitor(faker, owner).RequestVip();

        var act = () => visitor.RequestHotelVip(owner, WorldType.Main, hotel, Now);

        act.Should().Throw<DomainException>();
        visitor.SocialPosts.Should().BeEmpty();
    }

    [Fact]
    public void SocialPost_Help_HotelVipRequestedBeforeCheckIn_GrantsCheckedInGuest()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        visitor.RequestHotelVip(owner, WorldType.Main, hotel, Now);
        var guest = CheckedInVisitor(faker, owner);

        visitor.SocialPosts[0].Help(owner, Now.AddHours(1));

        guest.VipStatus.Should().Be(HotelVipStatus.Granted);
    }

    [Fact]
    public void SocialPost_Help_HotelVipByOwner_GrantsVip()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        visitor.RequestHotelVip(owner, WorldType.Main, hotel, Now);

        var rewards = visitor.SocialPosts[0].Help(owner, Now.AddHours(1));

        rewards.Should().BeEmpty();
        guest.VipStatus.Should().Be(HotelVipStatus.Granted);
    }

    [Fact]
    public void SocialPost_Help_HotelVipByAnotherPlayer_ThrowsException()
    {
        var faker = new Faker();
        var (owner, visitor, hotel) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        visitor.RequestHotelVip(owner, WorldType.Main, hotel, Now);

        var act = () => visitor.SocialPosts[0].Help(faker.Player(), Now.AddHours(1));

        act.Should().Throw<DomainException>();
        guest.VipStatus.Should().Be(HotelVipStatus.Requested);
    }

    [Fact]
    public void Player_GrantHotelVip_GuestInOtherWorld_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, _) = Setup(faker);
        CheckedInVisitor(faker, owner);

        var act = () => owner.GrantHotelVip(WorldType.Downtown, HotelId, VisitorSnuid);

        act.Should().Throw<DomainException>();
    }

    [Fact]
    public void Player_AcceptHotelVip_Granted_SetsAccepted()
    {
        var faker = new Faker();
        var (owner, visitor, _) = Setup(faker);
        var guest = CheckedInVisitor(faker, owner);
        owner.GrantHotelVip(WorldType.Main, HotelId, VisitorSnuid);

        visitor.AcceptHotelVip(owner, WorldType.Main, HotelId);

        guest.VipStatus.Should().Be(HotelVipStatus.Accepted);
    }

    [Fact]
    public void Player_BuyHotelGuests_MissingGuests_FillsHotelAndPaysProportionalCash()
    {
        // ceil(60 missing * 10 guestFillCost / 100 customers) = 6 cash
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        hotel.UpdateVisits(40);
        owner.SetCash(10);

        owner.BuyHotelGuests(hotel);

        owner.Cash.Should().Be(4);
        hotel.Visits.Should().Be(100);
        hotel.State.Should().Be(WorldObjectState.ClosedHarvestable);
        CustomerSource(hotel, "purchased").Should().Be(60);
    }

    [Fact]
    public void Player_BuyHotelGuests_CashEqualToCost_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        hotel.UpdateVisits(40);
        owner.SetCash(6);

        var act = () => owner.BuyHotelGuests(hotel);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.NotEnoughMoney);
        hotel.Visits.Should().Be(40);
    }

    [Fact]
    public void Player_BuyHotelGuests_ClosedHotel_ThrowsException()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker, WorldObjectState.Closed);
        owner.SetCash(100);

        var act = () => owner.BuyHotelGuests(hotel);

        act.Should().Throw<DomainException>().Which.Reason.Should().Be(GameErrorType.InvalidState);
        owner.Cash.Should().Be(100);
    }

    [Fact]
    public void Player_CheckOutHotel_RemovesOnlyThisHotelGuestsAndClearsSources()
    {
        var faker = new Faker();
        var (owner, _, hotel) = Setup(faker);
        owner.HotelGuests.AddRange(Enumerable.Range(0, 2).Select(_ => faker.HotelGuest(hotelId: HotelId)));
        var otherHotelGuest = faker.HotelGuest(hotelId: HotelId + 1);
        var otherWorldGuest = faker.HotelGuest(hotelId: HotelId, world: WorldType.Downtown);
        owner.HotelGuests.AddRange([otherHotelGuest, otherWorldGuest]);
        hotel.AddCustomerSource("friend", 10);

        owner.CheckOutHotel(WorldType.Main, hotel);

        owner.HotelGuests.Should().BeEquivalentTo([otherHotelGuest, otherWorldGuest]);
        hotel.CustomerSources.Should().BeEmpty();
    }

    [Fact]
    public void Player_GetNextUgcObjId_NoMessage_ReturnsZero()
    {
        var faker = new Faker();
        var (owner, _, _) = Setup(faker);
        owner.HotelGuests.Add(faker.HotelGuest());

        owner.GetNextUgcObjId().Should().Be(0);
    }

    [Fact]
    public void Player_GetNextUgcObjId_WithMessages_ReturnsHighestPlusOne()
    {
        var faker = new Faker();
        var (owner, _, _) = Setup(faker);
        owner.HotelGuests.AddRange([faker.HotelGuest(ugcId: 7, message: "a"), faker.HotelGuest(ugcId: 2, message: "b"), faker.HotelGuest()]);

        owner.GetNextUgcObjId().Should().Be(8);
    }

    // test_social_business: harvest bonus 20% on floor 0, 10% on floor 1, 15% on floor 2
    [Fact]
    public void Player_GetGuestsHarvestMultiplier_SumsOnlyThisBuildingGuestsByFloor()
    {
        var faker = new Faker();
        var building = faker.WorldObject(itemName: "test_social_business", className: BuildingClassType.SocialBusiness, worldFlatId: HotelId);
        var owner = faker.Player(world: faker.World(objects: [building]));
        var item = GameSettingsManager.Instance.GetItem("test_social_business")!;
        owner.HotelGuests.AddRange([faker.HotelGuest(hotelId: HotelId + 1), faker.HotelGuest(hotelId: HotelId, world: WorldType.Downtown)]);

        owner.GetGuestsHarvestMultiplier(WorldType.Main, building, item).Should().Be(1);

        owner.HotelGuests.AddRange([faker.HotelGuest(hotelId: HotelId, floor: 0), faker.HotelGuest(hotelId: HotelId, floor: 1), faker.HotelGuest(hotelId: HotelId, floor: 1), faker.HotelGuest(hotelId: HotelId, floor: 2)]);

        owner.GetGuestsHarvestMultiplier(WorldType.Main, building, item).Should().BeApproximately(1.55, 0.0001);
    }
}
