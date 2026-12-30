using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// DevExpress modal dialog for registering a new device under a selected customer.
/// </summary>
public sealed class DeviceEditDialog : XtraForm
{
    private readonly int _customerId;
    private readonly DXErrorProvider _errorProvider = new();
    private readonly LookUpEdit _lkpDeviceType = new();
    private readonly TextEdit _txtBrand = new();
    private readonly TextEdit _txtModel = new();
    private readonly TextEdit _txtSerialNumber = new();

    public Device? ResultDevice { get; private set; }

    public DeviceEditDialog(int customerId, string customerFullName)
    {
        _customerId = customerId;

        Text = "Müşteriye Yeni Cihaz Ekle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 290);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        for (var i = 0; i < 5; i++)
        {
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        }
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var txtOwner = new TextEdit
        {
            Dock = DockStyle.Fill,
            Text = customerFullName,
            ReadOnly = true
        };

        var typeItems = UiDisplayHelper.GetDeviceTypeOptions()
            .Select(kv => new DeviceTypeOption(kv.Key, kv.Value))
            .ToList();

        _lkpDeviceType.Dock = DockStyle.Fill;
        _lkpDeviceType.Properties.DataSource = typeItems;
        _lkpDeviceType.Properties.DisplayMember = nameof(DeviceTypeOption.Caption);
        _lkpDeviceType.Properties.ValueMember = nameof(DeviceTypeOption.Value);
        _lkpDeviceType.Properties.NullText = "Cihaz türü seçin...";
        _lkpDeviceType.Properties.ShowHeader = false;
        _lkpDeviceType.Properties.Columns.Add(new LookUpColumnInfo(nameof(DeviceTypeOption.Caption), "Tür"));
        _lkpDeviceType.EditValue = DeviceType.Laptop;

        _txtBrand.Dock = DockStyle.Fill;
        _txtBrand.Properties.NullValuePrompt = "Örn: ASUS, Monster, Lenovo";
        _txtModel.Dock = DockStyle.Fill;
        _txtModel.Properties.NullValuePrompt = "Örn: ROG Strix G16";
        _txtSerialNumber.Dock = DockStyle.Fill;
        _txtSerialNumber.Properties.NullValuePrompt = "Benzersiz seri numarası";

        AddRow(layout, 0, "Müşteri", txtOwner);
        AddRow(layout, 1, "Cihaz Türü *", _lkpDeviceType);
        AddRow(layout, 2, "Marka *", _txtBrand);
        AddRow(layout, 3, "Model *", _txtModel);
        AddRow(layout, 4, "Seri Numarası *", _txtSerialNumber);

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
            Text = "Cihazı Ekle",
            Width = 112,
            Height = 32
        };
        btnSave.Click += OnSaveClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnSave);

        layout.Controls.Add(buttonPanel, 0, 5);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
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

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();
        var hasError = false;

        if (_lkpDeviceType.EditValue is not DeviceType selectedType)
        {
            _errorProvider.SetError(_lkpDeviceType, "Cihaz türü seçilmelidir.");
            selectedType = DeviceType.Laptop;
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtBrand.Text))
        {
            _errorProvider.SetError(_txtBrand, "Marka alanı zorunludur.");
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtModel.Text))
        {
            _errorProvider.SetError(_txtModel, "Model alanı zorunludur.");
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtSerialNumber.Text))
        {
            _errorProvider.SetError(_txtSerialNumber, "Seri numarası zorunludur.");
            hasError = true;
        }

        if (hasError)
        {
            return;
        }

        ResultDevice = new Device(
            _customerId,
            _txtBrand.Text.Trim(),
            _txtModel.Text.Trim(),
            _txtSerialNumber.Text.Trim(),
            selectedType);

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record DeviceTypeOption(DeviceType Value, string Caption);
}
