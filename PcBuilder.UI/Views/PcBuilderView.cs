using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using DevExpress.XtraTab;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.Business.AI;
using PcBuilder.Business.Compatibility;
using PcBuilder.Business.Services.Interfaces;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Dialogs;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Views;

/// <summary>
/// PC system configurator view with 7 category dropdowns, instantaneous TL total &amp; Strategy Pattern
/// compatibility evaluation (<see cref="ICompatibilityChecker"/>), AI build advisor integration,
/// and a saved builds management tab with WXI visual polish.
/// </summary>
public sealed class PcBuilderView : XtraUserControl
{
    private const int EmptyPartSelectionId = 0;

    private static readonly (PartCategory Category, string Label)[] PickerCategories =
    {
        (PartCategory.Cpu, "İşlemci"),
        (PartCategory.Motherboard, "Anakart"),
        (PartCategory.Gpu, "Ekran Kartı"),
        (PartCategory.Ram, "RAM"),
        (PartCategory.Storage, "Depolama"),
        (PartCategory.PowerSupply, "Güç Kaynağı"),
        (PartCategory.PcCase, "Kasa")
    };

    private readonly IServiceScopeFactory _scopeFactory;

    private readonly XtraTabControl _tabs;
    private readonly XtraTabPage _tabBuildNew;
    private readonly XtraTabPage _tabSavedBuilds;

    // Tab 1: Yeni Sistem Topla controls
    private readonly Dictionary<PartCategory, LookUpEdit> _categoryPickers = new();
    private readonly SimpleButton _btnClearSelection;
    private readonly SimpleButton _btnSaveBuild;
    private readonly SimpleButton _btnReloadCatalog;
    private readonly SimpleButton _btnAiSuggest;

    private readonly LabelControl _lblSelectedCount;
    private readonly LabelControl _lblTotalPrice;
    private readonly PanelControl _compatibilityBanner;
    private readonly LabelControl _lblCompatibilityBannerText;
    private readonly GridControl _gridIssues;
    private readonly GridView _viewIssues;

    // Tab 2: Kayıtlı Sistemler controls
    private readonly SimpleButton _btnDeleteSavedBuild;
    private readonly SimpleButton _btnRefreshSavedBuilds;
    private readonly GroupControl _grpSavedBuildItems;
    private readonly GridControl _gridSavedBuilds;
    private readonly GridView _viewSavedBuilds;
    private readonly GridControl _gridSavedBuildItems;
    private readonly GridView _viewSavedBuildItems;

    private List<HardwarePart> _inStockCatalog = new();
    private List<SystemBuild> _savedBuilds = new();
    private bool _suppressSelectionEvents;
    private bool _suppressSavedBuildFocusEvents;
    private bool _isBusy;
    private bool _isAiGeneratedSelection;
    private string? _lastAiBuildTitleSuggestion;
    private string? _lastAiExplanationNote;

