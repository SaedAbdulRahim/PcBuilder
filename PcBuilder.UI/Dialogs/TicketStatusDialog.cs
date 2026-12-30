using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraEditors.DXErrorProvider;
using PcBuilder.Business.Services;
using PcBuilder.Entities.Entities;
using PcBuilder.Entities.Enums;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// DevExpress modal dialog enforcing valid next <see cref="TicketStatus"/> choices via <see cref="TicketStatusWorkflow"/>.
/// </summary>
public sealed class TicketStatusDialog : XtraForm
{
    private readonly DXErrorProvider _errorProvider = new();
    private readonly LookUpEdit _lkpNextStatus = new();
    private readonly CheckEdit _chkSetFinalCost = new();
    private readonly SpinEdit _spnFinalCost = new();
    private readonly MemoEdit _txtNote = new();

    public TicketStatus SelectedNewStatus { get; private set; }
    public string? StatusNote { get; private set; }
    public decimal? FinalCost { get; private set; }

    public TicketStatusDialog(RepairTicket ticket, IReadOnlyList<TicketStatus> allowedNextStatuses)
    {
        ArgumentNullException.ThrowIfNull(ticket);
        ArgumentNullException.ThrowIfNull(allowedNextStatuses);

        Text = $"Servis Durumu Güncelle — Kayıt #{ticket.Id}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(490, 340);

        _errorProvider.ContainerControl = this;

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 2,
            RowCount = 5
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        var txtCurrentStatus = new TextEdit
        {
            Dock = DockStyle.Fill,
            Text = TicketStatusWorkflow.GetStatusLabel(ticket.Status),
            ReadOnly = true
        };

        var statusOptions = allowedNextStatuses
            .Select(s => new StatusOption(s, TicketStatusWorkflow.GetStatusLabel(s)))
            .ToList();

        _lkpNextStatus.Dock = DockStyle.Fill;
        _lkpNextStatus.Properties.DataSource = statusOptions;
        _lkpNextStatus.Properties.DisplayMember = nameof(StatusOption.Caption);
        _lkpNextStatus.Properties.ValueMember = nameof(StatusOption.Status);
        _lkpNextStatus.Properties.NullText = "Yeni durum seçin...";
        _lkpNextStatus.Properties.ShowHeader = false;
        _lkpNextStatus.Properties.Columns.Add(new LookUpColumnInfo(nameof(StatusOption.Caption), "Durum"));
        if (statusOptions.Count > 0)
        {
            _lkpNextStatus.EditValue = statusOptions[0].Status;
        }

        _lkpNextStatus.EditValueChanged += (_, _) =>
        {
            if (_lkpNextStatus.EditValue is TicketStatus next &&
                next is TicketStatus.Ready or TicketStatus.Delivered)
            {
                _chkSetFinalCost.Checked = true;
            }
        };

        var costPanel = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Margin = Padding.Empty
        };
        costPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 115F));
        costPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

        _chkSetFinalCost.Text = "Belirle";
        _chkSetFinalCost.Dock = DockStyle.Fill;
        _chkSetFinalCost.Checked = ticket.FinalCost.HasValue ||
            (statusOptions.Count > 0 && statusOptions[0].Status is TicketStatus.Ready or TicketStatus.Delivered);

        _spnFinalCost.Dock = DockStyle.Fill;
        _spnFinalCost.Properties.IsFloatValue = true;
        _spnFinalCost.Properties.MinValue = 0m;
        _spnFinalCost.Properties.MaxValue = 9_999_999m;
        _spnFinalCost.Properties.Increment = 250m;
        _spnFinalCost.Properties.DisplayFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spnFinalCost.Properties.DisplayFormat.FormatString = "N2";
        _spnFinalCost.Properties.EditFormat.FormatType = DevExpress.Utils.FormatType.Numeric;
        _spnFinalCost.Properties.EditFormat.FormatString = "N2";
        _spnFinalCost.Value = ticket.FinalCost ?? ticket.EstimatedCost;
        _spnFinalCost.Enabled = _chkSetFinalCost.Checked;

        _chkSetFinalCost.CheckedChanged += (_, _) => _spnFinalCost.Enabled = _chkSetFinalCost.Checked;

        costPanel.Controls.Add(_chkSetFinalCost, 0, 0);
        costPanel.Controls.Add(_spnFinalCost, 1, 0);

        _txtNote.Dock = DockStyle.Fill;
        _txtNote.Properties.NullValuePrompt = "Durum geçişi için açıklama veya teknik servis notu girin (isteğe bağlı)...";

        AddRow(layout, 0, "Mevcut Durum", txtCurrentStatus);
        AddRow(layout, 1, "Yeni Durum *", _lkpNextStatus);
        AddRow(layout, 2, "Kesin Tutar (₺)", costPanel);
        AddRow(layout, 3, "Durum Notu", _txtNote);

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

        var btnUpdate = new SimpleButton
        {
            Text = "Durumu Güncelle",
            Width = 136,
            Height = 32
        };
        btnUpdate.Click += OnUpdateClicked;

        buttonPanel.Controls.Add(btnCancel);
        buttonPanel.Controls.Add(btnUpdate);

        layout.Controls.Add(buttonPanel, 0, 4);
        layout.SetColumnSpan(buttonPanel, 2);

        Controls.Add(layout);

        AcceptButton = btnUpdate;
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

    private void OnUpdateClicked(object? sender, EventArgs e)
    {
        _errorProvider.ClearErrors();

        if (_lkpNextStatus.EditValue is not TicketStatus nextStatus)
        {
            _errorProvider.SetError(_lkpNextStatus, "Geçiş yapılacak yeni durumu seçin.");
            return;
        }

        SelectedNewStatus = nextStatus;
        StatusNote = string.IsNullOrWhiteSpace(_txtNote.Text) ? null : _txtNote.Text.Trim();
        FinalCost = _chkSetFinalCost.Checked ? _spnFinalCost.Value : null;

        DialogResult = DialogResult.OK;
        Close();
    }

    private sealed record StatusOption(TicketStatus Status, string Caption);
}
