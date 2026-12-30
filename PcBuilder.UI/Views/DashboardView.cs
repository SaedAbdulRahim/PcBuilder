using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Views;

/// <summary>
/// Main dashboard view displaying 4 live KPI tiles, recent repair tickets, and reserved layout space for Phase 8 charts.
/// </summary>
public sealed class DashboardView : XtraUserControl
{
    private readonly IServiceScopeFactory _scopeFactory;

    private readonly SimpleButton _btnRefresh;
    private readonly TileItemElement _valOpenTickets;
    private readonly TileItemElement _valReadyDevices;
    private readonly TileItemElement _valTotalCustomers;
    private readonly TileItemElement _valLowStock;
    private readonly GridControl _gridRecentTickets;
    private readonly GridView _viewRecentTickets;
    private readonly SplitContainerControl _bottomSplit;

    private bool _isLoading;

    public DashboardView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        // Top Header Panel
        var headerPanel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 46,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.NoBorder
        };

        var lblHeader = new LabelControl
        {
            Text = "Genel Bakış ve Teknik Servis Özeti",
            Location = new Point(4, 10)
        };
        lblHeader.Appearance.Font = new Font("Segoe UI", 13F, FontStyle.Bold);

        _btnRefresh = new SimpleButton
        {
            Text = "Yenile",
            Width = 100,
            Height = 32,
            Anchor = AnchorStyles.Top | AnchorStyles.Right,
            Location = new Point(headerPanel.Width - 104, 6)
        };
        _btnRefresh.Click += async (_, _) => await LoadDashboardAsync();

        headerPanel.Controls.Add(lblHeader);
        headerPanel.Controls.Add(_btnRefresh);

        // KPI TileControl Row
        var tileControl = new TileControl
        {
            Dock = DockStyle.Top,
            Height = 148,
            Orientation = Orientation.Horizontal,
            AllowDrag = false,
            ItemSize = 112,
            IndentBetweenItems = 16,
            Padding = new Padding(4, 8, 4, 8),
            BackColor = Color.Transparent
        };

        var kpiGroup = new TileGroup();
        kpiGroup.Items.Add(CreateKpiTile("Açık Servisler", Color.FromArgb(37, 99, 235), out _valOpenTickets));
        kpiGroup.Items.Add(CreateKpiTile("Hazır Cihazlar", Color.FromArgb(22, 163, 74), out _valReadyDevices));
        kpiGroup.Items.Add(CreateKpiTile("Toplam Müşteri", Color.FromArgb(13, 148, 136), out _valTotalCustomers));
        kpiGroup.Items.Add(CreateKpiTile("Kritik Stok", Color.FromArgb(220, 38, 38), out _valLowStock));
        tileControl.Groups.Add(kpiGroup);

        // Bottom Split Area (Left: Recent Repair Tickets Grid, Right: Reserved space for Phase 8 ChartControl)
        _bottomSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = true,
            SplitterPosition = 780
        };
        _bottomSplit.SizeChanged += (_, _) =>
        {
            if (_bottomSplit.Width > 450)
            {
                _bottomSplit.SplitterPosition = (int)(_bottomSplit.Width * 0.68);
            }
        };

        var grpRecent = new GroupControl
        {
            Text = "Son Servis Kayıtları",
            Dock = DockStyle.Fill,
            Padding = new Padding(6)
        };

        _gridRecentTickets = new GridControl { Dock = DockStyle.Fill };
        _viewRecentTickets = new GridView(_gridRecentTickets);
        _gridRecentTickets.MainView = _viewRecentTickets;
        UiDisplayHelper.ConfigureReadOnlyGrid(_viewRecentTickets);
        ConfigureRecentTicketColumns();
        grpRecent.Controls.Add(_gridRecentTickets);

        var grpChartPlaceholder = new GroupControl
        {
            Text = "Servis Durum Dağılımı",
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };

        var lblChartPlaceholder = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            AllowHtmlString = true,
            Text = "<b>İstatistik Grafiği Alanı</b><br><br><color=gray>Faz 8'de ChartControl ile servis durum<br>ve kategori dağılımı burada gösterilecek.</color>"
        };
        lblChartPlaceholder.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        lblChartPlaceholder.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        grpChartPlaceholder.Controls.Add(lblChartPlaceholder);

        _bottomSplit.Panel1.Controls.Add(grpRecent);
        _bottomSplit.Panel2.Controls.Add(grpChartPlaceholder);

        // Add controls in WinForms docking order (Fill first, then Top controls bottom-up)
        Controls.Add(_bottomSplit);
        Controls.Add(tileControl);
        Controls.Add(headerPanel);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadDashboardAsync();
    }

    private static TileItem CreateKpiTile(string title, Color accentColor, out TileItemElement valueElement)
    {
        var tile = new TileItem
        {
            ItemSize = TileItemSize.Wide
        };
        tile.AppearanceItem.Normal.BackColor = accentColor;
        tile.AppearanceItem.Normal.ForeColor = Color.White;
        tile.AppearanceItem.Normal.BorderColor = accentColor;
        tile.AppearanceItem.Normal.Options.UseBackColor = true;
        tile.AppearanceItem.Normal.Options.UseForeColor = true;
        tile.AppearanceItem.Normal.Options.UseBorderColor = true;

        var titleElement = new TileItemElement
        {
            Text = title,
            TextAlignment = TileItemContentAlignment.TopLeft
        };
        titleElement.Appearance.Normal.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
        titleElement.Appearance.Normal.ForeColor = Color.White;
        titleElement.Appearance.Normal.Options.UseFont = true;
        titleElement.Appearance.Normal.Options.UseForeColor = true;

        valueElement = new TileItemElement
        {
            Text = "—",
            TextAlignment = TileItemContentAlignment.BottomRight
        };
        valueElement.Appearance.Normal.Font = new Font("Segoe UI", 24F, FontStyle.Bold);
        valueElement.Appearance.Normal.ForeColor = Color.White;
        valueElement.Appearance.Normal.Options.UseFont = true;
        valueElement.Appearance.Normal.Options.UseForeColor = true;

        tile.Elements.Add(titleElement);
        tile.Elements.Add(valueElement);
        return tile;
    }

    private void ConfigureRecentTicketColumns()
    {
        _viewRecentTickets.Columns.Clear();

        AddColumn(nameof(RecentTicketRow.Id), "Kayıt No", 75);
        AddColumn(nameof(RecentTicketRow.CustomerName), "Müşteri", 140);
        AddColumn(nameof(RecentTicketRow.DeviceDisplay), "Cihaz", 170);
        AddColumn(nameof(RecentTicketRow.StatusText), "Durum", 135);
        AddColumn(nameof(RecentTicketRow.TechnicianName), "Teknisyen", 130);
        AddColumn(nameof(RecentTicketRow.FaultDescription), "Arıza Özeti", 210);

        var colCost = AddColumn(nameof(RecentTicketRow.EstimatedCost), "Tahmini Tutar (₺)", 120);
        colCost.DisplayFormat.FormatType = FormatType.Numeric;
        colCost.DisplayFormat.FormatString = "N2";

        var colDate = AddColumn(nameof(RecentTicketRow.CreatedAtLocal), "Kayıt Tarihi", 125);
        colDate.DisplayFormat.FormatType = FormatType.DateTime;
        colDate.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
    }

    private GridColumn AddColumn(string fieldName, string caption, int width)
    {
        var column = _viewRecentTickets.Columns.AddVisible(fieldName, caption);
        column.Width = width;
        return column;
    }

    private async Task LoadDashboardAsync()
    {
        if (_isLoading || IsDisposed)
        {
            return;
        }

        _isLoading = true;
        _btnRefresh.Enabled = false;

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var dashboardService = scope.ServiceProvider.GetRequiredService<IDashboardService>();

            var result = await dashboardService.GetDashboardSummaryAsync(recentTicketLimit: 12);
            if (IsDisposed)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            var summary = result.Data;
            _valOpenTickets.Text = summary.OpenTicketsCount.ToString();
            _valReadyDevices.Text = summary.ReadyTicketsCount.ToString();
            _valTotalCustomers.Text = summary.TotalCustomersCount.ToString();
            _valLowStock.Text = summary.LowStockPartsCount.ToString();

            var rows = summary.RecentTickets
                .Select(t => new RecentTicketRow
                {
                    Id = t.Id,
                    CustomerName = t.Device?.Customer?.FullName ?? "—",
                    DeviceDisplay = t.Device is null ? "—" : $"{t.Device.Brand} {t.Device.Model}",
                    TechnicianName = t.Technician?.FullName ?? "Atanmadı",
                    StatusText = UiDisplayHelper.GetTicketStatusLabel(t.Status),
                    FaultDescription = t.FaultDescription,
                    EstimatedCost = t.FinalCost ?? t.EstimatedCost,
                    CreatedAtLocal = t.CreatedAt.ToLocalTime()
                })
                .ToList();

            _gridRecentTickets.DataSource = rows;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Gösterge paneli yenilenirken hata oluştu: {ex.Message}");
            }
        }
        finally
        {
            _isLoading = false;
            if (!IsDisposed)
            {
                _btnRefresh.Enabled = true;
            }
        }
    }

    private sealed class RecentTicketRow
    {
        public int Id { get; init; }
        public string CustomerName { get; init; } = string.Empty;
        public string DeviceDisplay { get; init; } = string.Empty;
        public string TechnicianName { get; init; } = string.Empty;
        public string StatusText { get; init; } = string.Empty;
        public string FaultDescription { get; init; } = string.Empty;
        public decimal EstimatedCost { get; init; }
        public DateTime CreatedAtLocal { get; init; }
    }
}
