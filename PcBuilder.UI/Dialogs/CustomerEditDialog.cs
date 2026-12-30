using DevExpress.XtraEditors;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Entities.Entities;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// DevExpress modal dialog for creating or editing a customer record with Turkish validation.
/// </summary>
public sealed class CustomerEditDialog : XtraForm
{
    private readonly DXErrorProvider _errorProvider = new();
    private readonly TextEdit _txtFirstName = new();
    private readonly TextEdit _txtLastName = new();
    private readonly TextEdit _txtPhone = new();
    private readonly TextEdit _txtEmail = new();
    private readonly MemoEdit _txtAddress = new();
    private readonly int _editingCustomerId;

    public Customer? ResultCustomer { get; private set; }

    public CustomerEditDialog(Customer? existingCustomer = null)
    {
        _editingCustomerId = existingCustomer?.Id ?? 0;

        Text = existingCustomer is null ? "Yeni Müşteri Ekle" : "Müşteri Bilgilerini Düzenle";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(460, 350);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46F));

        _txtFirstName.Dock = DockStyle.Fill;
        _txtLastName.Dock = DockStyle.Fill;
        _txtPhone.Dock = DockStyle.Fill;
        _txtPhone.Properties.NullValuePrompt = "+90 5xx xxx xx xx";
        _txtEmail.Dock = DockStyle.Fill;
        _txtEmail.Properties.NullValuePrompt = "ornek@eposta.com";
        _txtAddress.Dock = DockStyle.Fill;

        AddFormRow(layout, 0, "Ad *", _txtFirstName);
        AddFormRow(layout, 1, "Soyad *", _txtLastName);
        AddFormRow(layout, 2, "Telefon *", _txtPhone);
        AddFormRow(layout, 3, "E-posta", _txtEmail);
        AddFormRow(layout, 4, "Adres", _txtAddress);

        var buttonPanel = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0)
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
            Text = "Kaydet",
            Width = 104,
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

        if (existingCustomer is not null)
        {
            _txtFirstName.Text = existingCustomer.FirstName;
            _txtLastName.Text = existingCustomer.LastName;
            _txtPhone.Text = existingCustomer.Phone;
            _txtEmail.Text = existingCustomer.Email ?? string.Empty;
            _txtAddress.Text = existingCustomer.Address ?? string.Empty;
        }
    }

    private static void AddFormRow(TableLayoutPanel layout, int rowIndex, string labelText, Control editor)
    {
        var label = new LabelControl
        {
            Text = labelText,
            Anchor = AnchorStyles.Left,
            AutoSizeMode = LabelAutoSizeMode.Default
        };
        layout.Controls.Add(label, 0, rowIndex);
        layout.Controls.Add(editor, 1, rowIndex);
    }

    private void OnSaveClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();
        var hasError = false;

        if (string.IsNullOrWhiteSpace(_txtFirstName.Text))
        {
            _errorProvider.SetError(_txtFirstName, "Ad alanı zorunludur.");
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtLastName.Text))
        {
            _errorProvider.SetError(_txtLastName, "Soyad alanı zorunludur.");
            hasError = true;
        }

        if (string.IsNullOrWhiteSpace(_txtPhone.Text))
        {
            _errorProvider.SetError(_txtPhone, "Telefon numarası zorunludur.");
            hasError = true;
        }

        var email = _txtEmail.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(email))
        {
            var atIdx = email.IndexOf('@');
            if (atIdx <= 0 || atIdx >= email.Length - 1)
            {
                _errorProvider.SetError(_txtEmail, "Geçerli bir e-posta adresi girin.");
                hasError = true;
            }
        }

        if (hasError)
        {
            return;
        }

        ResultCustomer = new Customer(
            _txtFirstName.Text.Trim(),
            _txtLastName.Text.Trim(),
            _txtPhone.Text.Trim(),
            string.IsNullOrWhiteSpace(email) ? null : email,
            string.IsNullOrWhiteSpace(_txtAddress.Text) ? null : _txtAddress.Text.Trim())
        {
            Id = _editingCustomerId
        };

        DialogResult = DialogResult.OK;
        Close();
    }
}
