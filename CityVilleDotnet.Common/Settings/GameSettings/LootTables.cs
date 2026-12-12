using System.Globalization;
using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class LootTablesContainer
{
    [XmlElement("lootTable")] public required List<LootTable> Tables { get; set; }
}

[Serializable]
public class LootTable
{
    [XmlAttribute("name")] public required string Name { get; set; }

    [XmlAttribute("baseItemForCost")] public string? BaseItemForCost { get; set; }

    [XmlIgnore] public int TotalWeight { get; set; }

    [XmlAttribute("totalWeight")]
    public string? TotalWeightString
    {
        get => TotalWeight.ToString();
        set => TotalWeight = string.IsNullOrEmpty(value) ? 0 : int.Parse(value);
    }

    [XmlElement("lootItem")] public required List<LootItem> Items { get; set; }

    // From LootTablesManager::rollForLoot
    public string GetItemNameForRoll(int roll) => GetItemForRoll(roll).ItemName;

    public LootItem GetItemForRoll(int roll)
    {
        var weightedRoll = (int)Math.Floor(roll / 1000.0 * (TotalWeight > 0 ? TotalWeight : 100));
        var cumulative = 0;

        foreach (var item in Items)
        {
            if (weightedRoll <= item.Weight + cumulative)
                return item;

            cumulative += item.Weight;
        }

        return Items[^1];
    }

    public string RollItemName()
    {
        var totalWeight = TotalWeight > 0 ? TotalWeight : Items.Sum(x => x.Weight);
        var roll = Random.Shared.Next(totalWeight);
        var cumulative = 0;

        foreach (var item in Items)
        {
            cumulative += item.Weight;

            if (roll < cumulative)
                return item.ItemName;
        }

        return Items[^1].ItemName;
    }
}

[Serializable]
public class LootItem
{

    [XmlAttribute("handler")] public string? Handler { get; set; }

    [XmlAttribute("itemName")] public required string ItemName { get; set; }

    [XmlAttribute("amount")] public int Amount { get; set; } = 1;

    [XmlIgnore] public int Weight { get; set; }

    [XmlAttribute("weight")]
    public string? WeightString
    {
        get => Weight.ToString();
        set => Weight = double.TryParse(value, CultureInfo.InvariantCulture, out var weight) ? (int)weight : 0;
    }
}
