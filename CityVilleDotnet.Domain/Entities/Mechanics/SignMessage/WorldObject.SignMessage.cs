namespace CityVilleDotnet.Domain.Entities;

public partial class WorldObject
{
    public string? SignMessage { get; private set; }

    public void SetSignMessage(string message)
    {
        // Truncate to 10 like the client
        SignMessage = message.Length > 10 ? message[..10] : message;
    }
}
