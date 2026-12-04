using CityVilleDotnet.Common.Settings;

namespace CityVilleDotnet.Domain.Entities;

public partial class Player
{
    public List<Ticket> Tickets { get; private set; } = [];

    // InventoryCheckManager::onTicketAdd + TicketManager::canAddTicket, the client adds the params quantity whatever the added amount
    private void AddTickets(string theme, int quantity, bool ignoreCapacity)
    {
        var ticket = GetOrCreateTicket(theme);
        var capacity = GameSettingsManager.Instance.GetTicket(theme)?.GetCapacity() ?? 300;

        if (!ignoreCapacity && ticket.Count + quantity > capacity)
        {
            return;
        }

        ticket.AddCount(quantity);
    }

    // TicketManager::redeemTickets + handlePurchaseWithTickets
    public void RedeemTickets(string theme, string rewardName)
    {
        var setting = GameSettingsManager.Instance.GetTicket(theme) ?? throw new Exception($"Can't find ticket theme {theme}");
        var reward = setting.Rewards.FirstOrDefault(x => x.Name == rewardName) ?? throw new Exception($"Can't find reward {rewardName} for ticket theme {theme}");
        var ticket = GetOrCreateTicket(theme);

        if (ticket.Count < reward.Cost)
        {
            throw new Exception($"Not enough {theme} tickets to redeem {rewardName}");
        }

        ticket.AddCount(-reward.Cost);
        AddItem(rewardName);
    }

    // TicketManager::updateLevel
    public void UpdateTicketLevel(string theme)
    {
        var setting = GameSettingsManager.Instance.GetTicket(theme) ?? throw new Exception($"Can't find ticket theme {theme}");
        var ticket = GetOrCreateTicket(theme);

        ticket.UpdateLevel(setting.GetLevel(ticket.Count));
    }

    private Ticket GetOrCreateTicket(string theme)
    {
        var ticket = Tickets.FirstOrDefault(x => x.Theme == theme);

        if (ticket is null)
        {
            ticket = new Ticket(theme);
            Tickets.Add(ticket);
        }

        return ticket;
    }
}
