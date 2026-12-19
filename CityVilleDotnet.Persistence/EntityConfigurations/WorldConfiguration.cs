using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class WorldConfiguration : IEntityTypeConfiguration<World>
{
    public void Configure(EntityTypeBuilder<World> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property(x => x.SizeX);
        builder.Property(x => x.SizeY);
        builder.Property(x => x.WorldName).HasMaxLength(32);
        builder.Property(x => x.PendingWorldName).HasMaxLength(32);
        builder.Property(x => x.NextBuildingId);
        builder.Property(x => x.WorldCreated).HasMaxLength(32);
        builder.Property(x => x.VisitorCenterMessage).HasMaxLength(150);
        builder.Property(x => x.MacroObjectIdCounter);

        builder.HasMany(x => x.MapRects).WithOne().IsRequired();
        builder.HasMany(x => x.Objects);
        builder.HasMany(x => x.IncentivizedExpansions).WithOne().IsRequired();
        builder.HasMany(x => x.MacroObjects).WithOne().IsRequired();
        builder.HasOne(x => x.TrainOrder).WithOne().HasForeignKey<TrainOrder>("WorldId").IsRequired();
    }
}
