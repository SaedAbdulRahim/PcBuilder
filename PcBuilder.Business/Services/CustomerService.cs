using Microsoft.EntityFrameworkCore;
using PcBuilder.Business.Common;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.DataAccess.UnitOfWork;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.Business.Services;

/// <summary>
/// Implements customer and customer-device CRUD operations with validation and safe error handling.
/// </summary>
public class CustomerService : ICustomerService
{
    private readonly IUnitOfWork _unitOfWork;

    public CustomerService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork ?? throw new ArgumentNullException(nameof(unitOfWork));
    }

    public async Task<ServiceResult<List<Customer>>> GetAllCustomersAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var customers = await _unitOfWork.Customers
                .Query()
                .Include(c => c.Devices.Where(d => d.IsActive))
                .OrderBy(c => c.FirstName)
                .ThenBy(c => c.LastName)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<Customer>>.Ok(customers);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<Customer>>.Fail($"Müşteri listesi yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Customer>> GetCustomerByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _unitOfWork.Customers
                .Query()
                .Include(c => c.Devices.Where(d => d.IsActive))
                .Include(c => c.SystemBuilds.Where(b => b.IsActive))
                .FirstOrDefaultSafeAsync(c => c.Id == id, cancellationToken);

            return customer is null
                ? ServiceResult<Customer>.Fail("Müşteri bulunamadı.")
                : ServiceResult<Customer>.Ok(customer);
        }
        catch (Exception ex)
        {
            return ServiceResult<Customer>.Fail($"Müşteri bilgileri alınırken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Customer>> CreateCustomerAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        if (customer is null)
        {
            return ServiceResult<Customer>.Fail("Müşteri bilgisi boş olamaz.");
        }

        try
        {
            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                var normalizedEmail = customer.Email.Trim().ToLowerInvariant();
                var emailExists = await _unitOfWork.Customers.AnyAsync(
                    c => c.Email != null && c.Email.ToLower() == normalizedEmail,
                    includeInactive: true,
                    cancellationToken: cancellationToken);

                if (emailExists)
                {
                    return ServiceResult<Customer>.Fail("Bu e-posta adresi başka bir kayıtta zaten kullanılıyor.");
                }
            }

            await _unitOfWork.Customers.AddAsync(customer, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Customer>.Ok(customer);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Customer>.Fail($"Geçersiz müşteri bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Customer>.Fail($"Müşteri kaydedilirken veritabanı hatası oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Customer>> UpdateCustomerAsync(
        Customer customer,
        CancellationToken cancellationToken = default)
    {
        if (customer is null)
        {
            return ServiceResult<Customer>.Fail("Güncellenecek müşteri bilgisi boş olamaz.");
        }

        try
        {
            var existing = await _unitOfWork.Customers.GetByIdAsync(customer.Id, cancellationToken);
            if (existing is null || !existing.IsActive)
            {
                return ServiceResult<Customer>.Fail("Güncellenecek müşteri bulunamadı.");
            }

            if (!string.IsNullOrWhiteSpace(customer.Email))
            {
                var normalizedEmail = customer.Email.Trim().ToLowerInvariant();
                var emailTaken = await _unitOfWork.Customers.AnyAsync(
                    c => c.Id != customer.Id && c.Email != null && c.Email.ToLower() == normalizedEmail,
                    includeInactive: true,
                    cancellationToken: cancellationToken);

                if (emailTaken)
                {
                    return ServiceResult<Customer>.Fail("Bu e-posta adresi başka bir müşteri tarafından kullanılıyor.");
                }
            }

            existing.FirstName = customer.FirstName;
            existing.LastName = customer.LastName;
            existing.Phone = customer.Phone;
            existing.Email = customer.Email;
            existing.Address = customer.Address;

            _unitOfWork.Customers.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Customer>.Ok(existing);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Customer>.Fail($"Geçersiz müşteri bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Customer>.Fail($"Müşteri güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteCustomerAsync(int customerId, CancellationToken cancellationToken = default)
    {
        try
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(customerId, cancellationToken);
            if (customer is null || !customer.IsActive)
            {
                return ServiceResult.Fail("Silinecek müşteri bulunamadı.");
            }

            var customerDevices = await _unitOfWork.Devices.FindAsync(
                d => d.CustomerId == customerId,
                cancellationToken: cancellationToken);

            var deviceIds = customerDevices.Select(d => d.Id).ToHashSet();
            if (deviceIds.Count > 0)
            {
                var hasOpenTickets = await _unitOfWork.RepairTickets.AnyAsync(
                    t => deviceIds.Contains(t.DeviceId) &&
                         t.Status != TicketStatus.Delivered &&
                         t.Status != TicketStatus.Cancelled,
                    cancellationToken: cancellationToken);

                if (hasOpenTickets)
                {
                    return ServiceResult.Fail("Açık servis kaydı bulunan bir müşteri silinemez. Önce ilgili servis kayıtlarını tamamlayın veya iptal edin.");
                }
            }

            _unitOfWork.Customers.SoftDelete(customer);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Müşteri silinirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<Device>>> GetAllDevicesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var devices = await _unitOfWork.Devices
                .Query()
                .Include(d => d.Customer)
                .OrderByDescending(d => d.Id)
                .ToListSafeAsync(cancellationToken);

            return ServiceResult<List<Device>>.Ok(devices);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<Device>>.Fail($"Cihaz listesi yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<List<Device>>> GetDevicesByCustomerAsync(
        int customerId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var devices = await _unitOfWork.Devices.FindAsync(
                d => d.CustomerId == customerId,
                cancellationToken: cancellationToken);

            return ServiceResult<List<Device>>.Ok(devices);
        }
        catch (Exception ex)
        {
            return ServiceResult<List<Device>>.Fail($"Müşteri cihazları yüklenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Device>> AddDeviceAsync(Device device, CancellationToken cancellationToken = default)
    {
        if (device is null)
        {
            return ServiceResult<Device>.Fail("Cihaz bilgisi boş olamaz.");
        }

        try
        {
            var customer = await _unitOfWork.Customers.GetByIdAsync(device.CustomerId, cancellationToken);
            if (customer is null || !customer.IsActive)
            {
                return ServiceResult<Device>.Fail("Cihazın bağlanacağı müşteri bulunamadı.");
            }

            var normalizedSerial = device.SerialNumber.Trim().ToLowerInvariant();
            var serialExists = await _unitOfWork.Devices.AnyAsync(
                d => d.SerialNumber.ToLower() == normalizedSerial,
                includeInactive: true,
                cancellationToken: cancellationToken);

            if (serialExists)
            {
                return ServiceResult<Device>.Fail($"'{device.SerialNumber}' seri numaralı bir cihaz sistemde zaten kayıtlı.");
            }

            await _unitOfWork.Devices.AddAsync(device, cancellationToken);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Device>.Ok(device);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Device>.Fail($"Geçersiz cihaz bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Device>.Fail($"Cihaz kaydedilirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult<Device>> UpdateDeviceAsync(Device device, CancellationToken cancellationToken = default)
    {
        if (device is null)
        {
            return ServiceResult<Device>.Fail("Güncellenecek cihaz bilgisi boş olamaz.");
        }

        try
        {
            var existing = await _unitOfWork.Devices.GetByIdAsync(device.Id, cancellationToken);
            if (existing is null || !existing.IsActive)
            {
                return ServiceResult<Device>.Fail("Güncellenecek cihaz bulunamadı.");
            }

            var normalizedSerial = device.SerialNumber.Trim().ToLowerInvariant();
            var serialTaken = await _unitOfWork.Devices.AnyAsync(
                d => d.Id != device.Id && d.SerialNumber.ToLower() == normalizedSerial,
                includeInactive: true,
                cancellationToken: cancellationToken);

            if (serialTaken)
            {
                return ServiceResult<Device>.Fail($"'{device.SerialNumber}' seri numarası başka bir cihaza ait.");
            }

            existing.Brand = device.Brand;
            existing.Model = device.Model;
            existing.SerialNumber = device.SerialNumber;
            existing.DeviceType = device.DeviceType;

            _unitOfWork.Devices.Update(existing);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<Device>.Ok(existing);
        }
        catch (ArgumentException ex)
        {
            return ServiceResult<Device>.Fail($"Geçersiz cihaz bilgisi: {ex.Message}");
        }
        catch (Exception ex)
        {
            return ServiceResult<Device>.Fail($"Cihaz güncellenirken hata oluştu: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteDeviceAsync(int deviceId, CancellationToken cancellationToken = default)
    {
        try
        {
            var device = await _unitOfWork.Devices.GetByIdAsync(deviceId, cancellationToken);
            if (device is null || !device.IsActive)
            {
                return ServiceResult.Fail("Silinecek cihaz bulunamadı.");
            }

            var hasOpenTickets = await _unitOfWork.RepairTickets.AnyAsync(
                t => t.DeviceId == deviceId &&
                     t.Status != TicketStatus.Delivered &&
                     t.Status != TicketStatus.Cancelled,
                cancellationToken: cancellationToken);

            if (hasOpenTickets)
            {
                return ServiceResult.Fail("Açık servis kaydı bulunan bir cihaz silinemez.");
            }

            _unitOfWork.Devices.SoftDelete(device);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Ok();
        }
        catch (Exception ex)
        {
            return ServiceResult.Fail($"Cihaz silinirken hata oluştu: {ex.Message}");
        }
    }
}
