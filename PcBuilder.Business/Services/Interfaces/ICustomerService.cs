using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities;

namespace PcBuilder.Business.Services.Interfaces;

/// <summary>
/// Manages customers and their registered service devices.
/// </summary>
public interface ICustomerService
{
    Task<ServiceResult<List<Customer>>> GetAllCustomersAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<Customer>> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default);

    Task<ServiceResult<Customer>> CreateCustomerAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<ServiceResult<Customer>> UpdateCustomerAsync(Customer customer, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteCustomerAsync(int customerId, CancellationToken cancellationToken = default);

    Task<ServiceResult<List<Device>>> GetAllDevicesAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<List<Device>>> GetDevicesByCustomerAsync(int customerId, CancellationToken cancellationToken = default);

    Task<ServiceResult<Device>> AddDeviceAsync(Device device, CancellationToken cancellationToken = default);

    Task<ServiceResult<Device>> UpdateDeviceAsync(Device device, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteDeviceAsync(int deviceId, CancellationToken cancellationToken = default);
}
