using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// DevExpress modal dialog for attaching an in-stock <see cref="HardwarePart"/> to a repair ticket
/// and surfacing insufficient-stock <see cref="ServiceResult"/> errors cleanly via <see cref="XtraMessageBox"/>.
/// </summary>
public sealed class TicketPartAddDialog : XtraForm
{
    private readonly IReadOnlyList<HardwarePart> _parts;
    private readonly Func<int, int, Task<ServiceResult>> _addPartAction;
    private readonly DXErrorProvider _errorProvider = new();
    private readonly LookUpEdit _lkpPart = new();
    private readonly SpinEdit _spnQuantity = new();
    private readonly LabelControl _lblStockAndPriceSummary = new();
    private readonly SimpleButton _btnAdd;

    private bool _isSubmitting;

    public TicketPartAddDialog(
        int ticketId,
        IReadOnlyList<HardwarePart> inStockParts,
        Func<int, int, Task<ServiceResult>> addPartAction)
    {
        _parts = inStockParts ?? throw new ArgumentNullException(nameof(inStockParts));
        _addPartAction = addPartAction ?? throw new ArgumentNullException(nameof(addPartAction));

        Text = $"Servis Kaydına Parça Ekle — Kayıt #{ticketId}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(580, 260);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 4
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        var partRows = _parts
            .Select(p => new PartLookupOption(
                p.Id,
                UiDisplayHelper.GetPartCategoryLabel(p.Category),
                $"{p.Brand} {p.Name}",
                p.SpecSummary,
                p.StockQuantity,
                p.Price,
                $"{p.Brand} {p.Name}  |  Stok: {p.StockQuantity}  |  {p.Price:N2} ₺"))
            .ToList();

        _lkpPart.Dock = DockStyle.Fill;
        _lkpPart.Properties.DataSource = partRows;
        _lkpPart.Properties.DisplayMember = nameof(PartLookupOption.DisplayText);
        _lkpPart.Properties.ValueMember = nameof(PartLookupOption.Id);
        _lkpPart.Properties.NullText = "Stoktan parça seçin...";
        _lkpPart.Properties.PopupWidth = 680;
        _lkpPart.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartLookupOption.CategoryText), "Kategori", 115));
        _lkpPart.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartLookupOption.PartName), "Parça", 195));
        _lkpPart.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartLookupOption.SpecSummary), "Özellikler", 190));
        _lkpPart.Properties.Columns.Add(new LookUpColumnInfo(nameof(PartLookupOption.StockQuantity), "Stok", 55));

        var priceCol = new LookUpColumnInfo(nameof(PartLookupOption.Price), "Birim Fiyat (₺)", 95)
        {
            FormatType = FormatType.Numeric,
            FormatString = "N2"
        };
        _lkpPart.Properties.Columns.Add(priceCol);

        if (partRows.Count > 0)
        {
            _lkpPart.EditValue = partRows[0].Id;
        }

        _spnQuantity.Dock = DockStyle.Fill;
        _spnQuantity.Properties.IsFloatValue = false;
        _spnQuantity.Properties.MinValue = 1;
        _spnQuantity.Properties.MaxValue = 999;
        _spnQuantity.Value = 1;

        _lkpPart.EditValueChanged += (_, _) => UpdateSummaryLabel();
        _spnQuantity.EditValueChanged += (_, _) => UpdateSummaryLabel();

        _lblStockAndPriceSummary.Dock = DockStyle.Fill;
        _lblStockAndPriceSummary.AutoSizeMode = LabelAutoSizeMode.None;
        _lblStockAndPriceSummary.AllowHtmlString = true;

        AddRow(layout, 0, "Donanım Parçası *", _lkpPart);
        AddRow(layout, 1, "Kullanım Adedi *", _spnQuantity);
        AddRow(layout, 2, "Stok ve Tutar", _lblStockAndPriceSummary);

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

        _btnAdd = new SimpleButton
        {
            Text = "Parçayı Ekle",
            Width = 124,
            Height = 32
        };
        _btnAdd.Click += OnAddClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(_btnAdd);

        layout.Controls.Add(buttonPanel, 0, 3);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = _btnAdd;
        CancelButton = btnCancel;

        UpdateSummaryLabel();
    }

    private static void AddRow(TableLayoutPanel layout, int rowIndex, string caption, Control editor)
    {
        var label = new LabelControl
        {
            Text = caption,
            Anchor = AnchorStyles.Left
        };
        layout.Controls.Add(label, 0, rowIndex);
        layout.Controls.Add(editor, 1, rowIndex);
    }

    private void UpdateSummaryLabel()
    {
        if (_lkpPart.EditValue is not int partId)
        {
            _lblStockAndPriceSummary.Text = "Lütfen listeden bir parça seçin.";
            return;
        }

        var selected = _parts.FirstOrDefault(p => p.Id == partId);
        if (selected is null)
        {
            _lblStockAndPriceSummary.Text = string.Empty;
            return;
        }

        var qty = Math.Max(1, (int)_spnQuantity.Value);
        var lineTotal = selected.Price * qty;
        _lblStockAndPriceSummary.Text =
            $"Mevcut Stok: <b>{selected.StockQuantity}</b> adet   |   Birim Fiyat: <b>{selected.Price:N2} ₺</b>   |   Toplam: <b>{lineTotal:N2} ₺</b>";
    }

    private async void OnAddClicked(object? sender, EventArgs e)
    {
        if (_isSubmitting)
        {
            return;
        }

        _errorProvider.ClearErrors();

        if (_lkpPart.EditValue is not int partId || partId <= 0)
        {
            _errorProvider.SetError(_lkpPart, "Lütfen stoktan bir parça seçin.");
            return;
        }

        var quantity = (int)_spnQuantity.Value;
        if (quantity <= 0)
        {
            _errorProvider.SetError(_spnQuantity, "Adet en az 1 olmalıdır.");
            return;
        }

        _isSubmitting = true;
        _btnAdd.Enabled = false;

        try
        {
            var result = await _addPartAction(partId, quantity);
            if (!result.IsSuccess)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage, "Stok / Parça Ekleme Hatası");
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _isSubmitting = false;
            if (!IsDisposed)
            {
                _btnAdd.Enabled = true;
            }
        }
    }

    private sealed record PartLookupOption(
        int Id,
        string CategoryText,
        string PartName,
        string SpecSummary,
        int StockQuantity,
        decimal Price,
        string DisplayText);
}
