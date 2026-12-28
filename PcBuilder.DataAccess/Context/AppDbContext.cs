using Microsoft.EntityFrameworkCore;
using PcBuilder.Entities.Common;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.DataAccess.Context;

/// <summary>
/// Entity Framework Core database context for the PC Builder and Technical Service application.
/// </summary>
public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options)
        : base(options)
    {
    }

    public DbSet<Person> People => Set<Person>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<Technician> Technicians => Set<Technician>();

    public DbSet<Device> Devices => Set<Device>();
    public DbSet<RepairTicket> RepairTickets => Set<RepairTicket>();
    public DbSet<TicketPart> TicketParts => Set<TicketPart>();
    public DbSet<TicketStatusLog> TicketStatusLogs => Set<TicketStatusLog>();

    public DbSet<HardwarePart> HardwareParts => Set<HardwarePart>();
    public DbSet<Cpu> Cpus => Set<Cpu>();
    public DbSet<Gpu> Gpus => Set<Gpu>();
    public DbSet<Motherboard> Motherboards => Set<Motherboard>();
    public DbSet<Ram> Rams => Set<Ram>();
    public DbSet<Storage> Storages => Set<Storage>();
    public DbSet<PowerSupply> PowerSupplies => Set<PowerSupply>();
    public DbSet<PcCase> PcCases => Set<PcCase>();

    public DbSet<SystemBuild> SystemBuilds => Set<SystemBuild>();
    public DbSet<BuildItem> BuildItems => Set<BuildItem>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyAuditTimestamps();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(
        bool acceptAllChangesOnSuccess,
        CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    private void ApplyAuditTimestamps()
    {
        var utcNow = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            if (entry.State == EntityState.Added && entry.Entity.CreatedAt == default)
            {
                entry.Entity.CreatedAt = utcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Entity.UpdatedAt = utcNow;
            }
        }
    }
}
