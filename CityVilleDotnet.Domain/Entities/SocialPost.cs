using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;
using CityVilleDotnet.Common.Utils;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.Entities;

public class SocialPost
{
    public int Id { get; }
    public Player? Player { get; private set; }
    public Player? TargetPlayer { get; private set; }
    public SocialPostType Type { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string Data { get; private set; } = string.Empty;
    public string? UserMessage { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime ExpiresAt { get; private set; }
    public int MaxHelpers { get; private set; }
    public int? TargetObjectId { get; private set; }
    public string? TargetObjectName { get; private set; }
    public string? TargetItemName { get; private set; }
    public WorldType? TargetWorld { get; private set; }
    public List<SocialPostHelper> Helpers { get; private set; } = [];

    public SocialPost() {}

    public SocialPost(Player author, SocialPostType type, string key, string data, string? userMessage, Player? targetPlayer, int targetObjectId, string? targetObjectName, string? targetItemName, DateTime now)
    {
        Player = author;
        Type = type;
        Key = key;
        Data = data;
        UserMessage = userMessage?[..Math.Min(userMessage.Length, 256)];
        TargetPlayer = targetPlayer;
        CreatedAt = now;

        // the client sends targetObjectId = 0 when the post is not about a building
        if (targetObjectId > 0)
        {
            TargetObjectId = targetObjectId;
            TargetObjectName = targetObjectName;
            TargetItemName = targetItemName;
            TargetWorld = author.LastPlayedWorldType;
        }

        if (type != SocialPostType.Feed)
        {
            ExpiresAt = now.Add(TimeSpan.FromDays(7));
            MaxHelpers = 1;
            return;
        }

        var reward = GameSettingsManager.Instance.GetViral(key)?.Reward;

        if (reward?.Handler == "train.php")
        {
            TargetWorld = author.LastPlayedWorldType;
        }

        ExpiresAt = reward?.ExpirationTime is { } hours ? now.AddHours(hours) : now.Add(TimeSpan.FromHours(48));
        MaxHelpers = reward?.MaxHelpers ?? 0;
    }

    public static SocialPost CreateCrewRequest(Player author, WorldObject building, int freeSlots, DateTime now)
    {
        return new SocialPost(author, SocialPostType.Crew, building.GetItemName(), "{}", null, null, building.WorldFlatId, building.GetItemName(), null, now)
        {
            MaxHelpers = freeSlots
        };
    }

    public static SocialPost CreateHotelVipRequest(Player guest, Player owner, WorldType world, WorldObject hotel, DateTime now)
    {
        return new SocialPost(guest, SocialPostType.HotelVip, hotel.GetItemName(), "{}", null, owner, hotel.WorldFlatId, hotel.GetItemName(), null, now)
        {
            TargetWorld = world
        };
    }

    public bool CanHelp(Guid helperId, DateTime now)
    {
        return helperId != Player!.Id
               && (Type is SocialPostType.Feed or SocialPostType.Crew || TargetPlayer!.Id == helperId)
               && now < ExpiresAt
               && Helpers.Count < MaxHelpers
               && Helpers.All(x => x.Helper!.Id != helperId);
    }

    public List<ViralReward> Help(Player helper, DateTime now)
    {
        if (Player is null)
        {
            throw new Exception("Social post author is not loaded");
        }

        if (!CanHelp(helper.Id, now))
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        if (Type == SocialPostType.Crew)
        {
            JoinCrew(helper, now);
            return [];
        }

        Helpers.Add(new SocialPostHelper(helper, now));

        if (Type == SocialPostType.HotelVip)
        {
            helper.GrantHotelVip(TargetWorld!.Value, TargetObjectId!.Value, Player.Snuid);
            return [];
        }

        if (Type == SocialPostType.Gift)
        {
            helper.AddGift(Key);
            return [new ViralReward { Type = "reward_item", Data = new ViralRewardData { ItemName = Key, Amount = 1 } }];
        }

        if (Type == SocialPostType.Request)
        {
            Player.AddGift(Key);
            return [];
        }

        var viral = GameSettingsManager.Instance.GetViral(Key);
        var nowSeconds = ServerUtils.ToUnixTimeSeconds(now);

        var granted = helper.GrantViralRewards(viral?.Reward?.HelperRewards ?? [], nowSeconds, Player.Snuid);

        if (Helpers.Count <= (viral?.MaxHostRewards ?? MaxHelpers))
        {
            Player.GrantViralRewards(viral?.Reward?.HostRewards ?? [], nowSeconds, helper.Snuid);
        }

        if (IsTrainRequest())
        {
            Player.GetWorldByType(GetTrainWorld())?.TrainOrder?.AddFriendStop(helper.Snuid);
        }

        return granted;
    }
    public bool IsTrainRequest()
    {
        return Type == SocialPostType.Feed && GameSettingsManager.Instance.GetViral(Key)?.Reward?.Handler == "train.php";
    }

    public WorldType GetTrainWorld()
    {
        return TargetWorld ?? WorldType.Main;
    }

    private void JoinCrew(Player helper, DateTime now)
    {
        if (!helper.Friends.Any(x => x.Status == FriendshipStatus.Accepted && x.GetFriend().Id == Player!.Id))
        {
            throw new DomainException(GameErrorType.InvalidState);
        }

        var building = Player!.GetWorldByType(TargetWorld!.Value)?.GetBuildingById(TargetObjectId!.Value) ?? throw new DomainException(GameErrorType.InvalidState);

        Helpers.Add(new SocialPostHelper(helper, now));
        building.AddCrewMember(helper);
    }
}
