using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities;

namespace PcBuilder.DataAccess.Configurations;

public class TicketPartConfiguration : IEntityTypeConfiguration<TicketPart>
{
    public void Configure(EntityTypeBuilder<TicketPart> builder)
    {
        builder.ToTable("TicketParts");

        builder.HasKey(tp => tp.Id);

        builder.Property(tp => tp.Quantity)
            .IsRequired();

        builder.Property(tp => tp.UnitPrice)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(tp => tp.CreatedAt)
            .IsRequired();

        builder.Property(tp => tp.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasOne(tp => tp.RepairTicket)
            .WithMany(t => t.TicketParts)
            .HasForeignKey(tp => tp.RepairTicketId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(tp => tp.HardwarePart)
            .WithMany()
            .HasForeignKey(tp => tp.HardwarePartId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(tp => tp.LineTotal);
    }
}
