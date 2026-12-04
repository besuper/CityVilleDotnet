namespace CityVilleDotnet.Domain.Entities;

public class Ticket
{
    public int Id { get; private set; }

    public string Theme { get; private set; }

    public int Count { get; private set; }

    public int LastLevel { get; private set; }

    public int LastCount { get; private set; }

    public Ticket(string theme)
    {
        Theme = theme;
    }

    public void AddCount(int amount)
    {
        Count += amount;
    }

    public void UpdateLevel(int level)
    {
        LastLevel = level;
        LastCount = Count;
    }
}
