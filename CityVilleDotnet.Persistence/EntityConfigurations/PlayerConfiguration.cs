using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class PlayerConfiguration : IEntityTypeConfiguration<Player>
{
    public void Configure(EntityTypeBuilder<Player> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id)
            .ValueGeneratedNever();

        builder.Property(x => x.Snuid).ValueGeneratedOnAdd();

        builder.HasIndex(x => x.Snuid);
        builder.Property(x => x.LastTrackingTimestamp);
        builder.Property(x => x.Gold);
        builder.Property(x => x.Cash);
        builder.Property(x => x.Level);
        builder.Property(x => x.Xp);
        builder.Property(x => x.Energy);
        builder.Property(x => x.EnergyMax);
        builder.Property(x => x.OnePlusEnergy);
        builder.Property(x => x.DoubleXpEndsAt);
        builder.Property(x => x.FastEnergyEndsAt);
        builder.Property(x => x.ExpansionsPurchased);
        builder.Property(x => x.FranchiseUnlocksPurchased);
        builder.Property(x => x.RollCounter);
        builder.Property(x => x.Username).HasMaxLength(32);
        builder.Property(x => x.ProfilePictureUrl).HasMaxLength(256);

        builder.HasMany(x => x.Quests).WithOne();
        builder.HasMany(x => x.Worlds).WithOne(x => x.Player);
        builder.HasMany(x => x.InventoryItems).WithOne();
        builder.HasMany(x => x.RequestInventoryItems).WithOne().IsRequired();
        builder.HasMany(x => x.SeenFlags);
        builder.HasMany(x => x.Coupons).WithOne().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Licenses);
        builder.HasMany(x => x.SubLicenses).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Cars).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.CraftingParts).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Tickets).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.HelperClicks).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.EarlyUnlocks).WithOne().IsRequired().OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Collections)
            .WithOne()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Masteries)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.FeatureRollCounters)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Timestamps)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.PartyPeeps)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Flags)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.GlobalTableOverrides)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Wishlist)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.Friends);
        builder.HasOne(x => x.AppUser);
        builder.HasMany(x => x.Franchises).WithOne().IsRequired();
        builder.HasMany(x => x.PreyGroups)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasMany(x => x.HotelGuests)
            .WithOne()
            .IsRequired()
            .OnDelete(DeleteBehavior.Cascade);
    }
}