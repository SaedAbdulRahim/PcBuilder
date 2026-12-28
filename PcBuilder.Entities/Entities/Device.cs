using PcBuilder.Entities.Common;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Entities.Entities;

/// <summary>
/// Represents a physical device owned by a customer.
/// </summary>
public class Device : BaseEntity
{
    private string _brand = string.Empty;
    private string _model = string.Empty;
    private string _serialNumber = string.Empty;

    public Device()
    {
    }

    public Device(int customerId, string brand, string model, string serialNumber, DeviceType deviceType)
    {
        CustomerId = customerId;
        Brand = brand;
        Model = model;
        SerialNumber = serialNumber;
        DeviceType = deviceType;
    }

    public int CustomerId { get; set; }

    public Customer Customer { get; set; } = null!;

    public string Brand
    {
        get => _brand;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Device brand cannot be empty.", nameof(Brand));
            }

            _brand = value.Trim();
        }
    }

    public string Model
    {
        get => _model;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Device model cannot be empty.", nameof(Model));
            }

            _model = value.Trim();
        }
    }

    public string SerialNumber
    {
        get => _serialNumber;
        set
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                throw new ArgumentException("Serial number cannot be empty.", nameof(SerialNumber));
            }

            _serialNumber = value.Trim();
        }
    }

    public DeviceType DeviceType { get; set; }

    public ICollection<RepairTicket> RepairTickets { get; set; } = new List<RepairTicket>();

    public string DisplayName => $"{Brand} {Model} ({SerialNumber})";

    public override string ToString() => DisplayName;
}
