using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class CpuConfiguration : IEntityTypeConfiguration<Cpu>
{
    public void Configure(EntityTypeBuilder<Cpu> builder)
    {
        builder.Property(c => c.Socket)
            .HasColumnName("Socket")
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(c => c.CoreCount)
            .IsRequired();

        builder.Property(c => c.TdpWatts)
            .HasColumnName("TdpWatts")
            .IsRequired();
    }
}
