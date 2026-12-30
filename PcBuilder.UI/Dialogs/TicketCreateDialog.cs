using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Entities.Entities;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// DevExpress modal dialog for opening a new technical service repair ticket.
/// </summary>
public sealed class TicketCreateDialog : XtraForm
{
    private readonly DXErrorProvider _errorProvider = new();
    private readonly LookUpEdit _lkpDevice = new();
    private readonly LookUpEdit _lkpTechnician = new();
    private readonly MemoEdit _txtFaultDescription = new();
    private readonly SpinEdit _spnEstimatedCost = new();
    private readonly TextEdit _txtInitialNote = new();

    public RepairTicket? ResultTicket { get; private set; }
    public string? InitialNote { get; private set; }

    public TicketCreateDialog(IReadOnlyList<Device> devices, IReadOnlyList<Technician> technicians)
    {
        Text = "Yeni Servis Kaydı Oluştur";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 380);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 145F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        // Device LookUpEdit
        var deviceOptions = devices
            .Select(d => new DeviceOption(
                d.Id,
                d.Customer?.FullName ?? "—",
                $"{d.Brand} {d.Model}",
                d.SerialNumber,
                $"{d.Customer?.FullName ?? "—"} — {d.Brand} {d.Model} ({d.SerialNumber})"))
            .ToList();

        _lkpDevice.Dock = DockStyle.Fill;
        _lkpDevice.Properties.DataSource = deviceOptions;
        _lkpDevice.Properties.DisplayMember = nameof(DeviceOption.DisplayText);
        _lkpDevice.Properties.ValueMember = nameof(DeviceOption.Id);
        _lkpDevice.Properties.NullText = "Müşteri cihazı seçin...";
        _lkpDevice.Properties.PopupWidth = 540;
        _lkpDevice.Properties.Columns.Add(new LookUpColumnInfo(nameof(DeviceOption.CustomerName), "Müşteri", 150));
        _lkpDevice.Properties.Columns.Add(new LookUpColumnInfo(nameof(DeviceOption.DeviceName), "Cihaz", 190));
        _lkpDevice.Properties.Columns.Add(new LookUpColumnInfo(nameof(DeviceOption.SerialNumber), "Seri No", 130));
        if (deviceOptions.Count > 0)
        {
            _lkpDevice.EditValue = deviceOptions[0].Id;
        }

        // Technician LookUpEdit (0 = Unassigned)
        var techOptions = new List<TechnicianOption>
        {
            new(0, "— Henüz Atanmadı —", "—")
        };
        techOptions.AddRange(technicians.Select(t => new TechnicianOption(t.Id, t.FullName, t.Specialty)));

        _lkpTechnician.Dock = DockStyle.Fill;
        _lkpTechnician.Properties.DataSource = techOptions;
        _lkpTechnician.Properties.DisplayMember = nameof(TechnicianOption.FullName);
        _lkpTechnician.Properties.ValueMember = nameof(TechnicianOption.Id);
        _lkpTechnician.Properties.PopupWidth = 420;
        _lkpTechnician.Properties.Columns.Add(new LookUpColumnInfo(nameof(TechnicianOption.FullName), "Teknisyen", 170));
        _lkpTechnician.Properties.Columns.Add(new LookUpColumnInfo(nameof(TechnicianOption.Specialty), "Uzmanlık", 230));
        _lkpTechnician.EditValue = 0;

        _txtFaultDescription.Dock = DockStyle.Fill;
        _txtFaultDescription.Properties.NullValuePrompt = "Müşterinin bildirdiği arıza ve şikayet detaylarını yazın...";

        _spnEstimatedCost.Dock = DockStyle.Fill;
        _spnEstimatedCost.Properties.IsFloatValue = true;
        _spnEstimatedCost.Properties.MinValue = 0m;
        _spnEstimatedCost.Properties.MaxValue = 9_999_999m;
        _spnEstimatedCost.Properties.Increment = 250m;
        _spnEstimatedCost.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spnEstimatedCost.Properties.DisplayFormat.FormatString = "N2";
        _spnEstimatedCost.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spnEstimatedCost.Properties.EditFormat.FormatString = "N2";
        _spnEstimatedCost.Value = 0m;

        _txtInitialNote.Dock = DockStyle.Fill;
        _txtInitialNote.Properties.NullValuePrompt = "İsteğe bağlı ilk kayıt notu (örn: Şarj adaptörü ile teslim alındı)";

        AddRow(layout, 0, "Müşteri Cihazı *", _lkpDevice);
        AddRow(layout, 1, "Atanan Teknisyen", _lkpTechnician);
        AddRow(layout, 2, "Arıza Açıklaması *", _txtFaultDescription);
        AddRow(layout, 3, "Tahmini Tutar (₺)", _spnEstimatedCost);
        AddRow(layout, 4, "İlk Kayıt Notu", _txtInitialNote);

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

        var btnCreate = new SimpleButton
        {
            Text = "Kaydı Oluştur",
            Width = 128,
            Height = 32
        };
        btnCreate.Click += OnCreateClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnCreate);

        layout.Controls.Add(buttonPanel, 0, 5);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = btnCreate;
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

    private void OnCreateClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();
        var hasError = false;

        if (_lkpDevice.EditValue is not int deviceId || deviceId <= 0)
        {
            _errorProvider.SetError(_lkpDevice, "Lütfen kayıt açılacak cihazı seçin.");
            deviceId = 0;
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtFaultDescription.Text))
        {
            _errorProvider.SetError(_txtFaultDescription, "Arıza açıklaması boş bırakılamaz.");
            hasError = true;
        }

        if (_spnEstimatedCost.Value < 0m)
        {
            _errorProvider.SetError(_spnEstimatedCost, "Tahmini tutar negatif olamaz.");
            hasError = true;
        }

        if (hasError)
        {
            return;
        }

        int? technicianId = _lkpTechnician.EditValue is int techId && techId > 0
            ? techId
            : null;

        ResultTicket = new RepairTicket(
            deviceId,
            _txtFaultDescription.Text.Trim(),
            _spnEstimatedCost.Value,
            technicianId);

        InitialNote = string.IsNullOrWhiteSpace(_txtInitialNote.Text)
            ? null
            : _txtInitialNote.Text.Trim();

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record DeviceOption(
        int Id,
        string CustomerName,
        string DeviceName,
        string SerialNumber,
        string DisplayText);

    private sealed record TechnicianOption(int Id, string FullName, string Specialty);
}
