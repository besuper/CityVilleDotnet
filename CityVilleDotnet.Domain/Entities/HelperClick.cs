namespace CityVilleDotnet.Domain.Entities;

public class HelperClick(int friendSnuid, string contractName, long clickedAt)
{
    public int Id { get; }
    public int FriendSnuid { get; private set; } = friendSnuid;
    public string ContractName { get; private set; } = contractName;
    public long ClickedAt { get; private set; } = clickedAt;
    public bool IsSent { get; private set; }

    public void MarkSent()
    {
        IsSent = true;
    }
}
