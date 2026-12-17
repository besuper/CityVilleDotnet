namespace CityVilleDotnet.Domain.Entities;

public class PlayerTimestamp(string name, long time)
{
    public int Id { get; }
    public string Name { get; private set; } = name;
    public long Time { get; private set; } = time;

    public void UpdateTime(long time)
    {
        Time = time;
    }
}
