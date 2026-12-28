using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using PcBuilder.Entities.Entities;

namespace PcBuilder.DataAccess.Configurations;

public class RepairTicketConfiguration : IEntityTypeConfiguration<RepairTicket>
{
    public void Configure(EntityTypeBuilder<RepairTicket> builder)
    {
        builder.ToTable("RepairTickets");

        builder.HasKey(t => t.Id);

        builder.Property(t => t.FaultDescription)
            .IsRequired()
            .HasMaxLength(1000);

        builder.Property(t => t.DiagnosisNotes)
            .HasMaxLength(1500);

        builder.Property(t => t.Status)
            .IsRequired();

        builder.Property(t => t.EstimatedCost)
            .HasColumnType("numeric(18,2)")
            .IsRequired();

        builder.Property(t => t.FinalCost)
            .HasColumnType("numeric(18,2)");

        builder.Property(t => t.CreatedAt)
            .IsRequired();

        builder.Property(t => t.IsActive)
            .IsRequired()
            .HasDefaultValue(true);

        builder.HasIndex(t => t.Status);

        builder.HasOne(t => t.Device)
            .WithMany(d => d.RepairTickets)
            .HasForeignKey(t => t.DeviceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(t => t.Technician)
            .WithMany(tech => tech.AssignedTickets)
            .HasForeignKey(t => t.TechnicianId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
