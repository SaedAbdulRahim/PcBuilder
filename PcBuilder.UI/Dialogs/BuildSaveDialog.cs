using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Entities.Entities;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Modal dialog collecting build name, optional customer link, and notes before saving a custom PC build.
/// </summary>
public sealed class BuildSaveDialog : XtraForm
{
    private readonly DXErrorProvider _errorProvider = new();
    private readonly TextEdit _txtBuildName = new();
    private readonly LookUpEdit _lkpCustomer = new();
    private readonly MemoEdit _txtNotes = new();

    public string BuildName { get; private set; } = string.Empty;
    public int? SelectedCustomerId { get; private set; }
    public string? Notes { get; private set; }

    public BuildSaveDialog(
        IReadOnlyList<Customer> customers,
        int partCount,
        decimal totalPrice,
        string? defaultBuildName = null,
        string? defaultNotes = null)
    {
        ArgumentNullException.ThrowIfNull(customers);

        Text = "PC Sistemini Kaydet";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(500, 340);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        var lblSummary = new LabelControl
        {
            Dock = DockStyle.Fill,
            AllowHtmlString = true,
            Text = $"Seçilen Bileşen: <b>{partCount} adet</b>   |   Toplam Tutar: <b>{totalPrice:N2} ₺</b>"
        };

        _txtBuildName.Dock = DockStyle.Fill;
        _txtBuildName.Properties.NullValuePrompt = "Örn: 2K AM5 Oyuncu Sistemi";
        if (!string.IsNullOrWhiteSpace(defaultBuildName))
        {
            _txtBuildName.Text = defaultBuildName;
        }

        var customerOptions = new List<CustomerOption>
        {
            new(0, "— Müşteri Seçilmedi (Genel / Vitrin) —", "—")
        };
        customerOptions.AddRange(customers.Select(c => new CustomerOption(c.Id, c.FullName, c.Phone)));

        _lkpCustomer.Dock = DockStyle.Fill;
        _lkpCustomer.Properties.DataSource = customerOptions;
        _lkpCustomer.Properties.DisplayMember = nameof(CustomerOption.FullName);
        _lkpCustomer.Properties.ValueMember = nameof(CustomerOption.Id);
        _lkpCustomer.Properties.PopupWidth = 420;
        _lkpCustomer.Properties.Columns.Add(new LookUpColumnInfo(nameof(CustomerOption.FullName), "Müşteri", 240));
        _lkpCustomer.Properties.Columns.Add(new LookUpColumnInfo(nameof(CustomerOption.Phone), "Telefon", 145));
        _lkpCustomer.EditValue = 0;

        _txtNotes.Dock = DockStyle.Fill;
        _txtNotes.Properties.NullValuePrompt = "İsteğe bağlı sistem açıklaması veya kullanım amacı notu...";
        if (!string.IsNullOrWhiteSpace(defaultNotes))
        {
            _txtNotes.Text = defaultNotes;
        }

        layout.Controls.Add(lblSummary, 0, 0);
        layout.SetColumnSpan(lblSummary, 2);

        AddRow(layout, 1, "Sistem Adı *", _txtBuildName);
        AddRow(layout, 2, "Müşteri (Opsiyonel)", _lkpCustomer);
        AddRow(layout, 3, "Notlar", _txtNotes);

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
            Text = "Sistemi Kaydet",
            Width = 128,
            Height = 32
        };
        btnSave.Click += OnSaveClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnSave);

        layout.Controls.Add(buttonPanel, 0, 4);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = btnSave;
        CancelButton = btnCancel;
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

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();

        if (string.IsNullOrWhiteSpace(_txtBuildName.Text))
        {
            _errorProvider.SetError(_txtBuildName, "Sistem adı zorunludur.");
            return;
        }

        BuildName = _txtBuildName.Text.Trim();
        SelectedCustomerId = _lkpCustomer.EditValue is int cid && cid > 0 ? cid : null;
        Notes = string.IsNullOrWhiteSpace(_txtNotes.Text) ? null : _txtNotes.Text.Trim();

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record CustomerOption(int Id, string FullName, string Phone);
}
