using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class WorldObjectConfiguration : IEntityTypeConfiguration<WorldObject>
{
    public void Configure(EntityTypeBuilder<WorldObject> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.ItemName).HasMaxLength(64);
        builder.Property(x => x.ClassName).HasMaxLength(64);
        builder.Property(x => x.TargetBuildingClass).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.TargetBuildingName).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.State).HasMaxLength(32);
        builder.Property(x => x.ContractName).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.RemodelItemName).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.UpgradeItemName).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.ParentMacroObjectId).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.CustomName).IsRequired(false).HasMaxLength(100);
        builder.Property(x => x.AppliedCoupon).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.MechanicPackName).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.UniversityLogo).IsRequired(false).HasMaxLength(64);
        builder.Property(x => x.SignMessage).IsRequired(false).HasMaxLength(10);
        builder.Property(x => x.ItemOwner).IsRequired(false).HasMaxLength(32);
        builder.Property(x => x.BoughtBusinessCount).IsSparse();
        builder.Property(x => x.BoughtGateName).IsRequired(false).HasMaxLength(64);

        builder.HasIndex(x => new { x.Id, x.WorldFlatId }).IsUnique();
        builder.HasIndex(x => x.WorldFlatId);
        builder.HasIndex(x => x.ClassName);

        builder.HasOne(x => x.FranchiseLocation);
        builder.HasMany(x => x.CrewMembers).WithOne().IsRequired();
        builder.HasMany(x => x.MechanicCounters).WithOne().IsRequired();
        builder.HasMany(x => x.CustomerSources).WithOne().IsRequired();
        builder.HasMany(x => x.StorageItems).WithOne().IsRequired();
        builder.HasMany(x => x.Slots).WithOne().IsRequired();
        builder.HasMany(x => x.SupplyResources).WithOne().IsRequired();
        builder.HasMany(x => x.Workers).WithOne().IsRequired();
        builder.HasMany(x => x.Travelers).WithOne().IsRequired();
        
        builder.Property(x => x.ActivationTime);
        builder.Property(x => x.InactiveTime);
        builder.Property(x => x.StreakLength);
        builder.Property(x => x.EnergyModifier);
    }
}