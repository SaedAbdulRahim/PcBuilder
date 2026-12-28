namespace PcBuilder.Entities.Entities;

/// <summary>
/// Represents a technical service specialist assigned to repair tickets.
/// </summary>
public class Technician : Person
{
    private string _specialty = string.Empty;

    public Technician()
    {
    }

    public Technician(string firstName, string lastName, string phone, string specialty, string? email = null)
        : base(firstName, lastName, phone, email)
    {
        Specialty = specialty;
    }

    public string Specialty
    {
        get => _specialty;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Specialty cannot be empty.", nameof(Specialty));
            }

            _specialty = value.Trim();
        }
    }

    public ICollection<RepairTicket> AssignedTickets { get; set; } = new List<RepairTicket>();

    public override string GetDisplaySummary() => $"{FullName} - {Specialty} ({Phone})";
}
