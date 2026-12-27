using System.Text.Json.Serialization;
using CityVilleDotnet.Domain.Entities;
using CityVilleDotnet.Domain.EnumExtensions;
using CityVilleDotnet.Domain.Enums;

namespace CityVilleDotnet.Domain.GameEntities;

public class HelperClickDto
{
    [JsonPropertyName("contractName")] public required string ContractName { get; set; }

    [JsonPropertyName("ts")] public long Ts { get; set; }
}

public static class HelperClickDtoMapper
{
    public static Dictionary<string, Dictionary<string, List<HelperClickDto>>> ToHelperClickDtos(this Player model)
    {
        return new()
        {
            [HelperClickType.VacationDestination.ToDescriptionString()] = model.HelperClicks
                .Where(x => x.IsSent)
                .GroupBy(x => x.FriendSnuid)
                .ToDictionary(g => $"i{g.Key}", g => g.Select(x => new HelperClickDto { ContractName = x.ContractName, Ts = x.ClickedAt }).ToList())
        };
    }
}
