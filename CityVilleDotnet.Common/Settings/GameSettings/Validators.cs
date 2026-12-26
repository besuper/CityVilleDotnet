using System.Xml.Serialization;
using CityVilleDotnet.Common.Global;
using Microsoft.Extensions.Logging;

namespace CityVilleDotnet.Common.Settings.GameSettings;

[Serializable]
public class ValidatorsContainer
{
    [XmlElement("validate")] public List<ValidateItem> Validators { get; set; } = [];
}

[Serializable]
public class ValidateItem
{
    [XmlAttribute("name")] public required string Name { get; set; }

    [XmlElement("allOf")] public List<ValidateGroup> AllOf { get; set; } = [];
    [XmlElement("anyOf")] public List<ValidateGroup> AnyOf { get; set; } = [];

    public bool IsValid(int playerLevel)
    {
        return IsValid(x => x.IsValid(playerLevel));
    }

    public bool IsValid(Func<ValidateFunc, bool> isFuncValid)
    {
        return AllOf.All(x => x.IsAllValid(isFuncValid)) && (AnyOf.Count == 0 || AnyOf.Any(x => x.IsAnyValid(isFuncValid)));
    }
}

[Serializable]
public class ValidateGroup
{
    [XmlElement("func")] public List<ValidateFunc> Functions { get; set; } = [];

    [XmlElement("allOf")] public List<ValidateGroup> AllOf { get; set; } = [];
    [XmlElement("anyOf")] public List<ValidateGroup> AnyOf { get; set; } = [];

    public bool IsAllValid(Func<ValidateFunc, bool> isFuncValid)
    {
        return Functions.All(isFuncValid)
               && AllOf.All(x => x.IsAllValid(isFuncValid))
               && (AnyOf.Count == 0 || AnyOf.Any(x => x.IsAnyValid(isFuncValid)));
    }

    public bool IsAnyValid(Func<ValidateFunc, bool> isFuncValid)
    {
        return Functions.Any(isFuncValid)
               || AllOf.Any(x => x.IsAllValid(isFuncValid))
               || AnyOf.Any(x => x.IsAnyValid(isFuncValid));
    }
}

[Serializable]
public class ValidateFunc
{
    [XmlAttribute("_class")] public string? Class { get; set; }
    [XmlAttribute("_name")] public string? Name { get; set; }
    [XmlAttribute("level")] public int Level { get; set; }
    [XmlAttribute("type")] public string? Type { get; set; }
    [XmlAttribute("keyword")] public string? Keyword { get; set; }
    [XmlAttribute("itemName")] public string? ItemName { get; set; }
    [XmlAttribute("check")] public string? Check { get; set; }
    [XmlAttribute("experiment")] public string? Experiment { get; set; }
    [XmlAttribute("variant")] public int Variant { get; set; }
    [XmlAttribute("discardZero")] public bool DiscardZero { get; set; }
    [XmlAttribute("forTheme")] public string? ForTheme { get; set; }
    [XmlAttribute("date")] public string? Date { get; set; }
    [XmlAttribute("forQuest")] public string? ForQuest { get; set; }
    [XmlAttribute("flag")] public string? Flag { get; set; }
    [XmlAttribute("couponName")] public string? CouponName { get; set; }
    [XmlAttribute("value")] public string? Value { get; set; }
    [XmlAttribute("checkObjectId")] public bool CheckObjectId { get; set; }
    [XmlAttribute("validator")] public string? Validator { get; set; }
    [XmlAttribute("quests")] public string? Quests { get; set; }
    [XmlAttribute("runtimeVar")] public string? RuntimeVar { get; set; }
    [XmlAttribute("zrtName")] public string? ZrtName { get; set; }
    [XmlAttribute("zrtPath")] public string? ZrtPath { get; set; }
    [XmlAttribute("zrtValue")] public int ZrtValue { get; set; }
    [XmlAttribute("key")] public string? Key { get; set; }
    [XmlAttribute("min")] public int Min { get; set; }
    [XmlAttribute("max")] public int Max { get; set; }
    [XmlAttribute("item")] public string? Item { get; set; }
    [XmlAttribute("cap")] public int Cap { get; set; }
    [XmlAttribute("count")] public int Count { get; set; }
    [XmlAttribute("feature")] public string? Feature { get; set; }

    public bool IsValueTrue => string.IsNullOrEmpty(Value) || Value == "true";

    public bool IsAfterDate(DateTimeOffset now)
    {
        return SunsetSetting.ParseDate(Date) is { } date && now > date;
    }

    public bool IsBeforeDate(DateTimeOffset now)
    {
        return SunsetSetting.ParseDate(Date) is { } date && now < date;
    }

    public bool IsBeforeRuntimeDate(DateTimeOffset now)
    {
        return SunsetSetting.ParseDate(GameSettingsManager.Instance.GetRuntimeVar(RuntimeVar)) is { } date && now < date;
    }

    public bool IsValid(int playerLevel)
    {
        if (Name is "isLevelAtLeast" or "playerRequiredLevel")
            return playerLevel >= Level;

        StaticLogger.Current.LogWarning("Unsupported validation function {Class}.{Name}", Class, Name);

        return false;
    }
}
