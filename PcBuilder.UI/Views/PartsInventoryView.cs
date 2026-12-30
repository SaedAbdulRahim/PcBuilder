using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Dialogs;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Views;

/// <summary>
/// Hardware parts inventory management view featuring polymorphic <c>GetSpecSummary()</c> display,
/// category &amp; find-panel search filtering, low-stock conditional formatting (<c>StockQuantity &lt;= 3</c>),
/// encapsulated stock delta updates, and 1-click Excel/PDF export with WXI polish.
/// </summary>
public sealed class PartsInventoryView : XtraUserControl
{
    private const int AllCategoriesFilterValue = -1;
    private const int LowStockThreshold = 3;

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly LookUpEdit _lkpCategoryFilter;
    private readonly SimpleButton _btnNewPart;
    private readonly SimpleButton _btnEditPart;
    private readonly SimpleButton _btnAdjustStock;
    private readonly SimpleButton _btnDeletePart;
    private readonly SimpleButton _btnRefresh;
    private readonly SimpleButton _btnExportExcel;
    private readonly SimpleButton _btnExportPdf;

    private readonly GroupControl _grpInventory;
    private readonly GridControl _gridParts;
    private readonly GridView _viewParts;

    private List<HardwarePart> _parts = new();
    private bool _isBusy;
    private bool _suppressFilterEvent;

    public PartsInventoryView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        var pageHeader = UiThemeHelper.CreatePageHeader(
            "Parça Stok & Envanter",
            "Donanım bileşenleri kataloğu, kritik stok takibi ve tek tıkla Excel / PDF raporlama");

        // Top Toolbar Panel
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

        var lblCategory = new LabelControl
        {
            Text = "Kategori:",
            Margin = new Padding(2, 9, 6, 0)
        };

        _lkpCategoryFilter = new LookUpEdit
        {
            Width = 175,
            Margin = new Padding(0, 3, 14, 0)
        };
        ConfigureCategoryFilter();

        _btnNewPart = CreateToolbarButton("Yeni Parça", 108);
        UiThemeHelper.StylePrimaryButton(_btnNewPart);

        _btnEditPart = CreateToolbarButton("Düzenle", 90);
        _btnAdjustStock = CreateToolbarButton("Stok Güncelle", 118);

        _btnDeletePart = CreateToolbarButton("Sil", 78);
        UiThemeHelper.StyleDangerButton(_btnDeletePart);

        _btnRefresh = CreateToolbarButton("Yenile", 86);
        _btnExportExcel = CreateToolbarButton("Excel'e Aktar", 114);
        _btnExportPdf = CreateToolbarButton("PDF'e Aktar", 108);

        _btnNewPart.Click += async (_, _) => await CreatePartAsync();
        _btnEditPart.Click += async (_, _) => await EditSelectedPartAsync();
        _btnAdjustStock.Click += async (_, _) => await AdjustSelectedPartStockAsync();
        _btnDeletePart.Click += async (_, _) => await DeleteSelectedPartAsync();
        _btnRefresh.Click += async (_, _) => await LoadPartsAsync();
        _btnExportExcel.Click += (_, _) => ExportToExcel();
        _btnExportPdf.Click += (_, _) => ExportToPdf();

        toolbarFlow.Controls.AddRange(new Control[]
        {
            lblCategory,
            _lkpCategoryFilter,
            _btnNewPart,
            _btnEditPart,
            _btnAdjustStock,
            _btnDeletePart,
            _btnRefresh,
            _btnExportExcel,
            _btnExportPdf
        });

        toolbarPanel.Controls.Add(toolbarFlow);

