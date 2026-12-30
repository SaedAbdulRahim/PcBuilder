using DevExpress.Utils;
using DevExpress.XtraCharts;
using DevExpress.XtraEditors;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Services;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Views;

/// <summary>
/// Main dashboard view displaying 4 accent KPI tiles, recent repair tickets with soft status badges,
/// and a live DevExpress <see cref="ChartControl"/> Doughnut chart of repair ticket status distribution.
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
    private readonly ChartControl _statusChart;
    private readonly Series _statusSeries;
    private readonly SplitContainerControl _bottomSplit;

    private bool _isLoading;

    public DashboardView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        _btnRefresh = new SimpleButton
        {
            Text = "Yenile",
            Width = 108,
            Height = 34
        };
        UiThemeHelper.StylePrimaryButton(_btnRefresh);
        _btnRefresh.Click += async (_, _) => await LoadDashboardAsync();

        var pageHeader = UiThemeHelper.CreatePageHeader(
            "Genel Bakış",
            "Teknik servis operasyonları, kritik stok uyarıları ve durum dağılım özeti",
            _btnRefresh);

        // KPI TileControl Row
        var tileControl = new TileControl
        {
            Dock = DockStyle.Top,
            Height = 152,
            Orientation = Orientation.Horizontal,
            AllowDrag = false,
            ItemSize = 118,
            IndentBetweenItems = 18,
            Padding = new Padding(2, 6, 2, 10),
            BackColor = Color.Transparent
        };

        var kpiGroup = new TileGroup();
        kpiGroup.Items.Add(CreateKpiTile(
            "AÇIK SERVİSLER",
            "İşlemdeki aktif kayıtlar",
            Color.FromArgb(37, 99, 235),
            Color.FromArgb(191, 219, 254),
            out _valOpenTickets));

        kpiGroup.Items.Add(CreateKpiTile(
            "HAZIR CİHAZLAR",
            "Müşteri teslimi bekleyen",
            Color.FromArgb(22, 163, 74),
            Color.FromArgb(187, 247, 208),
            out _valReadyDevices));

        kpiGroup.Items.Add(CreateKpiTile(
            "TOPLAM MÜŞTERİ",
            "Kayıtlı aktif müşteri",
            Color.FromArgb(13, 148, 136),
            Color.FromArgb(153, 246, 228),
            out _valTotalCustomers));

        kpiGroup.Items.Add(CreateKpiTile(
            "KRİTİK STOK",
            "Stok adedi ≤ 3 olan parça",
            Color.FromArgb(220, 38, 38),
            Color.FromArgb(254, 202, 202),
            out _valLowStock));

        tileControl.Groups.Add(kpiGroup);

        // Bottom Split Area (Left: Recent Repair Tickets Grid, Right: Servis Durum Dağılımı ChartControl)
        _bottomSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = true,
            SplitterPosition = 740
        };
        _bottomSplit.SizeChanged += (_, _) =>
        {
            if (_bottomSplit.Width > 500)
            {
                _bottomSplit.SplitterPosition = (int)(_bottomSplit.Width * 0.64);
            }
        };

        var grpRecent = new GroupControl
        {
            Text = "Son Servis Kayıtları",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _gridRecentTickets = new GridControl { Dock = DockStyle.Fill };
        _viewRecentTickets = new GridView(_gridRecentTickets);
        _gridRecentTickets.MainView = _viewRecentTickets;
        UiThemeHelper.ApplyModernGridStyle(_viewRecentTickets);
        ConfigureRecentTicketColumns();
        UiThemeHelper.ApplyStatusCellStyling(_viewRecentTickets, nameof(RecentTicketRow.StatusText));
        grpRecent.Controls.Add(_gridRecentTickets);

        var grpChart = new GroupControl
        {
            Text = "Servis Durum Dağılımı",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _statusChart = new ChartControl
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent
        };
        _statusChart.BorderOptions.Visibility = DefaultBoolean.False;
        _statusChart.ToolTipEnabled = DefaultBoolean.True;
        _statusChart.Legend.Visibility = DefaultBoolean.True;
        _statusChart.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Center;
        _statusChart.Legend.AlignmentVertical = LegendAlignmentVertical.BottomOutside;
        _statusChart.Legend.Direction = LegendDirection.LeftToRight;
        _statusChart.Legend.Font = new Font("Segoe UI", 8.75F, FontStyle.Regular);
        _statusChart.Legend.BackColor = Color.Transparent;
        _statusChart.Legend.Border.Visibility = DefaultBoolean.False;

        _statusSeries = new Series("Servis Durumları", ViewType.Doughnut)
        {
            LabelsVisibility = DefaultBoolean.True,
            LegendTextPattern = "{A} ({V:F0})",
            ToolTipPointPattern = "{A}: {V:F0} kayıt ({VP:P0})"
        };
        _statusSeries.Label.TextPattern = "{V:F0}";
        _statusSeries.Label.Font = new Font("Segoe UI", 9F, FontStyle.Bold);

        if (_statusSeries.View is DoughnutSeriesView doughnutView)
        {
            doughnutView.HoleRadiusPercent = 52;
            doughnutView.ExplodeMode = PieExplodeMode.None;
        }

        _statusChart.Series.Add(_statusSeries);
        _statusChart.CustomDrawSeriesPoint += OnCustomDrawChartPoint;
        grpChart.Controls.Add(_statusChart);

        _bottomSplit.Panel1.Controls.Add(grpRecent);
        _bottomSplit.Panel2.Controls.Add(grpChart);

        Controls.Add(_bottomSplit);
        Controls.Add(tileControl);
        Controls.Add(pageHeader);

        UiThemeHelper.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            UiThemeHelper.ThemeChanged -= OnThemeChanged;
        }
        base.Dispose(disposing);
    }

    protected override async void OnLoad(EventArgs e)
    {
        base.OnLoad(e);
        await LoadDashboardAsync();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            _viewRecentTickets.RefreshData();
            _statusChart.Refresh();
        }
    }

    private static TileItem CreateKpiTile(
        string title,
        string subtitle,
        Color accentColor,
        Color mutedLabelColor,
        out TileItemElement valueElement)
    {
        var tile = new TileItem
        {
            ItemSize = TileItemSize.Wide,
            Padding = new Padding(14, 12, 14, 12)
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
        titleElement.Appearance.Normal.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        titleElement.Appearance.Normal.ForeColor = Color.White;
        titleElement.Appearance.Normal.Options.UseFont = true;
        titleElement.Appearance.Normal.Options.UseForeColor = true;

        var subtitleElement = new TileItemElement
        {
            Text = subtitle,
            TextAlignment = TileItemContentAlignment.BottomLeft
        };
        subtitleElement.Appearance.Normal.Font = new Font("Segoe UI", 8.25F, FontStyle.Regular);
        subtitleElement.Appearance.Normal.ForeColor = mutedLabelColor;
        subtitleElement.Appearance.Normal.Options.UseFont = true;
        subtitleElement.Appearance.Normal.Options.UseForeColor = true;

        valueElement = new TileItemElement
        {
            Text = "—",
            TextAlignment = TileItemContentAlignment.MiddleRight
        };
        valueElement.Appearance.Normal.Font = new Font("Segoe UI", 26F, FontStyle.Bold);
        valueElement.Appearance.Normal.ForeColor = Color.White;
        valueElement.Appearance.Normal.Options.UseFont = true;
        valueElement.Appearance.Normal.Options.UseForeColor = true;

        tile.Elements.Add(titleElement);
        tile.Elements.Add(subtitleElement);
        tile.Elements.Add(valueElement);
        return tile;
    }

    private static void OnCustomDrawChartPoint(object sender, CustomDrawSeriesPointEventArgs e)
    {
        if (e.SeriesPoint.Tag is TicketStatus status && e.SeriesDrawOptions is PieDrawOptions drawOpts)
        {
            var color = GetChartSliceColor(status);
            drawOpts.Color = color;
            drawOpts.FillStyle.FillMode = FillMode.Solid;
            if (e.LegendDrawOptions is PieDrawOptions legendOpts)
            {
                legendOpts.Color = color;
                legendOpts.FillStyle.FillMode = FillMode.Solid;
            }
        }
    }

    private static Color GetChartSliceColor(TicketStatus status) =>
        status switch
        {
            TicketStatus.Received => Color.FromArgb(100, 116, 139),
            TicketStatus.Diagnosing => Color.FromArgb(99, 102, 241),
            TicketStatus.WaitingForPart => Color.FromArgb(245, 158, 11),
            TicketStatus.Repairing => Color.FromArgb(37, 99, 235),
            TicketStatus.Ready => Color.FromArgb(22, 163, 74),
            TicketStatus.Delivered => Color.FromArgb(13, 148, 136),
            TicketStatus.Cancelled => Color.FromArgb(220, 38, 38),
            _ => Color.FromArgb(107, 114, 128)
        };

    private void ConfigureRecentTicketColumns()
    {
        _viewRecentTickets.Columns.Clear();

        AddColumn(nameof(RecentTicketRow.Id), "Kayıt No", 85);
        AddColumn(nameof(RecentTicketRow.CustomerName), "Müşteri", 140);
        AddColumn(nameof(RecentTicketRow.DeviceDisplay), "Cihaz", 170);
        AddColumn(nameof(RecentTicketRow.StatusText), "Durum", 150);
        AddColumn(nameof(RecentTicketRow.TechnicianName), "Teknisyen", 135);
        AddColumn(nameof(RecentTicketRow.FaultDescription), "Arıza Özeti", 220);

        var colCost = AddColumn(nameof(RecentTicketRow.EstimatedCost), "Tutar (₺)", 115);
        colCost.DisplayFormat.FormatType = FormatType.Numeric;
        colCost.DisplayFormat.FormatString = "N2";

        var colDate = AddColumn(nameof(RecentTicketRow.CreatedAtLocal), "Kayıt Tarihi", 135);
        colDate.DisplayFormat.FormatType = FormatType.DateTime;
        colDate.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
    }

    private GridColumn AddColumn(string fieldName, string caption, int minWidth)
    {
        var column = _viewRecentTickets.Columns.AddVisible(fieldName, caption);
        column.MinWidth = minWidth;
        column.Width = minWidth;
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
            UiThemeHelper.AutoFitGridColumns(_viewRecentTickets);

            PopulateStatusChart(summary.TicketCountsByStatus);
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

    private void PopulateStatusChart(IReadOnlyDictionary<TicketStatus, int> countsByStatus)
    {
        _statusChart.BeginInit();
        try
        {
            _statusSeries.Points.Clear();
            foreach (var status in Enum.GetValues<TicketStatus>())
            {
                var count = countsByStatus.GetValueOrDefault(status, 0);
                if (count <= 0)
                {
                    continue;
                }

                var label = TicketStatusWorkflow.GetStatusLabel(status);
                var point = new SeriesPoint(label, count)
                {
                    Tag = status
                };
                _statusSeries.Points.Add(point);
            }
        }
        finally
        {
            _statusChart.EndInit();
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
