using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Dynamic DevExpress modal dialog for creating or editing any of the 7 <see cref="HardwarePart"/> TPH subtypes.
/// Automatically swaps subtype-specific input editors when <see cref="PartCategory"/> changes.
/// </summary>
public sealed class PartEditDialog : XtraForm
{
    private readonly DXErrorProvider _errorProvider = new();
    private readonly int _editingPartId;
    private readonly bool _isEditMode;

    // Common fields
    private readonly LookUpEdit _lkpCategory = new();
    private readonly TextEdit _txtBrand = new();
    private readonly TextEdit _txtName = new();
    private readonly SpinEdit _spnPrice = new();
    private readonly SpinEdit _spnStock = new();

    // Dynamic subtype container & editors
    private readonly GroupControl _grpSpecs = new();
    private readonly TableLayoutPanel _specsLayout = new();

    private readonly ComboBoxEdit _cmbSocket = new();
    private readonly SpinEdit _spnCoreCount = new();
    private readonly SpinEdit _spnTdpWatts = new();
    private readonly SpinEdit _spnVramGb = new();
    private readonly ComboBoxEdit _cmbMemoryType = new();
    private readonly ComboBoxEdit _cmbFormFactor = new();
    private readonly SpinEdit _spnCapacityGb = new();
    private readonly SpinEdit _spnSpeedMhz = new();
    private readonly ComboBoxEdit _cmbStorageType = new();
    private readonly SpinEdit _spnWattage = new();
    private readonly ComboBoxEdit _cmbEfficiencyRating = new();
    private readonly TextEdit _txtSupportedFormFactors = new();

    public HardwarePart? ResultPart { get; private set; }
    public int TargetStockQuantity { get; private set; }