    public PcBuilderView(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));

        Padding = new Padding(16);

        var pageHeader = UiThemeHelper.CreatePageHeader(
            "PC Sistem Toplama Sihirbazı",
            "Canlı donanım uyumluluk motoru (Strategy Pattern) ve yapay zeka destekli bütçe optimizasyonu");

        _tabs = new XtraTabControl { Dock = DockStyle.Fill };
        _tabBuildNew = new XtraTabPage { Text = "Yeni Sistem Topla", Padding = new Padding(8) };
        _tabSavedBuilds = new XtraTabPage { Text = "Kayıtlı Sistemler", Padding = new Padding(8) };

        // ==========================================
        // TAB 1: YENİ SİSTEM TOPLA
        // ==========================================
        var builderSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = true,
            SplitterPosition = 640
        };
        builderSplit.SizeChanged += (_, _) =>
        {
            if (builderSplit.Width > 520)
            {
                builderSplit.SplitterPosition = (int)(builderSplit.Width * 0.56);
            }
        };

        var grpPickers = new GroupControl
        {
            Text = "Donanım Bileşenleri Seçimi (Stoktaki Parçalar)",
            Dock = DockStyle.Fill,
            Padding = new Padding(14)
        };

        var pickersTable = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 336,
            ColumnCount = 2,
            RowCount = PickerCategories.Length
        };
        pickersTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        pickersTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        for (var i = 0; i < PickerCategories.Length; i++)
        {
            pickersTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));
            var (category, labelText) = PickerCategories[i];

            var lbl = new LabelControl
            {
                Text = labelText,
                Anchor = AnchorStyles.Left
            };
            lbl.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);

            var picker = CreateCategoryLookUpEdit();
            picker.EditValueChanged += (_, _) =>
            {
                if (!_suppressSelectionEvents)
                {
                    EvaluateCurrentSelection();
                }
            };

            _categoryPickers[category] = picker;
            pickersTable.Controls.Add(lbl, 0, i);
            pickersTable.Controls.Add(picker, 1, i);
        }

        var actionsFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 52,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(0, 12, 0, 0)
        };

        _btnSaveBuild = new SimpleButton
        {
            Text = "Sistemi Kaydet",
            Width = 132,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0)
        };
        UiThemeHelper.StylePrimaryButton(_btnSaveBuild);
        _btnSaveBuild.Click += async (_, _) => await SaveCurrentBuildAsync();

        _btnAiSuggest = new SimpleButton
        {
            Text = "AI Sistem Önerisi",
            Width = 156,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0),
            ToolTip = "Hedef bütçe ve kullanım amacına göre stoktaki parçalardan uyumlu sistem önerisi oluşturur."
        };
        UiThemeHelper.StyleAiButton(_btnAiSuggest);
        _btnAiSuggest.Click += async (_, _) => await OpenAiBuildAdvisorAsync();

        _btnClearSelection = new SimpleButton
        {
            Text = "Temizle",
            Width = 94,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0)
        };
        _btnClearSelection.Click += (_, _) => ClearAllPickers();

        _btnReloadCatalog = new SimpleButton
        {
            Text = "Stok Yenile",
            Width = 102,
            Height = 34
        };
        _btnReloadCatalog.Click += async (_, _) => await LoadCatalogAsync(preserveSelections: true);

        actionsFlow.Controls.AddRange(new Control[]
        {
            _btnSaveBuild,
            _btnAiSuggest,
            _btnClearSelection,
            _btnReloadCatalog
        });

        grpPickers.Controls.Add(actionsFlow);
        grpPickers.Controls.Add(pickersTable);

        // Right: Live Price Summary & Strategy Pattern Compatibility Panel
        var grpSummary = new GroupControl
        {
            Text = "Canlı Fiyat Özeti ve Uyumluluk Analizi",
            Dock = DockStyle.Fill,
            Padding = new Padding(12)
        };

        var priceCard = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 90,
            BorderStyle = BorderStyles.Simple,
            Padding = new Padding(14, 10, 14, 10)
        };

        _lblSelectedCount = new LabelControl
        {
            Dock = DockStyle.Top,
            Text = "Seçilen Bileşen: 0 / 7"
        };
        _lblSelectedCount.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);

        _lblTotalPrice = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Toplam Tutar: 0,00 ₺"
        };
        _lblTotalPrice.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        _lblTotalPrice.Appearance.TextOptions.VAlignment = VertAlignment.Bottom;

        priceCard.Controls.Add(_lblTotalPrice);
        priceCard.Controls.Add(_lblSelectedCount);

        var spacer = new Panel { Dock = DockStyle.Top, Height = 10 };

        _compatibilityBanner = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 54,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 6, 14, 6)
        };
        _compatibilityBanner.Appearance.Options.UseBackColor = true;

        _lblCompatibilityBannerText = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Text = "Uyumluluk analizi için donanım bileşenlerini seçin."
        };
        _lblCompatibilityBannerText.Appearance.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        _lblCompatibilityBannerText.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _lblCompatibilityBannerText.Appearance.TextOptions.WordWrap = WordWrap.Wrap;
        _lblCompatibilityBannerText.Appearance.Options.UseForeColor = true;
        _compatibilityBanner.Controls.Add(_lblCompatibilityBannerText);

        var spacer2 = new Panel { Dock = DockStyle.Top, Height = 10 };

        _gridIssues = new GridControl { Dock = DockStyle.Fill };
        _viewIssues = new GridView(_gridIssues);
        _gridIssues.MainView = _viewIssues;
        UiThemeHelper.ApplyModernGridStyle(_viewIssues, columnAutoWidth: true);
        _viewIssues.OptionsView.RowAutoHeight = true;
        ConfigureCompatibilityIssueColumns();

        grpSummary.Controls.Add(_gridIssues);
        grpSummary.Controls.Add(spacer2);
        grpSummary.Controls.Add(_compatibilityBanner);
        grpSummary.Controls.Add(spacer);
        grpSummary.Controls.Add(priceCard);

        builderSplit.Panel1.Controls.Add(grpPickers);
        builderSplit.Panel2.Controls.Add(grpSummary);
        _tabBuildNew.Controls.Add(builderSplit);

        // ==========================================
        // TAB 2: KAYITLI SİSTEMLER
        // ==========================================
        var savedToolbar = new FlowLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = 46,
            FlowDirection = FlowDirection.LeftToRight,
            Padding = new Padding(2, 4, 2, 6)
        };

        _btnDeleteSavedBuild = new SimpleButton
        {
            Text = "Sil",
            Width = 90,
            Height = 34,
            Margin = new Padding(0, 0, 8, 0)
        };
        UiThemeHelper.StyleDangerButton(_btnDeleteSavedBuild);
        _btnDeleteSavedBuild.Click += async (_, _) => await DeleteSelectedBuildAsync();

        _btnRefreshSavedBuilds = new SimpleButton
        {
            Text = "Yenile",
            Width = 96,
            Height = 34
        };
        _btnRefreshSavedBuilds.Click += async (_, _) => await LoadSavedBuildsAsync();

        savedToolbar.Controls.Add(_btnDeleteSavedBuild);
        savedToolbar.Controls.Add(_btnRefreshSavedBuilds);

        var savedSplit = new SplitContainerControl
        {
            Dock = DockStyle.Fill,
            Horizontal = false,
            SplitterPosition = 310
        };
        savedSplit.SizeChanged += (_, _) =>
        {
            if (savedSplit.Height > 280)
            {
                savedSplit.SplitterPosition = (int)(savedSplit.Height * 0.52);
            }
        };

        var grpSavedBuilds = new GroupControl
        {
            Text = "Kayıtlı PC Sistemleri",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _gridSavedBuilds = new GridControl { Dock = DockStyle.Fill };
        _viewSavedBuilds = new GridView(_gridSavedBuilds);
        _gridSavedBuilds.MainView = _viewSavedBuilds;
        UiThemeHelper.ApplyModernGridStyle(_viewSavedBuilds, showAutoFilterRow: true);
        ConfigureSavedBuildsColumns();
        _viewSavedBuilds.FocusedRowObjectChanged += OnSelectedSavedBuildChanged;
        grpSavedBuilds.Controls.Add(_gridSavedBuilds);

        _grpSavedBuildItems = new GroupControl
        {
            Text = "Seçili Sistemin Bileşenleri",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _gridSavedBuildItems = new GridControl { Dock = DockStyle.Fill };
        _viewSavedBuildItems = new GridView(_gridSavedBuildItems);
        _gridSavedBuildItems.MainView = _viewSavedBuildItems;
        UiThemeHelper.ApplyModernGridStyle(_viewSavedBuildItems);
        ConfigureSavedBuildItemsColumns();
        _grpSavedBuildItems.Controls.Add(_gridSavedBuildItems);

        savedSplit.Panel1.Controls.Add(grpSavedBuilds);
        savedSplit.Panel2.Controls.Add(_grpSavedBuildItems);

        _tabSavedBuilds.Controls.Add(savedSplit);
        _tabSavedBuilds.Controls.Add(savedToolbar);

        _tabs.TabPages.Add(_tabBuildNew);
        _tabs.TabPages.Add(_tabSavedBuilds);

        Controls.Add(_tabs);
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
        await LoadCatalogAsync(preserveSelections: false);
        await LoadSavedBuildsAsync();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        if (!IsDisposed)
        {
            ApplyIssueFormatRulesForCurrentTheme();
            EvaluateCurrentSelection();
            _viewIssues.RefreshData();
        }
    }

    private static LookUpEdit CreateCategoryLookUpEdit()
    {
        var lookup = new LookUpEdit
        {
            Dock = DockStyle.Fill
        };

        lookup.Properties.DisplayMember = nameof(PartPickerOption.DisplayText);
        lookup.Properties.ValueMember = nameof(PartPickerOption.Id);
        lookup.Properties.NullText = "— Seçilmedi —";
        lookup.Properties.PopupWidth = 680;
        lookup.Properties.SearchMode = SearchMode.AutoFilter;
        lookup.Properties.AutoSearchColumnIndex = 1;

        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartPickerOption.Brand), "Marka", 105));
        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartPickerOption.Name), "Model / Ad", 190));
        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartPickerOption.SpecSummary), "Özellikler", 215));
        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartPickerOption.StockText), "Stok", 60));
        lookup.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartPickerOption.PriceText), "Fiyat (TL)", 110));

        return lookup;
    }

    private void ConfigureCompatibilityIssueColumns()
    {
        _viewIssues.Columns.Clear();

        AddColumn(_viewIssues, nameof(IssueRow.SeverityText), "Durum", 85);
        AddColumn(_viewIssues, nameof(IssueRow.RuleTitle), "Kontrol Kuralı", 150);
        var colMessage = AddColumn(_viewIssues, nameof(IssueRow.Message), "Uyumluluk Açıklaması", 330);
        colMessage.ColumnEdit = new DevExpress.XtraEditors.Repository.RepositoryItemMemoEdit();

        ApplyIssueFormatRulesForCurrentTheme();
    }

    private void ApplyIssueFormatRulesForCurrentTheme()
    {
        _viewIssues.FormatRules.Clear();
        var colSeverity = _viewIssues.Columns[nameof(IssueRow.SeverityText)];
        if (colSeverity is null)
        {
            return;
        }

        var dark = UiThemeHelper.IsDarkMode;

        var errorCondition = new FormatConditionRuleValue
        {
            Condition = FormatCondition.Equal,
            Value1 = "Hata"
        };
        errorCondition.Appearance.BackColor = dark ? Color.FromArgb(127, 29, 29) : Color.FromArgb(254, 226, 226);
        errorCondition.Appearance.ForeColor = dark ? Color.FromArgb(254, 202, 202) : Color.FromArgb(153, 27, 27);
        errorCondition.Appearance.Options.UseBackColor = true;
        errorCondition.Appearance.Options.UseForeColor = true;

        _viewIssues.FormatRules.Add(new GridFormatRule
        {
            Name = "CompatibilityErrorRule",
            Column = colSeverity,
            ApplyToRow = true,
            Rule = errorCondition,
            Enabled = true
        });

        var warningCondition = new FormatConditionRuleValue
        {
            Condition = FormatCondition.Equal,
            Value1 = "Uyarı"
        };
        warningCondition.Appearance.BackColor = dark ? Color.FromArgb(120, 53, 15) : Color.FromArgb(254, 243, 199);
        warningCondition.Appearance.ForeColor = dark ? Color.FromArgb(253, 230, 138) : Color.FromArgb(146, 64, 14);
        warningCondition.Appearance.Options.UseBackColor = true;
        warningCondition.Appearance.Options.UseForeColor = true;

        _viewIssues.FormatRules.Add(new GridFormatRule
        {
            Name = "CompatibilityWarningRule",
            Column = colSeverity,
            ApplyToRow = true,
            Rule = warningCondition,
            Enabled = true
        });
    }

    private void ConfigureSavedBuildsColumns()
    {
        _viewSavedBuilds.Columns.Clear();

        AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.Id), "No", 65);
        AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.BuildName), "Sistem Adı", 230);
        AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.CustomerName), "Müşteri", 170);

        var colTotal = AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.TotalPrice), "Toplam Tutar (TL)", 145);
        colTotal.DisplayFormat.FormatType = FormatType.Numeric;
        colTotal.DisplayFormat.FormatString = "N2";

        AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.IsAiText), "AI Önerisi mi?", 125);
        AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.Notes), "Notlar", 250);

        var colDate = AddColumn(_viewSavedBuilds, nameof(SavedBuildRow.CreatedAtLocal), "Tarih", 140);
        colDate.DisplayFormat.FormatType = FormatType.DateTime;
        colDate.DisplayFormat.FormatString = "dd.MM.yyyy HH:mm";
    }

    private void ConfigureSavedBuildItemsColumns()
    {
        _viewSavedBuildItems.Columns.Clear();

        AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.CategoryText), "Kategori", 140);
        AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.Brand), "Marka", 120);
        AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.PartName), "Model/Ad", 220);
        AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.SpecSummary), "Özellikler", 230);
        AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.Quantity), "Adet", 75);

        var colUnit = AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.UnitPrice), "Birim Fiyat (TL)", 135);
        colUnit.DisplayFormat.FormatType = FormatType.Numeric;
        colUnit.DisplayFormat.FormatString = "N2";

        var colLine = AddColumn(_viewSavedBuildItems, nameof(SavedBuildItemRow.LineTotal), "Toplam (TL)", 135);
        colLine.DisplayFormat.FormatType = FormatType.Numeric;
        colLine.DisplayFormat.FormatString = "N2";
    }

    private static GridColumn AddColumn(GridView view, string fieldName, string caption, int minWidth)
    {
        var col = view.Columns.AddVisible(fieldName, caption);
        col.MinWidth = minWidth;
        col.Width = minWidth;
        return col;
    }

    private async Task LoadCatalogAsync(bool preserveSelections)
    {
        if (_isBusy || IsDisposed)
        {
            return;
        }

        _isBusy = true;
        try
        {
            var previousSelections = preserveSelections
                ? _categoryPickers.ToDictionary(
                    kv => kv.Key,
                    kv => kv.Value.EditValue is int id ? id : EmptyPartSelectionId)
                : new Dictionary<PartCategory, int>();

            await using var scope = _scopeFactory.CreateAsyncScope();
            var partService = scope.ServiceProvider.GetRequiredService<IPartService>();

            var result = await partService.GetInStockPartsAsync();
            if (IsDisposed)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            _inStockCatalog = result.Data;

            _suppressSelectionEvents = true;
            try
            {
                foreach (var (category, _) in PickerCategories)
                {
                    var picker = _categoryPickers[category];
                    var options = new List<PartPickerOption>
                    {
                        new(
                            EmptyPartSelectionId,
                            "—",
                            "Seçilmedi",
                            "Bileşen seçimi temizle",
                            "—",
                            "—",
                            "— Seçilmedi —")
                    };

                    var categoryParts = _inStockCatalog
                        .Where(p => p.Category == category)
                        .OrderBy(p => p.Price)
                        .Select(p => new PartPickerOption(
                            p.Id,
                            p.Brand,
                            p.Name,
                            p.GetSpecSummary(),
                            p.StockQuantity.ToString(),
                            $"{p.Price:N2} ₺",
                            $"{p.Brand} {p.Name} ({p.GetSpecSummary()}) — {p.Price:N2} ₺"))
                        .ToList();

                    options.AddRange(categoryParts);
                    picker.Properties.DataSource = options;

                    if (preserveSelections &&
                        previousSelections.TryGetValue(category, out var prevId) &&
                        options.Any(o => o.Id == prevId))
                    {
                        picker.EditValue = prevId;
                    }
                    else
                    {
                        picker.EditValue = EmptyPartSelectionId;
                    }
                }
            }
            finally
            {
                _suppressSelectionEvents = false;
            }

            EvaluateCurrentSelection();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Donanım kataloğu yüklenirken hata oluştu: {ex.Message}");
            }
        }
        finally
        {
            _isBusy = false;
        }
    }

    private List<HardwarePart> GetCurrentlySelectedParts()
    {
        var selected = new List<HardwarePart>();
        foreach (var (category, _) in PickerCategories)
        {
            if (_categoryPickers.TryGetValue(category, out var picker) &&
                picker.EditValue is int partId &&
                partId > 0)
            {
                var part = _inStockCatalog.FirstOrDefault(p => p.Id == partId);
                if (part is not null)
                {
                    selected.Add(part);
                }
            }
        }

        return selected;
    }

    private void ClearAllPickers()
    {
        _isAiGeneratedSelection = false;
        _lastAiBuildTitleSuggestion = null;
        _lastAiExplanationNote = null;

        _suppressSelectionEvents = true;
        try
        {
            foreach (var picker in _categoryPickers.Values)
            {
                picker.EditValue = EmptyPartSelectionId;
            }
        }
        finally
        {
            _suppressSelectionEvents = false;
        }

        EvaluateCurrentSelection();
    }

    private async Task OpenAiBuildAdvisorAsync()
    {
        if (_isBusy)
        {
            return;
        }

        if (_inStockCatalog.Count == 0)
        {
            await LoadCatalogAsync(preserveSelections: false);
        }

        if (_inStockCatalog.Count == 0)
        {
            UiDisplayHelper.ShowWarning(this, "Öneri oluşturmak için stokta donanım parçası bulunamadı.");
            return;
        }

        using var dialog = new AiBuildAdvisorDialog(
            _inStockCatalog,
            async (budgetTl, useCase) =>
            {
                await using var aiScope = _scopeFactory.CreateAsyncScope();
                var aiService = aiScope.ServiceProvider.GetRequiredService<IAiService>();
                return await aiService.RecommendBuildAsync(budgetTl, useCase, _inStockCatalog);
            });

        if (dialog.ShowDialog(this) != DialogResult.OK || dialog.ResultRecommendation is null)
        {
            return;
        }

        var rec = dialog.ResultRecommendation;

        _suppressSelectionEvents = true;
        try
        {
            foreach (var (category, picker) in _categoryPickers)
            {
                if (rec.SelectedPartIds.TryGetValue(category, out var partId) &&
                    _inStockCatalog.Any(p => p.Id == partId && p.Category == category))
                {
                    picker.EditValue = partId;
                }
                else
                {
                    picker.EditValue = EmptyPartSelectionId;
                }
            }
        }
        finally
        {
            _suppressSelectionEvents = false;
        }

        _isAiGeneratedSelection = true;
        _lastAiBuildTitleSuggestion = $"AI {dialog.SelectedUseCase} Sistemi ({dialog.SelectedBudgetTl:N0} ₺)";
        _lastAiExplanationNote = rec.IsOfflineFallback && !string.IsNullOrWhiteSpace(rec.StatusNoticeTr)
            ? $"{rec.ExplanationTr} [{rec.StatusNoticeTr}]"
            : rec.ExplanationTr;

        EvaluateCurrentSelection();
    }

    private CompatibilityResult EvaluateCurrentSelection()
    {
        var selectedParts = GetCurrentlySelectedParts();
        var dark = UiThemeHelper.IsDarkMode;

        using var scope = _scopeFactory.CreateScope();
        var buildService = scope.ServiceProvider.GetRequiredService<IBuildService>();
        var compatibilityChecker = scope.ServiceProvider.GetRequiredService<ICompatibilityChecker>();

        var totalTl = buildService.CalculateTotalPrice(selectedParts);
        var compatibility = compatibilityChecker.Check(selectedParts);

        _lblSelectedCount.Text = $"Seçilen Bileşen: {selectedParts.Count} / {PickerCategories.Length}";
        _lblTotalPrice.Text = $"Toplam Tutar: {totalTl:N2} ₺";

        if (selectedParts.Count == 0)
        {
            SetBannerStyle(
                dark ? Color.FromArgb(51, 65, 85) : Color.FromArgb(241, 245, 249),
                dark ? Color.FromArgb(226, 232, 240) : Color.FromArgb(51, 65, 85),
                "Uyumluluk analizi için sol taraftan donanım bileşenlerini seçin.");
        }
        else if (!compatibility.IsCompatible)
        {
            var errorCount = compatibility.Errors.Count();
            SetBannerStyle(
                dark ? Color.FromArgb(127, 29, 29) : Color.FromArgb(254, 226, 226),
                dark ? Color.FromArgb(254, 202, 202) : Color.FromArgb(153, 27, 27),
                $"Donanım Uyumsuzluğu Tespit Edildi! ({errorCount} Hata) — Aşağıdaki detayları inceleyin.");
        }
        else if (compatibility.HasWarnings)
        {
            var warnCount = compatibility.Warnings.Count();
            SetBannerStyle(
                dark ? Color.FromArgb(120, 53, 15) : Color.FromArgb(254, 243, 199),
                dark ? Color.FromArgb(253, 230, 138) : Color.FromArgb(146, 64, 14),
                $"Sistem uyumlu ancak {warnCount} uyarı mevcut.");
        }
        else
        {
            SetBannerStyle(
                dark ? Color.FromArgb(20, 83, 45) : Color.FromArgb(220, 252, 231),
                dark ? Color.FromArgb(187, 247, 208) : Color.FromArgb(22, 101, 52),
                "Seçilen tüm donanım bileşenleri birbiriyle tam uyumlu!");
        }

        var issueRows = compatibility.Issues
            .Select(issue => new IssueRow
            {
                SeverityText = issue.Severity == CompatibilitySeverity.Error ? "Hata" : "Uyarı",
                RuleTitle = GetTurkishRuleTitle(issue.RuleName),
                Message = issue.Message
            })
            .ToList();

        _gridIssues.DataSource = issueRows;
        return compatibility;
    }

    private void SetBannerStyle(Color backColor, Color foreColor, string message)
    {
        _compatibilityBanner.Appearance.BackColor = backColor;
        _lblCompatibilityBannerText.Appearance.ForeColor = foreColor;
        _lblCompatibilityBannerText.Text = message;
    }

    private static string GetTurkishRuleTitle(string ruleName) =>
        ruleName switch
        {
            "SocketMatchRule" => "Soket Uyumu",
            "RamTypeMatchRule" => "Bellek (RAM) Uyumu",
            "PsuWattageRule" => "Güç Kaynağı (PSU) Kapasitesi",
            "FormFactorRule" => "Kasa / Anakart Form Faktörü",
            _ => ruleName
        };

    private async Task SaveCurrentBuildAsync()
    {
        if (_isBusy)
        {
            return;
        }

        var selectedParts = GetCurrentlySelectedParts();
        if (selectedParts.Count == 0)
        {
            UiDisplayHelper.ShowWarning(this, "Sistemi kaydetmek için en az bir donanım bileşeni seçmelisiniz.");
            return;
        }

        var compatibility = EvaluateCurrentSelection();
        if (!compatibility.IsCompatible)
        {
            var errorDetails = string.Join("\n• ", compatibility.Errors.Select(e => e.Message));
            UiDisplayHelper.ShowError(
                this,
                $"Seçilen parçalar arasında donanım uyumsuzluğu bulunduğu için sistem kaydedilemez:\n\n• {errorDetails}",
                "Donanım Uyumsuzluğu");
            return;
        }

        List<Customer> customers;
        decimal totalTl;
        await using (var lookupScope = _scopeFactory.CreateAsyncScope())
        {
            var customerService = lookupScope.ServiceProvider.GetRequiredService<ICustomerService>();
            var buildService = lookupScope.ServiceProvider.GetRequiredService<IBuildService>();

            totalTl = buildService.CalculateTotalPrice(selectedParts);
            var custResult = await customerService.GetAllCustomersAsync();
            customers = custResult.IsSuccess && custResult.Data is not null
                ? custResult.Data
                : new List<Customer>();
        }

        using var dialog = new BuildSaveDialog(
            customers,
            selectedParts.Count,
            totalTl,
            defaultBuildName: _isAiGeneratedSelection ? _lastAiBuildTitleSuggestion : null,
            defaultNotes: _isAiGeneratedSelection ? _lastAiExplanationNote : null);
        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        await using var saveScope = _scopeFactory.CreateAsyncScope();
        var saveBuildService = saveScope.ServiceProvider.GetRequiredService<IBuildService>();

        var saveResult = await saveBuildService.SaveBuildAsync(
            dialog.BuildName,
            selectedParts,
            dialog.SelectedCustomerId,
            isAiGenerated: _isAiGeneratedSelection,
            notes: dialog.Notes);

        if (!saveResult.IsSuccess || saveResult.Data is null)
        {
            UiDisplayHelper.ShowError(this, saveResult.ErrorMessage);
            return;
        }

        UiDisplayHelper.ShowInfo(
            this,
            $"'{saveResult.Data.BuildName}' sistemi ({saveResult.Data.TotalPrice:N2} ₺) başarıyla kaydedildi.",
            "Sistem Kaydedildi");

        await LoadSavedBuildsAsync(selectBuildId: saveResult.Data.Id);
        _tabs.SelectedTabPage = _tabSavedBuilds;
    }

    private async Task LoadSavedBuildsAsync(int? selectBuildId = null)
    {
        if (IsDisposed)
        {
            return;
        }

        _btnDeleteSavedBuild.Enabled = false;
        _btnRefreshSavedBuilds.Enabled = false;

        try
        {
            var previousId = selectBuildId ?? GetFocusedSavedBuild()?.Id;

            await using var scope = _scopeFactory.CreateAsyncScope();
            var buildService = scope.ServiceProvider.GetRequiredService<IBuildService>();

            var result = await buildService.GetAllBuildsAsync();
            if (IsDisposed || !IsHandleCreated)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                return;
            }

            _savedBuilds = result.Data.ToList();

            var rows = _savedBuilds
                .Select(b => new SavedBuildRow
                {
                    Id = b.Id,
                    BuildName = b.BuildName,
                    CustomerName = b.Customer?.FullName ?? "— (Genel / Vitrin)",
                    TotalPrice = b.TotalPrice,
                    IsAiText = b.IsAiGenerated ? "Evet" : "Hayır",
                    Notes = b.Notes ?? "—",
                    CreatedAtLocal = b.CreatedAt.ToLocalTime()
                })
                .ToList();

            _tabSavedBuilds.Text = $"Kayıtlı Sistemler ({rows.Count})";

            _suppressSavedBuildFocusEvents = true;
            _viewSavedBuilds.BeginDataUpdate();
            try
            {
                _gridSavedBuilds.DataSource = rows;
            }
            finally
            {
                _viewSavedBuilds.EndDataUpdate();
            }

            try
            {
                UiThemeHelper.AutoFitGridColumns(_viewSavedBuilds);

                if (previousId.HasValue)
                {
                    var handle = _viewSavedBuilds.LocateByValue(nameof(SavedBuildRow.Id), previousId.Value);
                    if (handle >= 0)
                    {
                        _viewSavedBuilds.FocusedRowHandle = handle;
                    }
                }
            }
            finally
            {
                _suppressSavedBuildFocusEvents = false;
            }

            BindSelectedSavedBuildItems();
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Kayıtlı sistemler yüklenirken hata oluştu: {ex.Message}");
            }
        }
        finally
        {
            if (!IsDisposed)
            {
                _btnDeleteSavedBuild.Enabled = true;
                _btnRefreshSavedBuilds.Enabled = true;
            }
        }
    }

    private SystemBuild? GetFocusedSavedBuild()
    {
        if (_viewSavedBuilds.GetFocusedRow() is not SavedBuildRow row)
        {
            return null;
        }

        return _savedBuilds.FirstOrDefault(b => b.Id == row.Id);
    }

    private void OnSelectedSavedBuildChanged(object sender, FocusedRowObjectChangedEventArgs e)
    {
        if (_suppressSavedBuildFocusEvents)
        {
            return;
        }

        BindSelectedSavedBuildItems();
    }

    private void BindSelectedSavedBuildItems()
    {
        if (IsDisposed || !IsHandleCreated)
        {
            return;
        }

        var selected = GetFocusedSavedBuild();
        if (selected is null)
        {
            _grpSavedBuildItems.Text = "Seçili Sistemin Bileşenleri";
            _viewSavedBuildItems.BeginDataUpdate();
            try
            {
                _gridSavedBuildItems.DataSource = Array.Empty<SavedBuildItemRow>();
            }
            finally
            {
                _viewSavedBuildItems.EndDataUpdate();
            }

            return;
        }

        _grpSavedBuildItems.Text = $"Seçili Sistemin Bileşenleri — {selected.BuildName} ({selected.TotalPrice:N2} ₺)";

        var buildItemsSnapshot = (selected.BuildItems ?? Array.Empty<BuildItem>()).ToList();
        var items = buildItemsSnapshot
            .Where(bi => bi.IsActive)
            .OrderBy(bi => bi.HardwarePart?.Category ?? PartCategory.Cpu)
            .Select(bi => new SavedBuildItemRow
            {
                CategoryText = bi.HardwarePart is null
                    ? "—"
                    : UiDisplayHelper.GetPartCategoryLabel(bi.HardwarePart.Category),
                Brand = bi.HardwarePart?.Brand ?? "—",
                PartName = bi.HardwarePart?.Name ?? $"Parça #{bi.HardwarePartId}",
                SpecSummary = bi.HardwarePart?.GetSpecSummary() ?? "—",
                Quantity = bi.Quantity,
                UnitPrice = bi.UnitPrice,
                LineTotal = bi.LineTotal
            })
            .ToList();

        _viewSavedBuildItems.BeginDataUpdate();
        try
        {
            _gridSavedBuildItems.DataSource = items;
        }
        finally
        {
            _viewSavedBuildItems.EndDataUpdate();
        }

        UiThemeHelper.AutoFitGridColumns(_viewSavedBuildItems);
    }

    private async Task DeleteSelectedBuildAsync()
    {
        var selected = GetFocusedSavedBuild();
        if (selected is null)
        {
            UiDisplayHelper.ShowWarning(this, "Lütfen silmek için listeden kayıtlı bir sistem seçin.");
            return;
        }

        if (!UiDisplayHelper.Confirm(
                this,
                $"'{selected.BuildName}' sistem kaydını silmek istediğinize emin misiniz?",
                "Sistem Silme Onayı"))
        {
            return;
        }

        await using var scope = _scopeFactory.CreateAsyncScope();
        var buildService = scope.ServiceProvider.GetRequiredService<IBuildService>();

        var result = await buildService.DeleteBuildAsync(selected.Id);
        if (!result.IsSuccess)
        {
            UiDisplayHelper.ShowError(this, result.ErrorMessage);
            return;
        }

        await LoadSavedBuildsAsync();
    }

    private sealed record PartPickerOption(
        int Id,
        string Brand,
        string Name,
        string SpecSummary,
        string StockText,
        string PriceText,
        string DisplayText);

    private sealed class IssueRow
    {
        public string SeverityText { get; init; } = string.Empty;
        public string RuleTitle { get; init; } = string.Empty;
        public string Message { get; init; } = string.Empty;
    }

    private sealed class SavedBuildRow
    {
        public int Id { get; init; }
        public string BuildName { get; init; } = string.Empty;
        public string CustomerName { get; init; } = string.Empty;
        public decimal TotalPrice { get; init; }
        public string IsAiText { get; init; } = string.Empty;
        public string Notes { get; init; } = string.Empty;
        public DateTime CreatedAtLocal { get; init; }
    }

    private sealed class SavedBuildItemRow
    {
        public string CategoryText { get; init; } = string.Empty;
        public string Brand { get; init; } = string.Empty;
        public string PartName { get; init; } = string.Empty;
        public string SpecSummary { get; init; } = string.Empty;
        public int Quantity { get; init; }
        public decimal UnitPrice { get; init; }
        public decimal LineTotal { get; init; }
    }
}
