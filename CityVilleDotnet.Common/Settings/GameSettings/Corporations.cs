using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class CorporationSetting
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlElement("profitTableNames")] public CorporationProfitTables? ProfitTables { get; set; }
}

[Serializable]
public class CorporationProfitTables
{
    [XmlAttribute("names")] public string? Names { get; set; }
}
