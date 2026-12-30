using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PcBuilder.Entities.Entities.Hardware;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Quick modal dialog for applying a positive (+) or negative (-) stock delta via <c>IPartService.AdjustStockAsync</c>.
/// </summary>
public sealed class PartStockAdjustDialog : XtraForm
{
    private readonly int _currentStock;
    private readonly RadioGroup _rgOperation = new();
    private readonly SpinEdit _spnQuantity = new();
    private readonly LabelControl _lblPreview = new();

    public int QuantityDelta { get; private set; }

    public PartStockAdjustDialog(HardwarePart part)
    {
        ArgumentNullException.ThrowIfNull(part);
        _currentStock = part.StockQuantity;

        Text = "Hızlı Stok Güncelle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(440, 265);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 125F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

        var txtPartName = new TextEdit
        {
            Dock = DockStyle.Fill,
            Text = $"{part.Brand} {part.Name}",
            ReadOnly = true
        };

        _rgOperation.Dock = DockStyle.Fill;
        _rgOperation.Properties.Columns = 2;
        _rgOperation.Properties.Items.Add(new RadioGroupItem(1, "Stok Girişi (+)"));
        _rgOperation.Properties.Items.Add(new RadioGroupItem(-1, "Stok Çıkışı (-)"));
        _rgOperation.EditValue = 1;

        _spnQuantity.Dock = DockStyle.Fill;
        _spnQuantity.Properties.IsFloatValue = false;
        _spnQuantity.Properties.MinValue = 1;
        _spnQuantity.Properties.MaxValue = 10_000;
        _spnQuantity.Value = 1;

        _lblPreview.Dock = DockStyle.Fill;
        _lblPreview.AllowHtmlString = true;

        _rgOperation.EditValueChanged += (_, _) => RefreshPreview();
        _spnQuantity.EditValueChanged += (_, _) => RefreshPreview();

        AddRow(layout, 0, "Parça", txtPartName);
        AddRow(layout, 1, "İşlem Türü", _rgOperation);
        AddRow(layout, 2, "Miktar *", _spnQuantity);
        AddRow(layout, 3, "Stok Özeti", _lblPreview);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0)
        };

        var btnCancel = new SimpleButton
        {
            Text = "İptal",
            Width = 92,
            Height = 32,
            DialogResult = DialogResult.Cancel
        };

        var btnApply = new SimpleButton
        {
            Text = "Uygula",
            Width = 108,
            Height = 32
        };
        btnApply.Click += OnApplyClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnApply);

        layout.Controls.Add(buttonPanel, 0, 4);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = btnApply;
        CancelButton = btnCancel;

        RefreshPreview();
    }

    private static void AddRow(TableLayoutPanel layout, int rowIndex, string caption, Control editor)
    {
        var lbl = new LabelControl
        {
            Text = caption,
            Anchor = AnchorStyles.Left
        };
        layout.Controls.Add(lbl, 0, rowIndex);
        layout.Controls.Add(editor, 1, rowIndex);
    }

    private void RefreshPreview()
    {
        var sign = _rgOperation.EditValue is int s ? s : 1;
        var qty = Math.Max(1, (int)_spnQuantity.Value);
        var projected = _currentStock + (sign * qty);

        var color = projected < 0
            ? "red"
            : projected <= 3
                ? "darkorange"
                : " seagreen";

        _lblPreview.Text = $"Mevcut Stok: <b>{_currentStock}</b>   →   Yeni Stok: <color={color}><b>{projected}</b></color>";
    }

    private void OnApplyClicked(object? sender, EventArgs e)
    {
        var sign = _rgOperation.EditValue is int s ? s : 1;
        var qty = Math.Max(1, (int)_spnQuantity.Value);

        QuantityDelta = sign * qty;
        DialogResult = DialogResult.OK;
        Close();
    }
}
