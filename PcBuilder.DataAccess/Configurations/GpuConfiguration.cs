using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class GpuConfiguration : IEntityTypeConfiguration<Gpu>
{
    public void Configure(EntityTypeBuilder<Gpu> builder)
    {
        builder.Property(g => g.VramGb)
            .IsRequired();

        builder.Property(g => g.TdpWatts)
            .HasColumnName("TdpWatts")
            .IsRequired();
    }
}
