using System.Text.Json.Serialization;
using CityVilleDotnet.Domain.Entities;

namespace CityVilleDotnet.Domain.GameEntities;

public class FriendRewardDto
{
    [JsonPropertyName("id")] public int Id { get; set; }

    [JsonPropertyName("helpers")] public Dictionary<string, FriendRewardHelperDto> Helpers { get; set; } = [];
}

public class FriendRewardHelperDto
{
    [JsonPropertyName("timeHelped")] public long TimeHelped { get; set; }
}

public static class FriendRewardDtoMapper
{
    public static Dictionary<string, List<FriendRewardDto>> ToFriendRewardDtos(this IEnumerable<World> worlds)
    {
        return worlds
            .SelectMany(x => x.Objects)
            .Where(x => x.HasFriendTravelers())
            .GroupBy(x => x.GetTravelerFeedName())
            .ToDictionary(g => g.Key, g => g.Select(plane => new FriendRewardDto
            {
                Id = plane.WorldFlatId,
                Helpers = plane.Travelers
                    .Where(x => x.FriendSnuid is not null)
                    .GroupBy(x => x.FriendSnuid!.Value)
                    .ToDictionary(x => x.Key.ToString(), x => new FriendRewardHelperDto { TimeHelped = x.Max(t => t.HelpedAt ?? 0) })
            }).ToList());
    }
}