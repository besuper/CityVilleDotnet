using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
[XmlRoot("settings")]
public class GameSettings
{
    [XmlElement("items")] public required ItemsContainer Items { get; set; }

    [XmlElement("mechanicPacks")] public MechanicPacksContainer? MechanicPacks { get; set; }

    [XmlElement("levels_cv_level_regrade_var_0")] public required LevelsContainer Levels { get; set; }
    [XmlElement("light_levels")] public LightLevelsContainer? LightLevels { get; set; }
    [XmlElement("reputation")] public required ReputationContainer Reputation { get; set; }

    [XmlElement("farming")] public required FarmingSettings Farming { get; set; }

    [XmlElement("tieredValues")] public TieredValuesContainer? TieredValues { get; set; }

    [XmlElement("randomModifierTables")] public required RandomModifierTables Modifiers { get; set; }
    [XmlElement("randomModifierPacks")] public RandomModifierPacksContainer? ModifierPacks { get; set; }
    [XmlElement("lootTables")] public LootTablesContainer? LootTables { get; set; }
    [XmlElement("collections")] public required CollectionContainer Collections { get; set; }
    [XmlElement("expansionRequirements")] public required ExpansionsGate Expansions { get; set; }
    [XmlElement("worldRects")] public required WorldRectsContainer WorldRects { get; set; }
    [XmlElement("validators")] public ValidatorsContainer? Validators { get; set; }
    [XmlElement("worldConfigs")] public WorldConfigsContainer? WorldConfigs { get; set; }
    [XmlElement("dynamicExpansions")] public DynamicExpansionsContainer? DynamicExpansions { get; set; }
    [XmlElement("citysim")] public required CitySim CitySim { get; set; }
    [XmlElement("preyGroups")] public PreyGroupsContainer? PreyGroups { get; set; }
    [XmlElement("dynamicTunings")] public DynamicTuningsContainer? DynamicTunings { get; set; }
    [XmlElement("dailyBonus")] public DailyBonusContainer? DailyBonus { get; set; }
    [XmlArray("commodities"), XmlArrayItem("commodity")] public List<CommodityItem> Commodities { get; set; } = [];
    [XmlArray("regenerableResources"), XmlArrayItem("regenerableResource")] public List<RegenerableResourceItem> RegenerableResources { get; set; } = [];
    [XmlArray("virals"), XmlArrayItem("viral")] public List<ViralSetting> Virals { get; set; } = [];
    [XmlArray("grantItems"), XmlArrayItem("item")] public List<GrantItemSetting> GrantItems { get; set; } = [];
    [XmlArray("sunsets"), XmlArrayItem("sunset")] public List<SunsetSetting> Sunsets { get; set; } = [];
    [XmlArray("tickets"), XmlArrayItem("ticket")] public List<TicketSetting> Tickets { get; set; } = [];
    [XmlArray("corporations"), XmlArrayItem("corporation")] public List<CorporationSetting> Corporations { get; set; } = [];
    [XmlArray("earlyUnlocks"), XmlArrayItem("earlyUnlock")] public List<EarlyUnlockSetting> EarlyUnlocks { get; set; } = [];
}