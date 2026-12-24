using System.Xml.Serialization;
using CityVilleDotnet.Common.Settings.GameSettings;

namespace CityVilleDotnet.Common.Settings.QuestSettings;

[Serializable]
[XmlRoot("quests")]
public class GameQuests
{
    [XmlElement("quest")] public required List<QuestItem> Quests { get; set; }
}

[Serializable]
public class QuestItem
{
    [XmlAttribute("name")] public required string Name { get; set; }

    [XmlAttribute("spawns_from")] public string? SpawnsFrom { get; set; }

    [XmlAttribute("worlds")] public string? Worlds { get; set; }

    [XmlAttribute("validate")] public string? Validate { get; set; }

    [XmlAttribute("visible")] public string? Visible { get; set; }

    [XmlAttribute("validationExpiration")] public string? ValidationExpiration { get; set; }

    [XmlElement("experiment")] public List<QuestExperiment>? Experiments { get; set; }

    [XmlElement("tasks")] public required TasksContainer Tasks { get; set; }

    [XmlElement("init")] public InitContainer? Init { get; set; }

    [XmlElement("sequels")] public SequelsContainer? Sequels { get; set; }

    [XmlElement("resourceModifiers")] public ResourceModifiers? ResourceModifiers { get; set; }

    [XmlElement("consumption")] public ConsumptionContainer? Consumption { get; set; }

    [XmlIgnore] public int? RequiredLevel { get; set; }

    [XmlAttribute("level_block")]
    public string? RequiredLevelString
    {
        get => RequiredLevel?.ToString();
        set => RequiredLevel = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlIgnore] public int? RequiredPopulation { get; set; }

    [XmlAttribute("population_block")]
    public string? RequiredPopulationString
    {
        get => RequiredPopulation?.ToString();
        set => RequiredPopulation = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    public bool IsValidationExpired(DateTimeOffset now)
    {
        return SunsetSetting.ParseDate(ValidationExpiration) is { } expiration && expiration <= now;
    }

    public bool IsInExperiments(IReadOnlyDictionary<string, int> experiments)
    {
        return Experiments is null || Experiments.All(x => (x.Variants ?? string.Empty).Split(',').Contains(experiments.GetValueOrDefault(x.Name ?? string.Empty).ToString()));
    }
}

[Serializable]
public class QuestExperiment
{
    [XmlAttribute("name")] public string? Name { get; set; }

    [XmlAttribute("variants")] public string? Variants { get; set; }
}

[Serializable]
public class TasksContainer
{
    [XmlElement("task")] public required List<QuestTask> Tasks { get; set; }
}

[Serializable]
public class QuestTask
{
    [XmlAttribute("action")] public required string Action { get; set; }

    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("groupId")] public string? GroupId { get; set; }
    [XmlAttribute("populationId")] public string? PopulationId { get; set; }
    [XmlAttribute("gate")] public string? Gate { get; set; }
    [XmlAttribute("slots")] public string? Slots { get; set; }
    [XmlAttribute("max")] public int Max { get; set; }
    [XmlAttribute("autoComplete")] public bool AutoComplete { get; set; }
    [XmlAttribute("sticky")] public string? Sticky { get; set; }
    [XmlAttribute("stickyType")] public string? StickyType { get; set; }
    [XmlIgnore] public int? Streak { get; set; }

    [XmlAttribute("streak")]
    public string? StreakString
    {
        get => Streak?.ToString();
        set => Streak = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlAttribute("total")] public required string Total { get; set; }

    [XmlIgnore] public int? CashCost { get; set; }

    [XmlAttribute("cashcost")]
    public string? CashCostString
    {
        get => CashCost?.ToString();
        set => CashCost = string.IsNullOrEmpty(value) ? null : int.Parse(value);
    }

    [XmlElement("overrideTable")] public List<QuestOverrideTable> OverrideTables { get; set; } = [];

    public bool IsSticky()
    {
        return Sticky == "true" || StickyType == "max";
    }
}

[Serializable]
public class QuestOverrideTable
{
    [XmlAttribute("table")] public required string Table { get; set; }

    [XmlAttribute("keyword")] public required string Keyword { get; set; }
}

[Serializable]
public class InitContainer
{
    [XmlElement("function")] public List<InitFunction>? Functions { get; set; }
}

[Serializable]
public class InitFunction
{
    [XmlAttribute("name")] public required string Name { get; set; }

    [XmlAttribute("itemName")] public required string ItemName { get; set; }

}

[Serializable]
public class SequelsContainer
{
    [XmlElement("sequel")] public List<Sequel>? Sequels { get; set; }
}

[Serializable]
public class Sequel
{
    [XmlAttribute("name")] public required string Name { get; set; }
}

[Serializable]
public class ConsumptionContainer
{
    [XmlElement("item")] public List<QuestConsumption> Items { get; set; } = [];
}

[Serializable]
public class QuestConsumption
{
    [XmlAttribute("type")] public required string Type { get; set; }

    [XmlAttribute("name")] public required string Name { get; set; }

    [XmlAttribute("number")] public string? Number { get; set; }
}

[Serializable]
public class ResourceModifiers
{
    [XmlElement("questRewards")] public List<QuestRewards>? Rewards { get; set; }
}

[Serializable]
public class QuestRewards
{
    [XmlAttribute("gold")] public string? Gold { get; set; }

    [XmlAttribute("coins")] public string? Coins { get; set; }

    [XmlAttribute("premium_goods")] public string? PremiumGoods { get; set; }

    [XmlAttribute("xp")] public string? Xp { get; set; }

    [XmlAttribute("goods")] public string? Goods { get; set; }

    [XmlAttribute("energy")] public string? Energy { get; set; }

    [XmlAttribute("gas")] public string? Gas { get; set; }

    [XmlAttribute("itemUnlock")] public string? ItemUnlock { get; set; }

    [XmlAttribute("item")] public string? Item { get; set; }

    [XmlAttribute("itemCount")] public int ItemCount { get; set; } = 1;

    [XmlAttribute("grantHQ")] public bool GrantHeadquarters { get; set; }

    [XmlAttribute("coupon")] public string? Coupon { get; set; }
}