namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public string? SignMessage { get; private set; }

    public void SetSignMessage(string message)
    {
        SignMessage = message;
    }
}
