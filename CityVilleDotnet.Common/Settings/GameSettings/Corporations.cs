using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class CorporationSetting
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlElement("profitTableNames")] public CorporationNames? ProfitTables { get; set; }
    [XmlElement("businessNames")] public CorporationNames? BusinessNames { get; set; }
}

[Serializable]
public class CorporationNames
{
    [XmlAttribute("names")] public string? Names { get; set; }
}
