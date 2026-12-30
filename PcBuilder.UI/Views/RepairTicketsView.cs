using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraReports.UI;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.AI;
using PcBuilder.Business.Common;
using PcBuilder.Business.Services;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Dialogs;
using PcBuilder.UI.Helpers;
using PcBuilder.UI.Reports;

namespace PcBuilder.UI.Views;

/// <summary>
/// Technical service repair tickets management view featuring status filtering, state-machine status updates,
/// atomic inventory part attachment/removal, AI fault triage, AI customer SMS/WhatsApp draft generation,
/// printable <see cref="ServiceReceiptReport"/> (<c>XtraReport</c>), and tabbed parts + status audit history.
/// </summary>
public sealed class RepairTicketsView : XtraUserControl
{
    private const int AllStatusesFilterValue = -1;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly LookUpEdit _lkpStatusFilter;
    private readonly SimpleButton _btnNewTicket;
    private readonly SimpleButton _btnUpdateStatus;
    private readonly SimpleButton _btnAddPart;
    private readonly SimpleButton _btnRemovePart;
    private readonly SimpleButton _btnAiTriage;
    private readonly SimpleButton _btnCustomerMessage;
    private readonly SimpleButton _btnPrintReceipt;
    private readonly SimpleButton _btnRefresh;

    private readonly SplitContainerControl _mainSplit;
    private readonly GridControl _gridTickets;
    private readonly GridView _viewTickets;

    private readonly XtraTabControl _detailTabs;
    private readonly XtraTabPage _tabUsedParts;
    private readonly XtraTabPage _tabStatusHistory;
    private readonly GridControl _gridTicketParts;
    private readonly GridView _viewTicketParts;
    private readonly GridControl _gridStatusLogs;
    private readonly GridView _viewStatusLogs;

    private List<RepairTicket> _tickets = new();
    private bool _isBusy;
    private bool _suppressFilterEvent;
    private bool _suppressFocusedRowEvents;
    private int _detailLoadVersion;
    private CancellationTokenSource? _detailLoadCts;

    public RepairTicketsView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        var pageHeader = UiThemeHelper.CreatePageHeader(
            "Teknik Servis Yönetimi",
            "Arıza kayıtları, durum iş akışı, parça stok düşümü, AI ön teşhis, müşteri mesajı ve servis fişi");

