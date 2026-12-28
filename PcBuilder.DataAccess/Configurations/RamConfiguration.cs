using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class RamConfiguration : IEntityTypeConfiguration<Ram>
{
    public void Configure(EntityTypeBuilder<Ram> builder)
    {
        builder.Property(r => r.CapacityGb)
            .HasColumnName("CapacityGb")
            .IsRequired();

        builder.Property(r => r.MemoryType)
            .HasColumnName("MemoryType")
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(r => r.SpeedMhz)
            .IsRequired();
    }
}
