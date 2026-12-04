using System.Xml.Serialization;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class TicketSetting
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlArray("levels"), XmlArrayItem("level")] public List<TicketLevel> Levels { get; set; } = [];
    [XmlArray("rewards"), XmlArrayItem("reward")] public List<TicketReward> Rewards { get; set; } = [];

    // TicketInfo::capacity
    public int GetCapacity()
    {
        return Levels.OrderBy(x => x.Id).LastOrDefault()?.Count ?? 0;
    }

    // TicketManager::getTicketLevel
    public int GetLevel(int count)
    {
        var levels = Levels.OrderBy(x => x.Id).Select(x => x.Count).ToList();

        for (var i = 0; i < levels.Count; i++)
        {
            if (levels[i] == levels[^1] || (levels[i] <= count && levels[i + 1] > count))
            {
                return i + 1;
            }
        }

        return 1;
    }
}

[Serializable]
public class TicketLevel
{
    [XmlAttribute("id")] public int Id { get; set; }
    [XmlAttribute("count")] public int Count { get; set; }
}

[Serializable]
public class TicketReward
{
    [XmlAttribute("name")] public required string Name { get; set; }
    [XmlAttribute("cost")] public int Cost { get; set; }
}