        // Top Filter & Action Toolbar
        var toolbarPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 50,
            BorderStyle = BorderStyles.NoBorder
        };

        var toolbarFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Padding = new Padding(0, 6, 0, 6)
        };

        var lblFilter = new LabelControl
        {
            Text = "Durum:",
            Margin = new Padding(2, 9, 6, 0)
        };

        _lkpStatusFilter = new LookUpEdit
        {
            Width = 175,
            Margin = new Padding(0, 3, 12, 0)
        };
        ConfigureStatusFilterDropdown();

        _btnNewTicket = CreateToolbarButton("Yeni Servis Kaydı", 136);
        UiThemeHelper.StylePrimaryButton(_btnNewTicket);

        _btnUpdateStatus = CreateToolbarButton("Durum Güncelle", 122);
        _btnAddPart = CreateToolbarButton("Parça Ekle", 98);
        _btnRemovePart = CreateToolbarButton("Parça Çıkar", 100);
        UiThemeHelper.StyleDangerButton(_btnRemovePart);

        _btnAiTriage = CreateToolbarButton("AI Arıza Analizi", 130);
        UiThemeHelper.StyleAiButton(_btnAiTriage);

        _btnCustomerMessage = CreateToolbarButton("Müşteri Mesajı", 126);
        UiThemeHelper.StyleAiButton(_btnCustomerMessage);

        _btnPrintReceipt = CreateToolbarButton("Fiş Yazdır", 100);
        _btnRefresh = CreateToolbarButton("Yenile", 80);

        _btnNewTicket.Click += async (_, _) => await CreateNewTicketAsync();
        _btnUpdateStatus.Click += async (_, _) => await UpdateSelectedTicketStatusAsync();
        _btnAddPart.Click += async (_, _) => await AddPartToSelectedTicketAsync();
        _btnRemovePart.Click += async (_, _) => await RemoveSelectedTicketPartAsync();
        _btnAiTriage.Click += async (_, _) => await AnalyzeSelectedTicketFaultAsync();
        _btnCustomerMessage.Click += async (_, _) => await GenerateCustomerMessageForSelectedTicketAsync();
        _btnPrintReceipt.Click += async (_, _) => await PrintSelectedTicketReceiptAsync();
        _btnRefresh.Click += async (_, _) => await LoadTicketsAsync();

        toolbarFlow.Controls.AddRange(new Control[]
        {
            lblFilter,
            _lkpStatusFilter,
            _btnNewTicket,
            _btnUpdateStatus,
            _btnAddPart,
            _btnRemovePart,
            _btnAiTriage,
            _btnCustomerMessage,
            _btnPrintReceipt,
            _btnRefresh
        });
        toolbarPanel.Controls.Add(toolbarFlow);

        // Vertical Split: Top = Repair Tickets Grid, Bottom = Detail Tabs (Parts & Audit History)
        _mainSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 390
        };
        _mainSplit.SizeChanged += (_, _) =>
        {
            if (_mainSplit.Height > 320)
            {
                _mainSplit.SplitterPosition = (int)(_mainSplit.Height * 0.58);
            }
        };

        var grpTickets = new GroupControl
        {
            Text = "Teknik Servis Kayıtları",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _gridTickets = new GridControl { Dock = DockStyle.Fill };
        _viewTickets = new GridView(_gridTickets);
        _gridTickets.MainView = _viewTickets;
        UiThemeHelper.ApplyModernGridStyle(_viewTickets, showAutoFilterRow: true, columnAutoWidth: false);
        ConfigureTicketColumns();
        UiThemeHelper.ApplyStatusCellStyling(_viewTickets, nameof(TicketRow.StatusText));
        _viewTickets.FocusedRowObjectChanged += OnFocusedTicketChanged;
        grpTickets.Controls.Add(_gridTickets);

        // Bottom Detail XtraTabControl
        _detailTabs = new XtraTabControl
        {
            Dock = DockStyle.Fill
        };

        _tabUsedParts = new XtraTabPage { Text = "Kullanılan Parçalar" };
        _gridTicketParts = new GridControl { Dock = DockStyle.Fill };
        _viewTicketParts = new GridView(_gridTicketParts);
        _gridTicketParts.MainView = _viewTicketParts;
        UiThemeHelper.ApplyModernGridStyle(_viewTicketParts);
        ConfigureTicketPartColumns();
        _tabUsedParts.Controls.Add(_gridTicketParts);

        _tabStatusHistory = new XtraTabPage { Text = "Durum Geçmişi" };
        _gridStatusLogs = new GridControl { Dock = DockStyle.Fill };
        _viewStatusLogs = new GridView(_gridStatusLogs);
        _gridStatusLogs.MainView = _viewStatusLogs;
        UiThemeHelper.ApplyModernGridStyle(_viewStatusLogs);
        ConfigureStatusLogColumns();
        UiThemeHelper.ApplyStatusCellStyling(_viewStatusLogs, nameof(StatusLogRow.OldStatusText));
        UiThemeHelper.ApplyStatusCellStyling(_viewStatusLogs, nameof(StatusLogRow.NewStatusText));
        _tabStatusHistory.Controls.Add(_gridStatusLogs);

        _detailTabs.TabPages.Add(_tabUsedParts);
        _detailTabs.TabPages.Add(_tabStatusHistory);

        _mainSplit.Panel1.Controls.Add(grpTickets);
        _mainSplit.Panel2.Controls.Add(_detailTabs);

        Controls.Add(_mainSplit);
        Controls.Add(toolbarPanel);
        Controls.Add(pageHeader);

        UiThemeHelper.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UiThemeHelper.ThemeChanged -= OnThemeChanged;
            _detailLoadCts?.Cancel();
            _detailLoadCts?.Dispose();
            _detailLoadCts = null;
        }
        base.Dispose(disposing);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadTicketsAsync();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            _viewTickets.RefreshData();
            _viewStatusLogs.RefreshData();
        }
    }

    private static SimpleButton CreateToolbarButton(string caption, int width)
    {
        return new SimpleButton
        {
            Text = caption,
            Width = width,
            Height = 34,
            Margin = new Padding(0, 0, 7, 0)
        };
    }

    private void ConfigureStatusFilterDropdown()
    {
        var filterItems = new List<StatusFilterOption>
        {
            new(AllStatusesFilterValue, "Tümü")
        };

        foreach (var kv in TicketStatusWorkflow.StatusLabels)
        {
            filterItems.Add(new StatusFilterOption((int)kv.Key, kv.Value));
        }

        _suppressFilterEvent = true;
        _lkpStatusFilter.Properties.DataSource = filterItems;
        _lkpStatusFilter.Properties.DisplayMember = nameof(StatusFilterOption.Caption);
        _lkpStatusFilter.Properties.ValueMember = nameof(StatusFilterOption.Code);
        _lkpStatusFilter.Properties.ShowHeader = false;
        _lkpStatusFilter.Properties.Columns.Add(new LookUpColumnInfo(nameof(StatusFilterOption.Caption), "Durum"));
        _lkpStatusFilter.EditValue = AllStatusesFilterValue;
        _suppressFilterEvent = false;

        _lkpStatusFilter.EditValueChanged += async (_, _) =>
        {
            if (!_suppressFilterEvent)
            {
                await LoadTicketsAsync();
            }
        };
    }

    private TicketStatus? GetSelectedStatusFilter()
    {
        if (_lkpStatusFilter.EditValue is int code && code >= 0)
        {
            return (TicketStatus)code;
        }

        return null;
    }

    private void ConfigureTicketColumns()
    {
        _viewTickets.Columns.Clear();

        AddColumn(_viewTickets, nameof(TicketRow.Id), "Kayıt No", 85);
        AddColumn(_viewTickets, nameof(TicketRow.CustomerName), "Müşteri", 145);
        AddColumn(_viewTickets, nameof(TicketRow.DeviceName), "Cihaz", 165);
        AddColumn(_viewTickets, nameof(TicketRow.SerialNumber), "Seri No", 130);
        AddColumn(_viewTickets, nameof(TicketRow.TechnicianName), "Teknisyen", 140);
        AddColumn(_viewTickets, nameof(TicketRow.StatusText), "Durum", 160);
        AddColumn(_viewTickets, nameof(TicketRow.FaultDescription), "Arıza Açıklaması", 230);
        AddColumn(_viewTickets, nameof(TicketRow.DiagnosisNotes), "Tespit Notu", 210);

        var colEstimated = AddColumn(_viewTickets, nameof(TicketRow.EstimatedCost), "Tahmini Tutar (₺)", 145);
        colEstimated.DisplayFormat.FormatType = FormatType.Numeric;
        colEstimated.DisplayFormat.FormatString = "N2";

        var colFinal = AddColumn(_viewTickets, nameof(TicketRow.FinalCost), "Kesin Tutar (₺)", 135);
        colFinal.DisplayFormat.FormatType = FormatType.Numeric;
        colFinal.DisplayFormat.FormatString = "N2";

        var colCreated = AddColumn(_viewTickets, nameof(TicketRow.CreatedAtLocal), "Açılış Tarihi", 145);
        colCreated.DisplayFormat.FormatType = FormatType.DateTime;
        colCreated.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";

        var colCompleted = AddColumn(_viewTickets, nameof(TicketRow.CompletedAtLocal), "Tamamlanma Tarihi", 155);
        colCompleted.DisplayFormat.FormatType = FormatType.DateTime;
        colCompleted.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
    }

    private void ConfigureTicketPartColumns()
    {
        _viewTicketParts.Columns.Clear();

        AddColumn(_viewTicketParts, nameof(TicketPartRow.Id), "No", 65);
        AddColumn(_viewTicketParts, nameof(TicketPartRow.CategoryText), "Kategori", 140);
        AddColumn(_viewTicketParts, nameof(TicketPartRow.PartDisplay), "Marka / Parça Adı", 240);
        AddColumn(_viewTicketParts, nameof(TicketPartRow.SpecSummary), "Teknik Özellik", 220);
        AddColumn(_viewTicketParts, nameof(TicketPartRow.Quantity), "Adet", 75);

        var colUnit = AddColumn(_viewTicketParts, nameof(TicketPartRow.UnitPrice), "Birim Fiyat (₺)", 135);
        colUnit.DisplayFormat.FormatType = FormatType.Numeric;
        colUnit.DisplayFormat.FormatString = "N2";

        var colTotal = AddColumn(_viewTicketParts, nameof(TicketPartRow.LineTotal), "Toplam Tutar (₺)", 140);
        colTotal.DisplayFormat.FormatType = FormatType.Numeric;
        colTotal.DisplayFormat.FormatString = "N2";
    }

    private void ConfigureStatusLogColumns()
    {
        _viewStatusLogs.Columns.Clear();

        var colDate = AddColumn(_viewStatusLogs, nameof(StatusLogRow.ChangedAtLocal), "Tarih / Saat", 155);
        colDate.DisplayFormat.FormatType = FormatType.DateTime;
        colDate.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm:ss";

        AddColumn(_viewStatusLogs, nameof(StatusLogRow.OldStatusText), "Önceki Durum", 165);
        AddColumn(_viewStatusLogs, nameof(StatusLogRow.NewStatusText), "Yeni Durum", 165);
        AddColumn(_viewStatusLogs, nameof(StatusLogRow.Note), "Açıklama / Not", 380);
    }

    private static GridColumn AddColumn(GridView view, string fieldName, string caption, int minWidth)
    {
        var col = view.Columns.AddVisible(fieldName, caption);
        col.MinWidth = minWidth;
        col.Width = minWidth;
        return col;
    }

    private RepairTicket? GetFocusedTicket()
    {
        if (_viewTickets.GetFocusedRow() is not TicketRow row)
        {
            return null;
        }

        return _tickets.FirstOrDefault(t => t.Id == row.Id);
    }

    private TicketPartRow? GetFocusedTicketPartRow() =>
        _viewTicketParts.GetFocusedRow() as TicketPartRow;

    private async void OnFocusedTicketChanged(object sender, FocusedRowObjectChangedEventArgs e)
    {
        if (_suppressFocusedRowEvents)
        {
            return;
        }

        await LoadSelectedTicketDetailsAsync();
    }

    private async Task LoadTicketsAsync(int? selectTicketId = null)
    {
        if (_isBusy || IsDisposed)
        {
            return;
        }

        _isBusy = true;
        SetToolbarEnabled(false);

        try
        {
            var previousId = selectTicketId ?? GetFocusedTicket()?.Id;
            var filter = GetSelectedStatusFilter();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

            var result = await ticketService.GetAllTicketsAsync(filter);
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            _tickets = result.Data.ToList();

            var rows = _tickets
                .Select(t => new TicketRow
                {
                    Id = t.Id,
                    CustomerName = t.Device?.Customer?.FullName ?? "—",
                    DeviceName = t.Device is null ? "—" : $"{t.Device.Brand} {t.Device.Model}",
                    SerialNumber = t.Device?.SerialNumber ?? "—",
                    TechnicianName = t.Technician?.FullName ?? "Atanmadı",
                    StatusText = UiDisplayHelper.GetTicketStatusLabel(t.Status),
                    FaultDescription = t.FaultDescription,
                    DiagnosisNotes = t.DiagnosisNotes ?? "—",
                    EstimatedCost = t.EstimatedCost,
                    FinalCost = t.FinalCost,
                    CreatedAtLocal = t.CreatedAt.ToLocalTime(),
                    CompletedAtLocal = t.CompletedAt?.ToLocalTime()
                })
                .ToList();

            _suppressFocusedRowEvents = true;
            _viewTickets.BeginDataUpdate();
            try
            {
                _gridTickets.DataSource = rows;
            }
            finally
            {
                _viewTickets.EndDataUpdate();
            }

            try
            {
                UiThemeHelper.AutoFitGridColumns(_viewTickets, maxColumnWidth: 320);

                if (previousId.HasValue)
                {
                    var rowHandle = _viewTickets.LocateByValue(nameof(TicketRow.Id), previousId.Value);
                    if (rowHandle >= 0)
                    {
                        _viewTickets.FocusedRowHandle = rowHandle;
                    }
                }
            }
            finally
            {
                _suppressFocusedRowEvents = false;
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Servis kayıtları yüklenirken hata oluştu: {ex.Message}");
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

        await LoadSelectedTicketDetailsAsync();
    }

    private async Task LoadSelectedTicketDetailsAsync()
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        var requestId = Interlocked.Increment(ref _detailLoadVersion);

        _detailLoadCts?.Cancel();
        _detailLoadCts?.Dispose();
        var cts = new CancellationTokenSource();
        _detailLoadCts = cts;

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            _tabUsedParts.Text = "Kullanılan Parçalar";
            _tabStatusHistory.Text = "Durum Geçmişi";

            _viewTicketParts.BeginDataUpdate();
            try
            {
                _gridTicketParts.DataSource = Array.Empty<TicketPartRow>();
            }
            finally
            {
                _viewTicketParts.EndDataUpdate();
            }

            _viewStatusLogs.BeginDataUpdate();
            try
            {
                _gridStatusLogs.DataSource = Array.Empty<StatusLogRow>();
            }
            finally
            {
                _viewStatusLogs.EndDataUpdate();
            }

            return;
        }

        var selectedTicketId = selected.Id;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

            var detailResult = await ticketService.GetTicketByIdAsync(selectedTicketId, cts.Token);
            if (cts.IsCancellationRequested ||
                IsDisposed ||
                !IsHandleCreated ||
                requestId != Volatile.Read(ref _detailLoadVersion))
            {
                return;
            }

            if (!detailResult.IsSuccess || detailResult.Data is null)
            {
                return;
            }

            var ticket = detailResult.Data;
            var ticketPartsSnapshot = (ticket.TicketParts ?? Array.Empty<TicketPart>()).ToList();
            var statusLogsSnapshot = (ticket.StatusLogs ?? Array.Empty<TicketStatusLog>()).ToList();

            var partRows = ticketPartsSnapshot
                .Where(tp => tp.IsActive)
                .OrderByDescending(tp => tp.Id)
                .Select(tp => new TicketPartRow
                {
                    Id = tp.Id,
                    CategoryText = tp.HardwarePart is null
                        ? "—"
                        : UiDisplayHelper.GetPartCategoryLabel(tp.HardwarePart.Category),
                    PartDisplay = tp.HardwarePart is null
                        ? $"Parça #{tp.HardwarePartId}"
                        : $"{tp.HardwarePart.Brand} {tp.HardwarePart.Name}",
                    SpecSummary = tp.HardwarePart?.SpecSummary ?? "—",
                    Quantity = tp.Quantity,
                    UnitPrice = tp.UnitPrice,
                    LineTotal = tp.LineTotal
                })
                .ToList();

            var logRows = statusLogsSnapshot
                .OrderByDescending(l => l.ChangedAt)
                .ThenByDescending(l => l.Id)
                .Select(l => new StatusLogRow
                {
                    ChangedAtLocal = l.ChangedAt.ToLocalTime(),
                    OldStatusText = UiDisplayHelper.GetTicketStatusLabel(l.OldStatus),
                    NewStatusText = UiDisplayHelper.GetTicketStatusLabel(l.NewStatus),
                    Note = l.Note ?? "—"
                })
                .ToList();

            if (IsDisposed || !IsHandleCreated || requestId != Volatile.Read(ref _detailLoadVersion))
            {
                return;
            }

            _tabUsedParts.Text = $"Kullanılan Parçalar ({partRows.Count})";
            _tabStatusHistory.Text = $"Durum Geçmişi ({logRows.Count})";

            _viewTicketParts.BeginDataUpdate();
            try
            {
                _gridTicketParts.DataSource = partRows;
            }
            finally
            {
                _viewTicketParts.EndDataUpdate();
            }

            _viewStatusLogs.BeginDataUpdate();
            try
            {
                _gridStatusLogs.DataSource = logRows;
            }
            finally
            {
                _viewStatusLogs.EndDataUpdate();
            }

            UiThemeHelper.AutoFitGridColumns(_viewTicketParts);
            UiThemeHelper.AutoFitGridColumns(_viewStatusLogs, maxColumnWidth: 520);
        }
        catch (OperationCanceledException)
        {
            // Superseded by a newer row selection; exit silently.
        }
        catch (Exception ex)
        {
            if (!IsDisposed && IsHandleCreated && requestId == Volatile.Read(ref _detailLoadVersion))
            {
                UiDisplayHelper.ShowError(this, $"Servis detayları yüklenirken hata oluştu: {ex.Message}");
            }
        }
    }

    private async Task CreateNewTicketAsync()
    {
        if (_isBusy)
        {
            return;
        }

        List<Device> devices;
        List<Technician> technicians;

        await using (var lookupScope = _scopeFactory.CreateAsyncScope())
        {
            var customerService = lookupScope.ServiceProvider.GetRequiredService<ICustomerService>();
            var technicianService = lookupScope.ServiceProvider.GetRequiredService<ITechnicianService>();

            var devicesResult = await customerService.GetAllDevicesAsync();
            if (!devicesResult.IsSuccess || devicesResult.Data is null)
            {
                UiDisplayHelper.ShowError(this, devicesResult.ErrorMessage);
                return;
            }

            devices = devicesResult.Data;
            if (devices.Count == 0)
            {
                UiDisplayHelper.ShowWarning(
                    this,
                    "Sistemde kayıtlı cihaz bulunamadı. Lütfen önce 'Müşteriler & Cihazlar' ekranından bir cihaz ekleyin.");
                return;
            }

            var techResult = await technicianService.GetAllTechniciansAsync();
            technicians = techResult.IsSuccess && techResult.Data is not null
                ? techResult.Data
                : new List<Technician>();
        }

        using var dialog = new TicketCreateDialog(devices, technicians);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultTicket is null)
        {
            return;
        }

        await using var createScope = _scopeFactory.CreateAsyncScope();
        var ticketService = createScope.ServiceProvider.GetRequiredService<ITicketService>();

        var createResult = await ticketService.CreateTicketAsync(dialog.ResultTicket, dialog.InitialNote);
        if (!createResult.IsSuccess || createResult.Data is null)
        {
            UiDisplayHelper.ShowError(this, createResult.ErrorMessage);
            return;
        }

        await LoadTicketsAsync(selectTicketId: createResult.Data.Id);
    }

    private async Task UpdateSelectedTicketStatusAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen durumunu güncellemek için listeden bir servis kaydı seçin.");
            return;
        }

        var allowedTransitions = TicketStatusWorkflow.GetAllowedTransitions(selected.Status);
        if (allowedTransitions.Count == 0)
        {
            UiDisplayHelper.ShowWarning(
                this,
                $"'{UiDisplayHelper.GetTicketStatusLabel(selected.Status)}' durumundaki tamamlanmış veya iptal edilmiş bir servis kaydının durumu değiştirilemez.");
            return;
        }

        using var dialog = new TicketStatusDialog(selected, allowedTransitions);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

        var result = await ticketService.UpdateTicketStatusAsync(
            selected.Id,
            dialog.SelectedNewStatus,
            dialog.StatusNote,
            dialog.FinalCost);

        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        _detailTabs.SelectedTabPage = _tabStatusHistory;
        await LoadTicketsAsync(selectTicketId: selected.Id);
    }

    private async Task AddPartToSelectedTicketAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Parça eklemek için lütfen listeden bir servis kaydı seçin.");
            return;
        }

        if (TicketStatusWorkflow.IsTerminal(selected.Status))
        {
            UiDisplayHelper.ShowWarning(
                this,
                $"'{UiDisplayHelper.GetTicketStatusLabel(selected.Status)}' durumundaki kapanmış bir servis kaydına parça eklenemez.");
            return;
        }

        IReadOnlyList<PcBuilder.Entities.Entities.Hardware.HardwarePart> inStockParts;
        await using (var lookupScope = _scopeFactory.CreateAsyncScope())
        {
            var partService = lookupScope.ServiceProvider.GetRequiredService<IPartService>();
            var partsResult = await partService.GetInStockPartsAsync();
            if (!partsResult.IsSuccess || partsResult.Data is null)
            {
                UiDisplayHelper.ShowError(this, partsResult.ErrorMessage);
                return;
            }

            inStockParts = partsResult.Data;
        }

        if (inStockParts.Count == 0)
        {
            UiDisplayHelper.ShowWarning(this, "Stokta kullanılabilir donanım parçası bulunmamaktadır.");
            return;
        }

        using var dialog = new TicketPartAddDialog(
            selected.Id,
            inStockParts,
            async (hardwarePartId, quantity) =>
            {
                await using var actionScope = _scopeFactory.CreateAsyncScope();
                var ticketService = actionScope.ServiceProvider.GetRequiredService<ITicketService>();
                return await ticketService.AddPartToTicketAsync(selected.Id, hardwarePartId, quantity);
            });

        if (dialog.ShowDialog(this) == DialogResult.OK)
        {
            _detailTabs.SelectedTabPage = _tabUsedParts;
            await LoadTicketsAsync(selectTicketId: selected.Id);
        }
    }

    private async Task RemoveSelectedTicketPartAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selectedTicket = GetFocusedTicket();
        var selectedPartRow = GetFocusedTicketPartRow();

        if (selectedTicket is null || selectedPartRow is null)
        {
            UiDisplayHelper.ShowWarning(
                this,
                "Çıkarmak için alt paneldeki 'Kullanılan Parçalar' sekmesinden bir parça seçin.");
            return;
        }

        if (TicketStatusWorkflow.IsTerminal(selectedTicket.Status))
        {
            UiDisplayHelper.ShowWarning(
                this,
                $"'{UiDisplayHelper.GetTicketStatusLabel(selectedTicket.Status)}' durumundaki kapanmış bir servis kaydından parça çıkarılamaz.");
            return;
        }

        if (!UiDisplayHelper.Confirm(
                this,
                $"'{selectedPartRow.PartDisplay}' ({selectedPartRow.Quantity} adet) kaydını servis fişinden çıkarıp stoğa iade etmek istiyor musunuz?",
                "Parça İade Onayı"))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

        var result = await ticketService.RemovePartFromTicketAsync(selectedPartRow.Id);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        _detailTabs.SelectedTabPage = _tabUsedParts;
        await LoadTicketsAsync(selectTicketId: selectedTicket.Id);
    }

    private async Task AnalyzeSelectedTicketFaultAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "AI arıza analizi için lütfen listeden bir servis kaydı seçin.");
            return;
        }

        var deviceType = selected.Device?.DeviceType ?? DeviceType.Other;
        var brandModel = selected.Device is null
            ? "Bilinmeyen Cihaz"
            : $"{selected.Device.Brand} {selected.Device.Model}";

        _isBusy = true;
        var originalCaption = _btnAiTriage.Text;
        _btnAiTriage.Text = "Analiz Ediliyor...";
        SetToolbarEnabled(false);
        UseWaitCursor = true;

        ServiceResult<AiFaultTriageResult> triageResult;
        try
        {
            await using var aiScope = _scopeFactory.CreateAsyncScope();
            var aiService = aiScope.ServiceProvider.GetRequiredService<IAiService>();
            triageResult = await aiService.TriageFaultAsync(deviceType, brandModel, selected.FaultDescription);
        }
        catch (Exception ex)
        {
            triageResult = ServiceResult<AiFaultTriageResult>.Fail($"AI analizi sırasında hata oluştu: {ex.Message}");
        }
        finally
        {
            _isBusy = false;
            if (!IsDisposed)
            {
                _btnAiTriage.Text = originalCaption;
                UseWaitCursor = false;
                SetToolbarEnabled(true);
            }
        }

        if (IsDisposed)
        {
            return;
        }

        if (!triageResult.IsSuccess || triageResult.Data is null)
        {
            UiDisplayHelper.ShowError(this, triageResult.ErrorMessage);
            return;
        }

        var canEditTicket = !TicketStatusWorkflow.IsTerminal(selected.Status);
        using var dialog = new AiFaultTriageDialog(
            selected.Id,
            $"{brandModel} ({UiDisplayHelper.GetDeviceTypeLabel(deviceType)})",
            selected.FaultDescription,
            canEditTicket,
            triageResult.Data,
            async appendedSummary =>
            {
                var mergedDiagnosis = string.IsNullOrWhiteSpace(selected.DiagnosisNotes)
                    ? appendedSummary
                    : $"{selected.DiagnosisNotes.Trim()}{Environment.NewLine}{appendedSummary}";

                await using var updateScope = _scopeFactory.CreateAsyncScope();
                var ticketService = updateScope.ServiceProvider.GetRequiredService<ITicketService>();

                return await ticketService.UpdateTicketDetailsAsync(
                    selected.Id,
                    selected.TechnicianId,
                    selected.FaultDescription,
                    mergedDiagnosis,
                    selected.EstimatedCost,
                    selected.FinalCost);
            });

        dialog.ShowDialog(this);
        if (dialog.AppliedToTicket)
        {
            await LoadTicketsAsync(selectTicketId: selected.Id);
        }
    }

    private async Task GenerateCustomerMessageForSelectedTicketAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Müşteri mesajı oluşturmak için lütfen listeden bir servis kaydı seçin.");
            return;
        }

        var customerName = selected.Device?.Customer?.FullName ?? "Değerli Müşterimiz";
        var customerPhone = selected.Device?.Customer?.Phone ?? "—";
        var deviceSummary = selected.Device is null
            ? "Cihazınız"
            : $"{selected.Device.Brand} {selected.Device.Model}";
        var cost = selected.FinalCost ?? (selected.EstimatedCost > 0m ? selected.EstimatedCost : null);

        _isBusy = true;
        var originalCaption = _btnCustomerMessage.Text;
        _btnCustomerMessage.Text = "Hazırlanıyor...";
        SetToolbarEnabled(false);
        UseWaitCursor = true;

        ServiceResult<AiCustomerMessageDraft> draftResult;
        try
        {
            await using var aiScope = _scopeFactory.CreateAsyncScope();
            var aiService = aiScope.ServiceProvider.GetRequiredService<IAiService>();
            draftResult = await aiService.GenerateCustomerMessageAsync(
                customerName,
                deviceSummary,
                selected.Status,
                selected.DiagnosisNotes,
                cost);
        }
        catch (Exception ex)
        {
            draftResult = ServiceResult<AiCustomerMessageDraft>.Fail($"Müşteri mesajı oluşturulurken hata oluştu: {ex.Message}");
        }
        finally
        {
            _isBusy = false;
            if (!IsDisposed)
            {
                _btnCustomerMessage.Text = originalCaption;
                UseWaitCursor = false;
                SetToolbarEnabled(true);
            }
        }

        if (IsDisposed)
        {
            return;
        }

        if (!draftResult.IsSuccess || draftResult.Data is null)
        {
            UiDisplayHelper.ShowError(this, draftResult.ErrorMessage);
            return;
        }

        using var dialog = new CustomerMessageDialog(
            selected.Id,
            $"{customerName} ({customerPhone}) — {deviceSummary}",
            draftResult.Data);
        dialog.ShowDialog(this);
    }

    private async Task PrintSelectedTicketReceiptAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedTicket();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Servis fişi yazdırmak için lütfen listeden bir servis kaydı seçin.");
            return;
        }

        try
        {
            UseWaitCursor = true;
            await using var scope = _scopeFactory.CreateAsyncScope();
            var ticketService = scope.ServiceProvider.GetRequiredService<ITicketService>();

            var fullResult = await ticketService.GetTicketByIdAsync(selected.Id);
            UseWaitCursor = false;

            if (!fullResult.IsSuccess || fullResult.Data is null)
            {
                UiDisplayHelper.ShowError(this, fullResult.ErrorMessage);
                return;
            }

            using var report = new ServiceReceiptReport(fullResult.Data);
            using var printTool = new ReportPrintTool(report);
            printTool.ShowPreviewDialog(FindForm(), DevExpress.LookAndFeel.UserLookAndFeel.Default);
        }
        catch (Exception ex)
        {
            UseWaitCursor = false;
            UiDisplayHelper.ShowError(this, $"Servis fişi önizlemesi açılırken hata oluştu: {ex.Message}");
        }
    }

    private void SetToolbarEnabled(bool enabled)
    {
        _lkpStatusFilter.Enabled = enabled;
        _btnNewTicket.Enabled = enabled;
        _btnUpdateStatus.Enabled = enabled;
        _btnAddPart.Enabled = enabled;
        _btnRemovePart.Enabled = enabled;
        _btnAiTriage.Enabled = enabled;
        _btnCustomerMessage.Enabled = enabled;
        _btnPrintReceipt.Enabled = enabled;
        _btnRefresh.Enabled = enabled;
    }

    private sealed record StatusFilterOption(int Code, string Caption);

    private sealed class TicketRow
    {
        public int Id { get; init; }
        public string CustomerName { get; init; } = string.Empty;
        public string DeviceName { get; init; } = string.Empty;
        public string SerialNumber { get; init; } = string.Empty;
        public string TechnicianName { get; init; } = string.Empty;
        public string StatusText { get; init; } = string.Empty;
        public string FaultDescription { get; init; } = string.Empty;
        public string DiagnosisNotes { get; init; } = string.Empty;
        public decimal EstimatedCost { get; init; }
        public decimal? FinalCost { get; init; }
        public DateTime CreatedAtLocal { get; init; }
        public DateTime? CompletedAtLocal { get; init; }
    }

    private sealed class TicketPartRow
    {
        public int Id { get; init; }
        public string CategoryText { get; init; } = string.Empty;
        public string PartDisplay { get; init; } = string.Empty;
        public string SpecSummary { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
        public decimal LineTotal { get; init; }
    }

    private sealed class StatusLogRow
    {
        public DateTime ChangedAtLocal { get; init; }
        public string OldStatusText { get; init; } = string.Empty;
        public string NewStatusText { get; init; } = string.Empty;
        public string Note { get; init; } = string.Empty;
    }
}
