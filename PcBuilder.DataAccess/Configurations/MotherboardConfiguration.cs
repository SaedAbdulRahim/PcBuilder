using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Configurations;

public class MotherboardConfiguration : IEntityTypeConfiguration<Motherboard>
{
    public void Configure(EntityTypeBuilder<Motherboard> builder)
    {
        builder.Property(m => m.Socket)
            .HasColumnName("Socket")
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(m => m.MemoryType)
            .HasColumnName("MemoryType")
            .IsRequired()
            .HasMaxLength(30);

        builder.Property(m => m.FormFactor)
            .IsRequired()
            .HasMaxLength(50);
    }
}
