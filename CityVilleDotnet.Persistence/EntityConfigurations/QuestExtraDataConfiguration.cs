using CityVilleDotnet.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace CityVilleDotnet.Persistence.EntityConfigurations;

public class QuestExtraDataConfiguration : IEntityTypeConfiguration<QuestExtraData>
{
    public void Configure(EntityTypeBuilder<QuestExtraData> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).ValueGeneratedOnAdd();

        builder.Property<int>("QuestId");
        builder.Property(x => x.Key).IsRequired().HasMaxLength(64);
        builder.Property(x => x.SubKey).IsRequired().HasMaxLength(64);
        builder.Property(x => x.Value);

        builder.HasIndex("QuestId", nameof(QuestExtraData.Key), nameof(QuestExtraData.SubKey)).IsUnique();
    }
}
