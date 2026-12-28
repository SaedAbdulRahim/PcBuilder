using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class StorageConfiguration : IEntityTypeConfiguration<Storage>
{
    public void Configure(EntityTypeBuilder<Storage> builder)
    {
        builder.Property(s => s.CapacityGb)
            .HasColumnName("CapacityGb")
            .IsRequired();

        builder.Property(s => s.StorageType)
            .IsRequired()
            .HasMaxLength(50);
    }
}