    public PartEditDialog(HardwarePart? existingPart = null)
    {
        _isEditMode = existingPart is not null;
        _editingPartId = existingPart?.Id ?? 0;

        Text = _isEditMode ? "Donanım Parçasını Düzenle" : "Yeni Donanım Parçası Ekle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(540, 490);

        _errorProvider.ContainerControl = this;

        InitializeEditors();

        var rootLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 3
        };
        rootLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 200F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        rootLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        // Common Section
        var commonLayout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 5
        };
        commonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155F));
        commonLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 5; i++)
        {
            commonLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        }

        AddRow(commonLayout, 0, "Parça Kategorisi *", _lkpCategory);
        AddRow(commonLayout, 1, "Marka *", _txtBrand);
        AddRow(commonLayout, 2, "Model / Parça Adı *", _txtName);
        AddRow(commonLayout, 3, "Birim Fiyat (₺) *", _spnPrice);
        AddRow(commonLayout, 4, "Stok Adedi *", _spnStock);

        // Subtype Dynamic Specs Section
        _grpSpecs.Text = "Kategoriye Özel Teknik Özellikler";
        _grpSpecs.Dock = DockStyle.Fill;
        _grpSpecs.Padding = new Padding(12);

        _specsLayout.Dock = DockStyle.Fill;
        _specsLayout.ColumnCount = 2;
        _specsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 175F));
        _specsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        _grpSpecs.Controls.Add(_specsLayout);

        // Buttons Section
        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 10, 0, 0)
        };

        var btnCancel = new SimpleButton
        {
            Text = "İptal",
            Width = 96,
            Height = 32,
            DialogResult = DialogResult.Cancel
        };

        var btnSave = new SimpleButton
        {
            Text = _isEditMode ? "Güncelle" : "Kaydet",
            Width = 112,
            Height = 32
        };
        btnSave.Click += OnSaveClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnSave);

        rootLayout.Controls.Add(commonLayout, 0, 0);
        rootLayout.Controls.Add(_grpSpecs, 0, 1);
        rootLayout.Controls.Add(buttonPanel, 0, 2);

        Controls.Add(rootLayout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;

        if (existingPart is not null)
        {
            PopulateFromExisting(existingPart);
        }
        else
        {
            _lkpCategory.EditValue = PartCategory.Cpu;
            RebuildSpecRows(PartCategory.Cpu);
        }

        _lkpCategory.EditValueChanged += (_, _) =>
        {
            if (_lkpCategory.EditValue is PartCategory category)
            {
                _errorProvider.ClearErrors();
                RebuildSpecRows(category);
            }
        };
    }

    private void InitializeEditors()
    {
        var categories = Enum.GetValues<PartCategory>()
            .Select(c => new CategoryOption(c, UiDisplayHelper.GetPartCategoryLabel(c)))
            .ToList();

        _lkpCategory.Dock = DockStyle.Fill;
        _lkpCategory.Properties.DataSource = categories;
        _lkpCategory.Properties.DisplayMember = nameof(CategoryOption.Caption);
        _lkpCategory.Properties.ValueMember = nameof(CategoryOption.Category);
        _lkpCategory.Properties.ShowHeader = false;
        _lkpCategory.Properties.Columns.Add(new LookUpColumnInfo(nameof(CategoryOption.Caption), "Kategori"));
        _lkpCategory.ReadOnly = _isEditMode;

        _txtBrand.Dock = DockStyle.Fill;
        _txtBrand.Properties.NullValuePrompt = "Örn: AMD, Intel, ASUS, MSI, Corsair";

        _txtName.Dock = DockStyle.Fill;
        _txtName.Properties.NullValuePrompt = "Örn: Ryzen 7 7800X3D";

        _spnPrice.Dock = DockStyle.Fill;
        _spnPrice.Properties.IsFloatValue = true;
        _spnPrice.Properties.MinValue = 0m;
        _spnPrice.Properties.MaxValue = 9_999_999m;
        _spnPrice.Properties.Increment = 250m;
        _spnPrice.Properties.DisplayFormat.FormatType = FormatType.Numeric;
        _spnPrice.Properties.DisplayFormat.FormatString = "N2";
        _spnPrice.Properties.EditFormat.FormatType = FormatType.Numeric;
        _spnPrice.Properties.EditFormat.FormatString = "N2";
        _spnPrice.Value = 2500m;

        _spnStock.Dock = DockStyle.Fill;
        _spnStock.Properties.IsFloatValue = false;
        _spnStock.Properties.MinValue = 0;
        _spnStock.Properties.MaxValue = 100_000;
        _spnStock.Value = 5;

        _cmbSocket.Dock = DockStyle.Fill;
        _cmbSocket.Properties.Items.AddRange(new object[] { "AM5", "AM4", "LGA1700", "LGA1851" });
        _cmbSocket.Text = "AM5";

        ConfigurePositiveIntSpin(_spnCoreCount, defaultValue: 8, maxValue: 128);
        ConfigurePositiveIntSpin(_spnTdpWatts, defaultValue: 120, maxValue: 1500, increment: 15);
        ConfigurePositiveIntSpin(_spnVramGb, defaultValue: 12, maxValue: 128, increment: 2);
        ConfigurePositiveIntSpin(_spnCapacityGb, defaultValue: 32, maxValue: 32768, increment: 16);
        ConfigurePositiveIntSpin(_spnSpeedMhz, defaultValue: 6000, maxValue: 12000, increment: 200);
        ConfigurePositiveIntSpin(_spnWattage, defaultValue: 750, maxValue: 2500, increment: 50);

        _cmbMemoryType.Dock = DockStyle.Fill;
        _cmbMemoryType.Properties.Items.AddRange(new object[] { "DDR5", "DDR4" });
        _cmbMemoryType.Text = "DDR5";

        _cmbFormFactor.Dock = DockStyle.Fill;
        _cmbFormFactor.Properties.Items.AddRange(new object[] { "ATX", "Micro-ATX", "Mini-ITX", "E-ATX" });
        _cmbFormFactor.Text = "ATX";

        _cmbStorageType.Dock = DockStyle.Fill;
        _cmbStorageType.Properties.Items.AddRange(new object[] { "NVMe M.2", "SATA SSD", "HDD" });
        _cmbStorageType.Text = "NVMe M.2";

        _cmbEfficiencyRating.Dock = DockStyle.Fill;
        _cmbEfficiencyRating.Properties.Items.AddRange(new object[]
        {
            "80+ Bronze",
            "80+ Gold",
            "80+ Platinum",
            "80+ Titanium"
        });
        _cmbEfficiencyRating.Text = "80+ Gold";

        _txtSupportedFormFactors.Dock = DockStyle.Fill;
        _txtSupportedFormFactors.Text = "ATX, Micro-ATX, Mini-ITX";
        _txtSupportedFormFactors.Properties.NullValuePrompt = "Virgülle ayırın (örn: ATX, Micro-ATX, Mini-ITX)";
    }

    private static void ConfigurePositiveIntSpin(SpinEdit spin, int defaultValue, int maxValue, int increment = 1)
    {
        spin.Dock = DockStyle.Fill;
        spin.Properties.IsFloatValue = false;
        spin.Properties.MinValue = 1;
        spin.Properties.MaxValue = maxValue;
        spin.Properties.Increment = increment;
        spin.Value = defaultValue;
    }

    private static void AddRow(TableLayoutPanel panel, int rowIndex, string caption, Control editor)
    {
        var lbl = new LabelControl
        {
            Text = caption,
            Anchor = AnchorStyles.Left
        };
        panel.Controls.Add(lbl, 0, rowIndex);
        panel.Controls.Add(editor, 1, rowIndex);
    }

    private void RebuildSpecRows(PartCategory category)
    {
        _specsLayout.SuspendLayout();
        try
        {
            // Detach editors without disposing them so values remain intact while toggling
            var existingLabels = _specsLayout.Controls.OfType<LabelControl>().ToList();
            _specsLayout.Controls.Clear();
            foreach (var lbl in existingLabels)
            {
                lbl.Dispose();
            }

            _specsLayout.RowStyles.Clear();

            var fields = category switch
            {
                PartCategory.Cpu => new (string Label, Control Editor)[]
                {
                    ("Soket Tipi *", _cmbSocket),
                    ("Çekirdek Sayısı *", _spnCoreCount),
                    ("TDP Tüketimi (W) *", _spnTdpWatts)
                },
                PartCategory.Gpu => new (string Label, Control Editor)[]
                {
                    ("VRAM Kapasitesi (GB) *", _spnVramGb),
                    ("TDP Tüketimi (W) *", _spnTdpWatts)
                },
                PartCategory.Motherboard => new (string Label, Control Editor)[]
                {
                    ("Soket Tipi *", _cmbSocket),
                    ("Bellek Standardı *", _cmbMemoryType),
                    ("Form Faktörü *", _cmbFormFactor)
                },
                PartCategory.Ram => new (string Label, Control Editor)[]
                {
                    ("Kapasite (GB) *", _spnCapacityGb),
                    ("Bellek Standardı *", _cmbMemoryType),
                    ("Frekans Hızı (MHz) *", _spnSpeedMhz)
                },
                PartCategory.Storage => new (string Label, Control Editor)[]
                {
                    ("Kapasite (GB) *", _spnCapacityGb),
                    ("Depolama Tipi *", _cmbStorageType)
                },
                PartCategory.PowerSupply => new (string Label, Control Editor)[]
                {
                    ("Güç Kapasitesi (W) *", _spnWattage),
                    ("Verimlilik Sertifikası *", _cmbEfficiencyRating)
                },
                PartCategory.PcCase => new (string Label, Control Editor)[]
                {
                    ("Desteklenen Form Faktörleri *", _txtSupportedFormFactors)
                },
                _ => Array.Empty<(string Label, Control Editor)>()
            };

            _specsLayout.RowCount = fields.Length + 1;
            for (var i = 0; i < fields.Length; i++)
            {
                _specsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
                AddRow(_specsLayout, i, fields[i].Label, fields[i].Editor);
            }

            _specsLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        }
        finally
        {
            _specsLayout.ResumeLayout(performLayout: true);
        }
    }

    private void PopulateFromExisting(HardwarePart part)
    {
        _lkpCategory.EditValue = part.Category;
        _txtBrand.Text = part.Brand;
        _txtName.Text = part.Name;
        _spnPrice.Value = part.Price;
        _spnStock.Value = part.StockQuantity;

        RebuildSpecRows(part.Category);

        switch (part)
        {
            case Cpu cpu:
                _cmbSocket.Text = cpu.Socket;
                _spnCoreCount.Value = cpu.CoreCount;
                _spnTdpWatts.Value = cpu.TdpWatts;
                break;
            case Gpu gpu:
                _spnVramGb.Value = gpu.VramGb;
                _spnTdpWatts.Value = gpu.TdpWatts;
                break;
            case Motherboard board:
                _cmbSocket.Text = board.Socket;
                _cmbMemoryType.Text = board.MemoryType;
                _cmbFormFactor.Text = board.FormFactor;
                break;
            case Ram ram:
                _spnCapacityGb.Value = ram.CapacityGb;
                _cmbMemoryType.Text = ram.MemoryType;
                _spnSpeedMhz.Value = ram.SpeedMhz;
                break;
            case Storage storage:
                _spnCapacityGb.Value = storage.CapacityGb;
                _cmbStorageType.Text = storage.StorageType;
                break;
            case PowerSupply psu:
                _spnWattage.Value = psu.Wattage;
                _cmbEfficiencyRating.Text = psu.EfficiencyRating;
                break;
            case PcCase pcCase:
                _txtSupportedFormFactors.Text = pcCase.SupportedFormFactors;
                break;
        }
    }

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();
        var hasError = false;

        if (_lkpCategory.EditValue is not PartCategory category)
        {
            _errorProvider.SetError(_lkpCategory, "Parça kategorisi seçilmelidir.");
            return;
        }

        if (string.IsNullOrWhiteSpace(_txtBrand.Text))
        {
            _errorProvider.SetError(_txtBrand, "Marka alanı zorunludur.");
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtName.Text))
        {
            _errorProvider.SetError(_txtName, "Model / parça adı zorunludur.");
            hasError = true;
        }

        if (_spnPrice.Value < 0m)
        {
            _errorProvider.SetError(_spnPrice, "Fiyat negatif olamaz.");
            hasError = true;
        }

        if (_spnStock.Value < 0)
        {
            _errorProvider.SetError(_spnStock, "Stok miktarı negatif olamaz.");
            hasError = true;
        }

        // Validate category-specific required text fields
        switch (category)
        {
            case PartCategory.Cpu:
                if (string.IsNullOrWhiteSpace(_cmbSocket.Text))
                {
                    _errorProvider.SetError(_cmbSocket, "İşlemci soket tipi zorunludur.");
                    hasError = true;
                }
                break;

            case PartCategory.Motherboard:
                if (string.IsNullOrWhiteSpace(_cmbSocket.Text))
                {
                    _errorProvider.SetError(_cmbSocket, "Anakart soket tipi zorunludur.");
                    hasError = true;
                }
                if (string.IsNullOrWhiteSpace(_cmbMemoryType.Text))
                {
                    _errorProvider.SetError(_cmbMemoryType, "Bellek standardı zorunludur.");
                    hasError = true;
                }
                if (string.IsNullOrWhiteSpace(_cmbFormFactor.Text))
                {
                    _errorProvider.SetError(_cmbFormFactor, "Form faktörü zorunludur.");
                    hasError = true;
                }
                break;

            case PartCategory.Ram:
                if (string.IsNullOrWhiteSpace(_cmbMemoryType.Text))
                {
                    _errorProvider.SetError(_cmbMemoryType, "Bellek standardı zorunludur.");
                    hasError = true;
                }
                break;

            case PartCategory.Storage:
                if (string.IsNullOrWhiteSpace(_cmbStorageType.Text))
                {
                    _errorProvider.SetError(_cmbStorageType, "Depolama tipi zorunludur.");
                    hasError = true;
                }
                break;

            case PartCategory.PowerSupply:
                if (string.IsNullOrWhiteSpace(_cmbEfficiencyRating.Text))
                {
                    _errorProvider.SetError(_cmbEfficiencyRating, "Verimlilik sertifikası zorunludur.");
                    hasError = true;
                }
                break;

            case PartCategory.PcCase:
                if (string.IsNullOrWhiteSpace(_txtSupportedFormFactors.Text))
                {
                    _errorProvider.SetError(_txtSupportedFormFactors, "Desteklenen form faktörleri zorunludur.");
                    hasError = true;
                }
                break;
        }

        if (hasError)
        {
            return;
        }

        var name = _txtName.Text.Trim();
        var brand = _txtBrand.Text.Trim();
        var price = _spnPrice.Value;
        var stock = (int)_spnStock.Value;

        HardwarePart created = category switch
        {
            PartCategory.Cpu => new Cpu(
                name,
                brand,
                price,
                stock,
                _cmbSocket.Text.Trim(),
                (int)_spnCoreCount.Value,
                (int)_spnTdpWatts.Value),

            PartCategory.Gpu => new Gpu(
                name,
                brand,
                price,
                stock,
                (int)_spnVramGb.Value,
                (int)_spnTdpWatts.Value),

            PartCategory.Motherboard => new Motherboard(
                name,
                brand,
                price,
                stock,
                _cmbSocket.Text.Trim(),
                _cmbMemoryType.Text.Trim(),
                _cmbFormFactor.Text.Trim()),

            PartCategory.Ram => new Ram(
                name,
                brand,
                price,
                stock,
                (int)_spnCapacityGb.Value,
                _cmbMemoryType.Text.Trim(),
                (int)_spnSpeedMhz.Value),

            PartCategory.Storage => new Storage(
                name,
                brand,
                price,
                stock,
                (int)_spnCapacityGb.Value,
                _cmbStorageType.Text.Trim()),

            PartCategory.PowerSupply => new PowerSupply(
                name,
                brand,
                price,
                stock,
                (int)_spnWattage.Value,
                _cmbEfficiencyRating.Text.Trim()),

            PartCategory.PcCase => new PcCase(
                name,
                brand,
                price,
                stock,
                _txtSupportedFormFactors.Text.Trim()),

            _ => throw new InvalidOperationException("Unsupported part category.")
        };

        created.Id = _editingPartId;
        ResultPart = created;
        TargetStockQuantity = stock;

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record CategoryOption(PartCategory Category, string Caption);
}
