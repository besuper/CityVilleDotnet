namespace CityVilleDotnet.Domain.Entities;

public class QuestExtraData
{
    public int Id { get; private set; }
    public string Key { get; private set; } = string.Empty;
    public string SubKey { get; private set; } = string.Empty;
    public long Value { get; private set; }

    private QuestExtraData()
    {
    }

    public QuestExtraData(string key, string subKey, long value)
    {
        Key = key;
        SubKey = subKey;
        Value = value;
    }

    public void SetValue(long value)
    {
        Value = value;
    }
}
