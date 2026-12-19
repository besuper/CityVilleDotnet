using System.Xml;
using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class EarlyUnlockSetting
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("cashCostExp")] public string? CashCostExperiment { get; set; }
    [XmlAttribute("bonusItem")] public string? BonusItem { get; set; }
    [XmlAnyAttribute] public XmlAttribute[]? OtherAttributes { get; set; }

    public int GetCashCost(IReadOnlyDictionary<string, int> experiments)
    {
        var key = CashCostExperiment is null ? "cashCost" : $"cashCost{experiments.GetValueOrDefault(CashCostExperiment)}";
        var value = OtherAttributes?.FirstOrDefault(x => x.Name == key)?.Value;

        return int.TryParse(value, out var cost) ? cost : 0;
    }
}
