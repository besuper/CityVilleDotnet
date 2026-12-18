using System.Globalization;
using System.Xml;
using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
[XmlRoot("farming")]
public class FarmingSettings
{
    [XmlAttribute("growMultiplier")] public required int GrowMultiplier { get; set; }
    [XmlAttribute("witherMultiplier")] public required double WitherMultiplier { get; set; }
    [XmlAttribute("witherRefundMultiplier")] public required double WitherRefundMultiplier { get; set; }
    [XmlAttribute("plowCost")] public int PlowCost { get; set; }
    [XmlAttribute("plowXp")] public int PlowXp { get; set; }
    [XmlAttribute("inGameDaySeconds")] public required int InGameDaySeconds { get; set; }
    [XmlAttribute("energyRegenerationSeconds")] public required double EnergyRegenerationSeconds { get; set; }
    [XmlAttribute("taxiResetDuration")] public int TaxiResetDuration { get; set; }
    [XmlAttribute("giftingPerUserTimeLimit")] public int GiftingPerUserTimeLimit { get; set; }
    [XmlAttribute("request_gift_request_resetTime")] public int RequestGiftRequestResetTime { get; set; }
    [XmlAttribute("expansionDeltaMax")] public int ExpansionDeltaMax { get; set; } = 4;
    [XmlAttribute("franchiseUnlockCost")] public required int FranchiseUnlockCost { get; set; }
    [XmlAttribute("taxiHarvestModifier")] public double TaxiHarvestModifier { get; set; }
    [XmlAttribute("taxiHarvestBuildingModifier")] public double TaxiHarvestBuildingModifier { get; set; }
    [XmlAttribute("availableTaxiTypes")] public string AvailableTaxiTypes { get; set; } = string.Empty;
    [XmlAttribute("carHarvestModifier")] public double CarHarvestModifier { get; set; }
    [XmlAttribute("carHarvestBuildingModifier")] public double CarHarvestBuildingModifier { get; set; }
    [XmlAttribute("availableCarTypes")] public string AvailableCarTypes { get; set; } = string.Empty;
    [XmlAttribute("bulkCarCraftPurchaseDiscount")] public double BulkCarCraftPurchaseDiscount { get; set; }

    [XmlAttribute("friendVisitConstructionRepGain")]
    public required int FriendVisitConstructionRepGain { get; set; }

    [XmlAttribute("friendVisitPlotRepGain")]
    public required int FriendVisitPlotRepGain { get; set; }

    [XmlAttribute("friendVisitShipRepGain")] public int FriendVisitShipRepGain { get; set; } = 1;

    [XmlAttribute("friendHelpDefaultGoodsReward")]
    public required int FriendHelpDefaultGoodsReward { get; set; }

    [XmlAttribute("friendVisitBusinessRepGain")]
    public required int FriendVisitBusinessRepGain { get; set; }

    [XmlAttribute("friendHelpDefaultCoinReward")]
    public required int FriendHelpDefaultCoinReward { get; set; }

    [XmlAttribute("friendHelpSocialMultiplier")] public double FriendHelpSocialMultiplier { get; set; } = 1;

    [XmlAttribute("friendVisitWildernessRepGain")]
    public required int FriendVisitWildernessRepGain { get; set; }

    [XmlAttribute("friendVisitResidenceRepGain")]
    public required int FriendVisitResidenceRepGain { get; set; }
    
    [XmlAttribute("franchise1DailyBonus")]
    public required int Franchise1DailyBonus { get; set; }

    [XmlAttribute("welcomeTrainQuestAmount")] public int WelcomeTrainQuestAmount { get; set; }

    [XmlAttribute("trainBonusMult")] public double TrainBonusMult { get; set; }

    [XmlAttribute("remodelingRequiredLevel")] public int RemodelingRequiredLevel { get; set; }
    
    [XmlAttribute("boostGrowMultiplier")] public double BoostGrowMultiplier { get; set; }
    [XmlAttribute("boostGrowInstantHourLimit")] public int BoostGrowInstantHourLimit { get; set; }
    [XmlAttribute("dailyCollectCycleTimeSeconds")] public int DailyCollectCycleTimeSeconds { get; set; }
    [XmlAttribute("instantReadyCropCostConstant3")] public double InstantReadyCropCostConstant3 { get; set; }

    [XmlAttribute("instantReadyResidenceCostConstant5")] public double InstantReadyResidenceCostConstant5 { get; set; }
    
