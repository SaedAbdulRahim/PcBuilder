namespace PcBuilder.Entities.Entities;

/// <summary>
/// Represents a service or system-build customer.
/// </summary>
public class Customer : Person
{
    private string? _address;

    public Customer()
    {
    }

    public Customer(string firstName, string lastName, string phone, string? email = null, string? address = null)
        : base(firstName, lastName, phone, email)
    {
        Address = address;
    }

    public string? Address
    {
        get => _address;
        set => _address = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    public ICollection<Device> Devices { get; set; } = new List<Device>();

    public ICollection<SystemBuild> SystemBuilds { get; set; } = new List<SystemBuild>();

    public override string GetDisplaySummary() => $"{FullName} ({Phone})";
}
