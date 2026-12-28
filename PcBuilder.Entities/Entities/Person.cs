using PcBuilder.Entities.Common;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Abstract base entity representing a person (customer or technician) in the system.
/// </summary>
public abstract class Person : BaseEntity
{
    private string _firstName = string.Empty;
    private string _lastName = string.Empty;
    private string _phone = string.Empty;
    private string? _email;

    protected Person()
    {
    }

    protected Person(string firstName, string lastName, string phone, string? email = null)
    {
        FirstName = firstName;
        LastName = lastName;
        Phone = phone;
        Email = email;
    }

    public string FirstName
    {
        get => _firstName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("First name cannot be empty.", nameof(FirstName));
            }

            _firstName = value.Trim();
        }
    }

    public string LastName
    {
        get => _lastName;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Last name cannot be empty.", nameof(LastName));
            }

            _lastName = value.Trim();
        }
    }

    public string Phone
    {
        get => _phone;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Phone number cannot be empty.", nameof(Phone));
            }

            _phone = value.Trim();
        }
    }

    public string? Email
    {
        get => _email;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                _email = null;
                return;
            }

            var trimmed = value.Trim();
            var atIndex = trimmed.IndexOf('@');
            if (atIndex <= 0 || atIndex >= trimmed.Length - 1)
            {
                throw new ArgumentException("Email address format is invalid.", nameof(Email));
            }

            _email = trimmed;
        }
    }

    public string FullName => $"{FirstName} {LastName}".Trim();

    public string DisplaySummary => GetDisplaySummary();

    /// <summary>
    /// Returns a polymorphic display summary formatted for the concrete person type.
    /// </summary>
    public abstract string GetDisplaySummary();

    public override string ToString() => GetDisplaySummary();
}