    [XmlAttribute("ZooDonationNPCPrice_enclosure_jungle")] public int ZooDonationNpcPriceEnclosureJungle { get; set; }
    [XmlAttribute("ZooDonationNPCPrice_enclosure_savannah")] public int ZooDonationNpcPriceEnclosureSavannah { get; set; }
    [XmlAttribute("ZooDonationNPCPrice_enclosure_mountain")] public int ZooDonationNpcPriceEnclosureMountain { get; set; }
    [XmlAttribute("ZooDonationNPCPrice_enclosure_arctic")] public int ZooDonationNpcPriceEnclosureArctic { get; set; }

    [XmlAttribute("automationRequiredLevel")] public int AutomationRequiredLevel { get; set; }
    [XmlAttribute("automationNumEntitiesBeforeSavingsKickIn")] public int AutomationNumEntitiesBeforeSavingsKickIn { get; set; }
    [XmlAttribute("automationCostSavingsRatio")] public double AutomationCostSavingsRatio { get; set; }

    [XmlAttribute("startingEnergy")] public int StartingEnergy { get; set; }
    [XmlAttribute("startingEnergyMax")] public int StartingEnergyMax { get; set; }
    [XmlAttribute("startingGold")] public int StartingGold { get; set; }
    [XmlAttribute("startingCash")] public int StartingCash { get; set; }
    [XmlAttribute("startingLevel")] public int StartingLevel { get; set; }
    [XmlAttribute("startingXp")] public int StartingXp { get; set; }
    [XmlAttribute("startingCommodities")] public int StartingCommodities { get; set; }
    [XmlAttribute("cashGainedPerLevel")] public int CashGainedPerLevel { get; set; }
    [XmlAttribute("highestLevel")] public int HighestLevel { get; set; } = 200;
    [XmlAttribute("businessUpgradesRequiredLevel")] public int BusinessUpgradesRequiredLevel { get; set; } = 15;
    [XmlAttribute("masteryRequiredLevel")] public int MasteryRequiredLevel { get; set; } = 15;
    [XmlAttribute("crewMemberCashCost")] public int CrewMemberCashCost { get; set; }
    [XmlAttribute("sellBackRatio")] public double SellBackRatio { get; set; }
    [XmlAttribute("goodsToCoinRatio")] public double GoodsToCoinRatio { get; set; }
    [XmlAttribute("coinsForCash")] public int CoinsForCash { get; set; } = 1000;
    [XmlAttribute("wishlistSize")] public int WishlistSize { get; set; } = 5;
    [XmlAttribute("maxVisitingEnergy")] public int MaxVisitingEnergy { get; set; } = 5;
    [XmlAttribute("HotelGuestAmount")] public int HotelGuestAmount { get; set; } = 50;
    [XmlAttribute("galaBuy3CashCost")] public int GalaBuy3CashCost { get; set; } = 8;
    [XmlAttribute("openingCeremonyBuy3CashCost")] public int OpeningCeremonyBuy3CashCost { get; set; } = 8;
    [XmlAttribute("maxShockwaveHits")] public int MaxShockwaveHits { get; set; } = 10;
    [XmlAnyAttribute] public XmlAttribute[]? OtherAttributes { get; set; }

    public int GetCityAtNightUnlockPrice(int variant)
    {
        var value = OtherAttributes?.FirstOrDefault(x => x.Name == $"cityAtNightUnlockPrice_{variant}")?.Value;

        return int.TryParse(value, out var price) ? price : 90;
    }

    public int GetNpcMultiplier(string source, string destinationType)
    {
        return Math.Max(GetIntAttribute($"NPCMultipliers_{source}_{destinationType}"), Math.Max(GetIntAttribute($"NPCMultipliers_any_{destinationType}"), GetIntAttribute($"NPCMultipliers_{source}_any")));
    }

    public double GetFranchiseRatingScale(int starRating)
    {
        var value = OtherAttributes?.FirstOrDefault(x => x.Name == $"ratingScale{starRating}Star")?.Value;

        return double.TryParse(value, CultureInfo.InvariantCulture, out var scale) ? scale : 1;
    }

    private int GetIntAttribute(string name, int defaultValue = 1)
    {
        return int.TryParse(OtherAttributes?.FirstOrDefault(x => x.Name == name)?.Value, out var value) ? value : defaultValue;
    }

    public int GetZooDonationNpcPrice(string enclosureItemName)
    {
        var price = enclosureItemName switch
        {
            "enclosure_jungle" => ZooDonationNpcPriceEnclosureJungle,
            "enclosure_savannah" => ZooDonationNpcPriceEnclosureSavannah,
            "enclosure_mountain" => ZooDonationNpcPriceEnclosureMountain,
            "enclosure_arctic" => ZooDonationNpcPriceEnclosureArctic,
            _ => 0
        };

        // same fallback as the client: getInt("ZooDonationNPCPrice_" + name, 20)
        return price > 0 ? price : 20;
    }
}