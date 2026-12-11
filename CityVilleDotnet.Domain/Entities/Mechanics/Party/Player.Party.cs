using CityVilleDotnet.Common.Enums;
using CityVilleDotnet.Common.Exceptions;
using CityVilleDotnet.Common.Settings;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    private const int PeepPackCount = 3;
    private const int MaxPeepsPerGenre = 4;

    public List<PartyPeep> PartyPeeps { get; private set; } = [];

    public void PurchasePartyPeep(GameItem party, GameItem peep)
    {
        var partyType = party.PartyType ?? throw new DomainException(GameErrorType.InvalidData, "Can't find party type");

        if (!peep.HasKeyword("party_peep") || peep.PartyType != partyType)
        {
            throw new DomainException(GameErrorType.InvalidData, "Wrong party peep");
        }

        if (HasPartyPeep(partyType, peep.Name))
        {
            throw new DomainException(GameErrorType.InvalidState, "Party peep already claimed");
        }

        RemoveCash(peep.Cash ?? 0);
        AddPartyPeep(party, partyType, peep.Name);
    }

    public void BuyPartyPeepPack(GameItem party)
    {
        var partyType = party.PartyType ?? throw new DomainException(GameErrorType.InvalidData, "Can't find party type");
        var settings = GameSettingsManager.Instance.GetSettings();

        RemoveCash(partyType == "openingCeremony" ? settings.OpeningCeremonyBuy3CashCost : settings.GalaBuy3CashCost);

        var notAttending = GameSettingsManager.Instance.GetItemsByKeyword("party_peep")
            .Where(x => x.PartyType == partyType && x.PartyLevel == party.PartyLevel && !HasPartyPeep(partyType, x.Name))
            .Select(x => x.Name)
            .Order(StringComparer.Ordinal)
            .ToList();

        var guaranteedPeep = notAttending.Count < PeepPackCount ? notAttending.FirstOrDefault() : null;

        for (var i = 0; i < PeepPackCount; i++)
        {
            var peepName = i == 0 && guaranteedPeep is not null ? guaranteedPeep : RollPartyPeep(party, partyType);

            AddPartyPeep(party, partyType, peepName);
        }
    }

    public void GivePartyUpgradeRewards(GameItem party)
    {
        foreach (var reward in party.PartyUpgradeRewards.Where(x => x.Type == "item"))
        {
            AddItem(reward.Name ?? throw new DomainException(GameErrorType.InvalidData), reward.Quantity);
        }
    }

    private bool HasPartyPeep(string partyType, string peepName)
    {
        return PartyPeeps.Any(x => x.PartyType == partyType && x.ItemName == peepName);
    }

    private string RollPartyPeep(GameItem party, string partyType)
    {
        var lootTable = GameSettingsManager.Instance.GetLootTable($"RSVPTable_{partyType}{party.PartyLevel}") ?? throw new DomainException(GameErrorType.InvalidData, "Can't find peep lootable");

        return lootTable.GetItemNameForRoll(RollFeature("lootTables", 0, 1000));
    }

    private void AddPartyPeep(GameItem party, string partyType, string peepName)
    {
        if (HasPartyPeep(partyType, peepName))
        {
            return;
        }

        PartyPeeps.Add(new PartyPeep(partyType, peepName));

        GrantPartyGenreRewards(party, partyType, peepName);
    }

    private void GrantPartyGenreRewards(GameItem party, string partyType, string peepName)
    {
        var genre = GameSettingsManager.Instance.GetItem(peepName)?.PeepType;

        if (genre is null || party.PartyGenres.All(x => x.Name != genre) || CountPartyPeeps(partyType, party.PartyLevel, genre) != MaxPeepsPerGenre)
        {
            return;
        }

        foreach (var reward in party.PartyGenreRewards.FirstOrDefault(x => x.Type == genre)?.Rewards ?? [])
        {
            switch (reward.Type)
            {
                case "coins":
                    AddCoins(reward.Quantity);
                    break;
                case "energy":
                    AddEnergy(reward.Quantity);
                    break;
                case "goods":
                    AddGoods(reward.Quantity);
                    break;
                case "premium_goods":
                    AddPremiumGoods(reward.Quantity);
                    break;
                case "item":
                    AddItem(reward.Name ?? throw new DomainException(GameErrorType.InvalidData), reward.Quantity);
                    break;
                default:
                    throw new DomainException(GameErrorType.InvalidData, $"Reward type not supported {reward.Type}");
            }
        }

        SetSeenFlag($"peeprewards_{party.PartyLevel}_{genre}");
    }

    public int CountPartyPeepsForLevel(string partyType, int partyLevel)
    {
        return PartyPeeps
            .Where(x => x.PartyType == partyType)
            .Count(x => GameSettingsManager.Instance.GetItem(x.ItemName)?.PartyLevel == partyLevel);
    }

    private int CountPartyPeeps(string partyType, int partyLevel, string peepType)
    {
        return PartyPeeps
            .Where(x => x.PartyType == partyType)
            .Select(x => GameSettingsManager.Instance.GetItem(x.ItemName))
            .Count(x => x is not null && x.PartyLevel == partyLevel && x.PeepType == peepType);
    }
}