using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.Entities.Entities;
using PcBuilder.UI.Dialogs;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Views;

/// <summary>
/// Master-detail customer and device management view built with <see cref="SplitContainerControl"/> and WXI styling.
/// </summary>
public sealed class CustomersView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly SplitContainerControl _splitContainer;
    private readonly GroupControl _grpDevices;
    private readonly GridControl _gridCustomers;
    private readonly GridView _viewCustomers;
    private readonly GridControl _gridDevices;
    private readonly GridView _viewDevices;

    private readonly SimpleButton _btnNewCustomer;
    private readonly SimpleButton _btnEditCustomer;
    private readonly SimpleButton _btnDeleteCustomer;
    private readonly SimpleButton _btnRefresh;
    private readonly SimpleButton _btnAddDevice;
    private readonly SimpleButton _btnDeleteDevice;

    private List<Customer> _customers = new();
    private bool _isBusy;
    private bool _suppressFocusedRowEvents;

    public CustomersView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        var pageHeader = UiThemeHelper.CreatePageHeader(
            "Müşteriler & Cihazlar",
            "Müşteri iletişim kayıtları ve müşterilere ait servis cihazlarının yönetimi");

        _splitContainer = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = true,
            SplitterPosition = 660
        };
        _splitContainer.SizeChanged += (_, _) =>
        {
            if (_splitContainer.Width > 500)
            {
                _splitContainer.SplitterPosition = (int)(_splitContainer.Width * 0.56);
            }
        };

        // Left Panel: Customers Master Grid
        var grpCustomers = new GroupControl
        {
            Text = "Müşteri Listesi",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        var customerToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 2, 0, 6)
        };

        _btnNewCustomer = CreateActionButton("Yeni Müşteri", 118);
        UiThemeHelper.StylePrimaryButton(_btnNewCustomer);

        _btnEditCustomer = CreateActionButton("Düzenle", 94);
        _btnDeleteCustomer = CreateActionButton("Sil", 82);
        UiThemeHelper.StyleDangerButton(_btnDeleteCustomer);

        _btnRefresh = CreateActionButton("Yenile", 90);

        _btnNewCustomer.Click += async (_, _) => await AddCustomerAsync();
        _btnEditCustomer.Click += async (_, _) => await EditSelectedCustomerAsync();
        _btnDeleteCustomer.Click += async (_, _) => await DeleteSelectedCustomerAsync();
        _btnRefresh.Click += async (_, _) => await LoadCustomersAsync();

        customerToolbar.Controls.AddRange(new Control[]
        {
            _btnNewCustomer,
            _btnEditCustomer,
            _btnDeleteCustomer,
            _btnRefresh
        });

        _gridCustomers = new GridControl { Dock = DockStyle.Fill };
        _viewCustomers = new GridView(_gridCustomers);
        _gridCustomers.MainView = _viewCustomers;
        UiThemeHelper.ApplyModernGridStyle(_viewCustomers, showAutoFilterRow: true);
        ConfigureCustomerColumns();
        _viewCustomers.FocusedRowObjectChanged += OnSelectedCustomerChanged;
        _viewCustomers.DoubleClick += async (_, _) => await EditSelectedCustomerAsync();

        grpCustomers.Controls.Add(_gridCustomers);
        grpCustomers.Controls.Add(customerToolbar);

        // Right Panel: Selected Customer's Devices Grid
        _grpDevices = new GroupControl
        {
            Text = "Müşteri Cihazları",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        var deviceToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 44,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 2, 0, 6)
        };

        _btnAddDevice = CreateActionButton("Cihaz Ekle", 110);
        UiThemeHelper.StylePrimaryButton(_btnAddDevice);

        _btnDeleteDevice = CreateActionButton("Cihaz Sil", 100);
        UiThemeHelper.StyleDangerButton(_btnDeleteDevice);

        _btnAddDevice.Click += async (_, _) => await AddDeviceToSelectedCustomerAsync();
        _btnDeleteDevice.Click += async (_, _) => await DeleteSelectedDeviceAsync();

        deviceToolbar.Controls.AddRange(new Control[]
        {
            _btnAddDevice,
            _btnDeleteDevice
        });

        _gridDevices = new GridControl { Dock = DockStyle.Fill };
        _viewDevices = new GridView(_gridDevices);
        _gridDevices.MainView = _viewDevices;
        UiThemeHelper.ApplyModernGridStyle(_viewDevices);
        ConfigureDeviceColumns();

        _grpDevices.Controls.Add(_gridDevices);
        _grpDevices.Controls.Add(deviceToolbar);

        _splitContainer.Panel1.Controls.Add(grpCustomers);
        _splitContainer.Panel2.Controls.Add(_grpDevices);

        Controls.Add(_splitContainer);
        Controls.Add(pageHeader);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadCustomersAsync();
    }

    private static SimpleButton CreateActionButton(string caption, int width)
    {
        return new SimpleButton
        {
            Text = caption,
            Width = width,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0)
        };
    }

    private void ConfigureCustomerColumns()
    {
        _viewCustomers.Columns.Clear();
        AddColumn(_viewCustomers, nameof(CustomerRow.Id), "No", 60);
        AddColumn(_viewCustomers, nameof(CustomerRow.FullName), "Ad Soyad", 150);
        AddColumn(_viewCustomers, nameof(CustomerRow.Phone), "Telefon", 140);
        AddColumn(_viewCustomers, nameof(CustomerRow.Email), "E-posta", 175);
        AddColumn(_viewCustomers, nameof(CustomerRow.Address), "Adres", 160);
        AddColumn(_viewCustomers, nameof(CustomerRow.DeviceCount), "Cihaz Sayısı", 100);
    }

    private void ConfigureDeviceColumns()
    {
        _viewDevices.Columns.Clear();
        AddColumn(_viewDevices, nameof(DeviceRow.Id), "No", 60);
        AddColumn(_viewDevices, nameof(DeviceRow.DeviceTypeText), "Cihaz Türü", 140);
        AddColumn(_viewDevices, nameof(DeviceRow.Brand), "Marka", 110);
        AddColumn(_viewDevices, nameof(DeviceRow.Model), "Model", 150);
        AddColumn(_viewDevices, nameof(DeviceRow.SerialNumber), "Seri Numarası", 140);

        var colCreated = AddColumn(_viewDevices, nameof(DeviceRow.CreatedAtLocal), "Kayıt Tarihi", 120);
        colCreated.DisplayFormat.FormatType = FormatType.DateTime;
        colCreated.DisplayFormat.FormatString = "dd.MM.yyyy";
    }

    private static DevExpress.XtraGrid.Columns.GridColumn AddColumn(GridView view, string fieldName, string caption, int minWidth)
    {
        var col = view.Columns.AddVisible(fieldName, caption);
        col.MinWidth = minWidth;
        col.Width = minWidth;
        return col;
    }

    private Customer? GetFocusedCustomer()
    {
        if (_viewCustomers.GetFocusedRow() is not CustomerRow row)
        {
            return null;
        }

        return _customers.FirstOrDefault(c => c.Id == row.Id);
    }

    private DeviceRow? GetFocusedDeviceRow() =>
        _viewDevices.GetFocusedRow() as DeviceRow;

    private void OnSelectedCustomerChanged(object sender, FocusedRowObjectChangedEventArgs e)
    {
        if (_suppressFocusedRowEvents)
        {
            return;
        }

        BindSelectedCustomerDevices();
    }

    private void BindSelectedCustomerDevices()
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        var selected = GetFocusedCustomer();
        if (selected is null)
        {
            _grpDevices.Text = "Müşteri Cihazları";
            _viewDevices.BeginDataUpdate();
            try
            {
                _gridDevices.DataSource = Array.Empty<DeviceRow>();
            }
            finally
            {
                _viewDevices.EndDataUpdate();
            }

            return;
        }

        _grpDevices.Text = $"Müşteri Cihazları — {selected.FullName}";

        var devicesSnapshot = (selected.Devices ?? Array.Empty<Device>()).ToList();
        var deviceRows = devicesSnapshot
            .Where(d => d.IsActive)
            .OrderByDescending(d => d.Id)
            .Select(d => new DeviceRow
            {
                Id = d.Id,
                DeviceTypeText = UiDisplayHelper.GetDeviceTypeLabel(d.DeviceType),
                Brand = d.Brand,
                Model = d.Model,
                SerialNumber = d.SerialNumber,
                CreatedAtLocal = d.CreatedAt.ToLocalTime()
            })
            .ToList();

        _viewDevices.BeginDataUpdate();
        try
        {
            _gridDevices.DataSource = deviceRows;
        }
        finally
        {
            _viewDevices.EndDataUpdate();
        }

        UiThemeHelper.AutoFitGridColumns(_viewDevices);
    }

    private async Task LoadCustomersAsync(int? selectCustomerId = null)
    {
        if (_isBusy || IsDisposed)
        {
            return;
        }

        _isBusy = true;
        SetToolbarEnabled(false);

        try
        {
            var previousCustomerId = selectCustomerId ?? GetFocusedCustomer()?.Id;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

            var result = await customerService.GetAllCustomersAsync();
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            _customers = result.Data.ToList();

            var customerRows = _customers
                .Select(c => new CustomerRow
                {
                    Id = c.Id,
                    FullName = c.FullName,
                    Phone = c.Phone,
                    Email = c.Email ?? "—",
                    Address = c.Address ?? "—",
                    DeviceCount = (c.Devices ?? Array.Empty<Device>()).ToList().Count(d => d.IsActive)
                })
                .ToList();

            _suppressFocusedRowEvents = true;
            _viewCustomers.BeginDataUpdate();
            try
            {
                _gridCustomers.DataSource = customerRows;
            }
            finally
            {
                _viewCustomers.EndDataUpdate();
            }

            try
            {
                UiThemeHelper.AutoFitGridColumns(_viewCustomers);

                if (previousCustomerId.HasValue)
                {
                    var rowHandle = _viewCustomers.LocateByValue(nameof(CustomerRow.Id), previousCustomerId.Value);
                    if (rowHandle >= 0)
                    {
                        _viewCustomers.FocusedRowHandle = rowHandle;
                    }
                }
            }
            finally
            {
                _suppressFocusedRowEvents = false;
            }

            BindSelectedCustomerDevices();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Müşteri verileri yüklenirken hata oluştu: {ex.Message}");
            }
        }
        finally
        {
            _isBusy = false;
            if (!IsDisposed)
            {
                SetToolbarEnabled(true);
            }
        }
    }

    private async Task AddCustomerAsync()
    {
        if (_isBusy)
        {
            return;
        }

        using var dialog = new CustomerEditDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultCustomer is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

        var result = await customerService.CreateCustomerAsync(dialog.ResultCustomer);
        if (!result.IsSuccess || result.Data is null)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadCustomersAsync(selectCustomerId: result.Data.Id);
    }

    private async Task EditSelectedCustomerAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedCustomer();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen düzenlemek için listeden bir müşteri seçin.");
            return;
        }

        using var dialog = new CustomerEditDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultCustomer is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

        var result = await customerService.UpdateCustomerAsync(dialog.ResultCustomer);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadCustomersAsync(selectCustomerId: selected.Id);
    }

    private async Task DeleteSelectedCustomerAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedCustomer();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen silmek için listeden bir müşteri seçin.");
            return;
        }

        if (!UiDisplayHelper.Confirm(
                this,
                $"'{selected.FullName}' isimli müşteriyi silmek istediğinize emin misiniz?",
                "Müşteri Silme Onayı"))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

        var result = await customerService.DeleteCustomerAsync(selected.Id);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadCustomersAsync();
    }

    private async Task AddDeviceToSelectedCustomerAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedCustomer();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Cihaz eklemek için önce sol listeden bir müşteri seçin.");
            return;
        }

        using var dialog = new DeviceEditDialog(selected.Id, selected.FullName);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultDevice is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

        var result = await customerService.AddDeviceAsync(dialog.ResultDevice);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadCustomersAsync(selectCustomerId: selected.Id);
    }

    private async Task DeleteSelectedDeviceAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selectedCustomer = GetFocusedCustomer();
        var selectedDevice = GetFocusedDeviceRow();
        if (selectedCustomer is null || selectedDevice is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen silmek için sağ listeden bir cihaz seçin.");
            return;
        }

        if (!UiDisplayHelper.Confirm(
                this,
                $"'{selectedDevice.Brand} {selectedDevice.Model} ({selectedDevice.SerialNumber})' cihazını silmek istediğinize emin misiniz?",
                "Cihaz Silme Onayı"))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var customerService = scope.ServiceProvider.GetRequiredService<ICustomerService>();

        var result = await customerService.DeleteDeviceAsync(selectedDevice.Id);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadCustomersAsync(selectCustomerId: selectedCustomer.Id);
    }

    private void SetToolbarEnabled(bool enabled)
    {
        _btnNewCustomer.Enabled = enabled;
        _btnEditCustomer.Enabled = enabled;
        _btnDeleteCustomer.Enabled = enabled;
        _btnRefresh.Enabled = enabled;
        _btnAddDevice.Enabled = enabled;
        _btnDeleteDevice.Enabled = enabled;
    }

    private sealed class CustomerRow
    {
        public int Id { get; init; }
        public string FullName { get; init; } = string.Empty;
        public string Phone { get; init; } = string.Empty;
        public string Email { get; init; } = string.Empty;
        public string Address { get; init; } = string.Empty;
        public int DeviceCount { get; init; }
    }

    private sealed class DeviceRow
    {
        public int Id { get; init; }
        public string DeviceTypeText { get; init; } = string.Empty;
        public string Brand { get; init; } = string.Empty;
        public string Model { get; init; } = string.Empty;
        public string SerialNumber { get; init; } = string.Empty;
        public DateTime CreatedAtLocal { get; init; }
    }
}