        // Main Inventory Grid
        _grpInventory = new GroupControl
        {
            Text = "Donanım Parçaları ve Stok Envanteri",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _gridParts = new GridControl { Dock = DockStyle.Fill };
        _viewParts = new GridView(_gridParts);
        _gridParts.MainView = _viewParts;

        UiThemeHelper.ApplyModernGridStyle(_viewParts, showAutoFilterRow: true, columnAutoWidth: false);
        _viewParts.OptionsFind.AlwaysVisible = true;
        _viewParts.OptionsFind.FindNullPrompt = "Marka, model veya teknik özellik ara...";
        _viewParts.DoubleClick += async (_, _) => await EditSelectedPartAsync();

        ConfigureInventoryColumnsAndFormatRules();

        _grpInventory.Controls.Add(_gridParts);

        Controls.Add(_grpInventory);
        Controls.Add(toolbarPanel);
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
        await LoadPartsAsync();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            ApplyLowStockFormatRuleForCurrentTheme();
            _viewParts.RefreshData();
        }
    }

    private static SimpleButton CreateToolbarButton(string caption, int width)
    {
        return new SimpleButton
        {
            Text = caption,
            Width = width,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0)
        };
    }

    private void ConfigureCategoryFilter()
    {
        var items = new List<CategoryFilterOption>
        {
            new(AllCategoriesFilterValue, "Tümü")
        };

        foreach (var category in Enum.GetValues<PartCategory>())
        {
            items.Add(new CategoryFilterOption((int)category, UiDisplayHelper.GetPartCategoryLabel(category)));
        }

        _suppressFilterEvent = true;
        _lkpCategoryFilter.Properties.DataSource = items;
        _lkpCategoryFilter.Properties.DisplayMember = nameof(CategoryFilterOption.Caption);
        _lkpCategoryFilter.Properties.ValueMember = nameof(CategoryFilterOption.Code);
        _lkpCategoryFilter.Properties.ShowHeader = false;
        _lkpCategoryFilter.Properties.Columns.Add(new LookUpColumnInfo(nameof(CategoryFilterOption.Caption), "Kategori"));
        _lkpCategoryFilter.EditValue = AllCategoriesFilterValue;
        _suppressFilterEvent = false;

        _lkpCategoryFilter.EditValueChanged += async (_, _) =>
        {
            if (!_suppressFilterEvent)
            {
                await LoadPartsAsync();
            }
        };
    }

    private PartCategory? GetSelectedCategoryFilter()
    {
        if (_lkpCategoryFilter.EditValue is int code && code >= 0)
        {
            return (PartCategory)code;
        }

        return null;
    }

    private void ConfigureInventoryColumnsAndFormatRules()
    {
        _viewParts.Columns.Clear();

        AddColumn(nameof(PartRow.CategoryText), "Kategori", 145);
        AddColumn(nameof(PartRow.Brand), "Marka", 125);
        AddColumn(nameof(PartRow.Name), "Model/Ad", 230);
        AddColumn(nameof(PartRow.SpecSummary), "Özellikler", 250);

        var colPrice = AddColumn(nameof(PartRow.Price), "Fiyat (TL)", 130);
        colPrice.DisplayFormat.FormatType = FormatType.Numeric;
        colPrice.DisplayFormat.FormatString = "N2";

        AddColumn(nameof(PartRow.StockQuantity), "Stok", 85);
        AddColumn(nameof(PartRow.StockStatusText), "Durum", 140);

        ApplyLowStockFormatRuleForCurrentTheme();
    }

    private void ApplyLowStockFormatRuleForCurrentTheme()
    {
        _viewParts.FormatRules.Clear();
        var colStock = _viewParts.Columns[nameof(PartRow.StockQuantity)];
        if (colStock is null)
        {
            return;
        }

        var dark = UiThemeHelper.IsDarkMode;
        var lowStockCondition = new FormatConditionRuleValue
        {
            Condition = FormatCondition.LessOrEqual,
            Value1 = LowStockThreshold
        };
        lowStockCondition.Appearance.BackColor = dark
            ? Color.FromArgb(127, 29, 29)
            : Color.FromArgb(254, 226, 226);
        lowStockCondition.Appearance.ForeColor = dark
            ? Color.FromArgb(254, 202, 202)
            : Color.FromArgb(153, 27, 27);
        lowStockCondition.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        lowStockCondition.Appearance.Options.UseBackColor = true;
        lowStockCondition.Appearance.Options.UseForeColor = true;
        lowStockCondition.Appearance.Options.UseFont = true;

        _viewParts.FormatRules.Add(new GridFormatRule
        {
            Name = "LowStockRowRule",
            Description = "Kritik stok uyarısı (Stok <= 3)",
            Column = colStock,
            ApplyToRow = true,
            Rule = lowStockCondition,
            Enabled = true
        });
    }

    private GridColumn AddColumn(string fieldName, string caption, int minWidth)
    {
        var col = _viewParts.Columns.AddVisible(fieldName, caption);
        col.MinWidth = minWidth;
        col.Width = minWidth;
        return col;
    }

    private HardwarePart? GetFocusedPart()
    {
        if (_viewParts.GetFocusedRow() is not PartRow row)
        {
            return null;
        }

        return _parts.FirstOrDefault(p => p.Id == row.Id);
    }

    private async Task LoadPartsAsync(int? selectPartId = null)
    {
        if (_isBusy || IsDisposed)
        {
            return;
        }

        _isBusy = true;
        SetToolbarEnabled(false);

        try
        {
            var previousId = selectPartId ?? GetFocusedPart()?.Id;
            var categoryFilter = GetSelectedCategoryFilter();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

            var result = await partService.GetAllPartsAsync(categoryFilter);
            if (IsDisposed)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            _parts = result.Data;

            var rows = _parts
                .Select(p => new PartRow
                {
                    Id = p.Id,
                    CategoryText = UiDisplayHelper.GetPartCategoryLabel(p.Category),
                    Brand = p.Brand,
                    Name = p.Name,
                    SpecSummary = p.GetSpecSummary(),
                    Price = p.Price,
                    StockQuantity = p.StockQuantity,
                    StockStatusText = GetStockStatusLabel(p.StockQuantity)
                })
                .ToList();

            var lowCount = _parts.Count(p => p.IsLowStock(LowStockThreshold));
            _grpInventory.Text = $"Donanım Parçaları ve Stok Envanteri ({rows.Count} Parça, {lowCount} Kritik Stok)";

            _gridParts.DataSource = rows;
            UiThemeHelper.AutoFitGridColumns(_viewParts);

            if (previousId.HasValue)
            {
                var handle = _viewParts.LocateByValue(nameof(PartRow.Id), previousId.Value);
                if (handle >= 0)
                {
                    _viewParts.FocusedRowHandle = handle;
                }
            }
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Parça envanteri yüklenirken hata oluştu: {ex.Message}");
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

    private static string GetStockStatusLabel(int stockQuantity)
    {
        if (stockQuantity <= 0)
        {
            return "Stokta Yok";
        }

        return stockQuantity <= LowStockThreshold
            ? "Kritik Stok"
            : "Stokta Mevcut";
    }

    private async Task CreatePartAsync()
    {
        if (_isBusy)
        {
            return;
        }

        using var dialog = new PartEditDialog();
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultPart is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

        var result = await partService.CreatePartAsync(dialog.ResultPart);
        if (!result.IsSuccess || result.Data is null)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadPartsAsync(selectPartId: result.Data.Id);
    }

    private async Task EditSelectedPartAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedPart();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen düzenlemek için listeden bir parça seçin.");
            return;
        }

        using var dialog = new PartEditDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultPart is null)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

        var result = await partService.UpdatePartAsync(dialog.ResultPart, dialog.TargetStockQuantity);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadPartsAsync(selectPartId: selected.Id);
    }

    private async Task AdjustSelectedPartStockAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedPart();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen stok güncellemek için listeden bir parça seçin.");
            return;
        }

        using var dialog = new PartStockAdjustDialog(selected);
        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.QuantityDelta == 0)
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

        var result = await partService.AdjustStockAsync(selected.Id, dialog.QuantityDelta);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadPartsAsync(selectPartId: selected.Id);
    }

    private async Task DeleteSelectedPartAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selected = GetFocusedPart();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen silmek için listeden bir parça seçin.");
            return;
        }

        if (!UiDisplayHelper.Confirm(
                this,
                $"'{selected.Brand} {selected.Name}' parçasını envanterden silmek istediğinize emin misiniz?",
                "Parça Silme Onayı"))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

        var result = await partService.DeletePartAsync(selected.Id);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadPartsAsync();
    }

    private void ExportToExcel()
    {
        using var saveDialog = new SaveFileDialog
        {
            Title = "Envanter Listesini Excel Olarak Kaydet",
            Filter = "Excel Dosyası (*.xlsx)|*.xlsx",
            FileName = $"Parca_Stok_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.xlsx"
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridParts.ExportToXlsx(saveDialog.FileName);
            UiDisplayHelper.ShowInfo(
                this,
                $"Envanter listesi başarıyla Excel dosyasına aktarıldı:\n\n{saveDialog.FileName}",
                "Excel'e Aktarma Başarılı");
        }
        catch (Exception ex)
        {
            UiDisplayHelper.ShowError(this, $"Excel dosyası oluşturulurken hata oluştu: {ex.Message}");
        }
    }

    private void ExportToPdf()
    {
        using var saveDialog = new SaveFileDialog
        {
            Title = "Envanter Listesini PDF Olarak Kaydet",
            Filter = "PDF Dosyası (*.pdf)|*.pdf",
            FileName = $"Parca_Stok_Listesi_{DateTime.Now:yyyyMMdd_HHmm}.pdf"
        };

        if (saveDialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            _gridParts.ExportToPdf(saveDialog.FileName);
            UiDisplayHelper.ShowInfo(
                this,
                $"Envanter listesi başarıyla PDF dosyasına aktarıldı:\n\n{saveDialog.FileName}",
                "PDF'e Aktarma Başarılı");
        }
        catch (Exception ex)
        {
            UiDisplayHelper.ShowError(this, $"PDF dosyası oluşturulurken hata oluştu: {ex.Message}");
        }
    }

    private void SetToolbarEnabled(bool enabled)
    {
        _lkpCategoryFilter.Enabled = enabled;
        _btnNewPart.Enabled = enabled;
        _btnEditPart.Enabled = enabled;
        _btnAdjustStock.Enabled = enabled;
        _btnDeletePart.Enabled = enabled;
        _btnRefresh.Enabled = enabled;
        _btnExportExcel.Enabled = enabled;
        _btnExportPdf.Enabled = enabled;
    }

    private sealed record CategoryFilterOption(int Code, string Caption);

    private sealed class PartRow
    {
        public int Id { get; init; }
        public string CategoryText { get; init; } = string.Empty;
        public string Brand { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public string SpecSummary { get; init; } = string.Empty;
        public decimal Price { get; init; }
        public int StockQuantity { get; init; }
        public string StockStatusText { get; init; } = string.Empty;
    }
}
