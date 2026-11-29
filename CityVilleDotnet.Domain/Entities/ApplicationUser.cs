using CityVilleDotnet.Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace CityVilleDotnet.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public DateTime CreationDate { get; set; } = DateTime.Now;
    public bool IsAdmin { get; private set; }
    public FlashPlayerType FlashPlayer { get; private set; }

    public void SetAdmin(bool isAdmin)
    {
        IsAdmin = isAdmin;
    }

    public void SetFlashPlayer(FlashPlayerType flashPlayer)
    {
        FlashPlayer = flashPlayer;
    }
}
