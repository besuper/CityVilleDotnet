using System.ComponentModel;

namespace CityVilleDotnet.Domain.Enums;

public enum TimedItemType
{
    [Description("stat_xp")] DoubleXp,
    [Description("energyRegen")] FastEnergy
}
