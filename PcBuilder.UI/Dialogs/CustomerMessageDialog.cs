using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PcBuilder.Business.AI;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Modal dialog presenting an editable AI-generated Turkish SMS / WhatsApp customer message
/// with 1-click clipboard copy (<c>Panoya Kopyala</c>).
/// </summary>
public sealed class CustomerMessageDialog : XtraForm
{
    private readonly MemoEdit _txtMessage = new();
    private readonly LabelControl _lblCharCount = new();

    public CustomerMessageDialog(
        int ticketId,
        string customerSummary,
        AiCustomerMessageDraft draft)
    {
        ArgumentNullException.ThrowIfNull(draft);

        Text = $"Müşteri SMS / WhatsApp Bildirim Taslağı — Kayıt #{ticketId}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(560, 360);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 4
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        var lblRecipient = new LabelControl
        {
            Dock = DockStyle.Fill,
            AllowHtmlString = true,
            Text = $"<b>Alıcı Müşteri:</b> {customerSummary}"
        };

        var noticeBanner = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(14, 6, 14, 6)
        };
        noticeBanner.Appearance.Options.UseBackColor = true;

        var lblNotice = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            Padding = new Padding(4, 0, 0, 0)
        };
        lblNotice.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        lblNotice.Appearance.Options.UseForeColor = true;
        lblNotice.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        if (draft.IsOfflineFallback)
        {
            noticeBanner.Appearance.BackColor = Color.FromArgb(254, 243, 199);
            lblNotice.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
            lblNotice.Text = draft.StatusNoticeTr ?? OfflineAiFallbackService.OfflineStatusNotice;
            if (!string.IsNullOrWhiteSpace(draft.FallbackDiagnostic))
            {
                lblNotice.ToolTip = $"Tanı Detayı: {draft.FallbackDiagnostic}";
            }
        }
        else
        {
            noticeBanner.Appearance.BackColor = Color.FromArgb(220, 252, 231);
            lblNotice.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
            lblNotice.Text = "Gemini Yapay Zeka tarafından müşteriye özel mesaj taslağı oluşturuldu.";
        }
        noticeBanner.Controls.Add(lblNotice);

        var grpMessage = new GroupControl
        {
            Text = "Düzenlenebilir SMS / WhatsApp Mesaj Metni",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _txtMessage.Dock = DockStyle.Fill;
        _txtMessage.Properties.WordWrap = true;
        _txtMessage.Text = draft.MessageTr;
        _txtMessage.EditValueChanged += (_, _) => UpdateCharCounter();
        grpMessage.Controls.Add(_txtMessage);

        var bottomBar = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            Padding = new Padding(0, 8, 0, 0)
        };
        bottomBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        bottomBar.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));

        _lblCharCount.Anchor = AnchorStyles.Left;
        _lblCharCount.Appearance.ForeColor = Color.FromArgb(120, 130, 145);
        _lblCharCount.Appearance.Options.UseForeColor = true;

        var buttonsFlow = new FlowLayoutPanel
        {
            AutoSize = true,
            FlowDirection = FlowDirection.RightToLeft,
            Margin = Padding.Empty
        };

        var btnClose = new SimpleButton
        {
            Text = "Kapat",
            Width = 96,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        var btnCopy = new SimpleButton
        {
            Text = "Panoya Kopyala",
            Width = 148,
            Height = 34
        };
        UiThemeHelper.StylePrimaryButton(btnCopy);
        btnCopy.Click += OnCopyClicked;

        buttonsFlow.Controls.Add(btnClose);
        buttonsFlow.Controls.Add(btnCopy);

        bottomBar.Controls.Add(_lblCharCount, 0, 0);
        bottomBar.Controls.Add(buttonsFlow, 1, 0);

        root.Controls.Add(lblRecipient, 0, 0);
        root.Controls.Add(noticeBanner, 0, 1);
        root.Controls.Add(grpMessage, 0, 2);
        root.Controls.Add(bottomBar, 0, 3);

        Controls.Add(root);
        CancelButton = btnClose;

        UpdateCharCounter();

        Shown += (_, _) =>
        {
            _txtMessage.SelectionStart = 0;
            _txtMessage.SelectionLength = 0;
        };
    }

    private void UpdateCharCounter()
    {
        var len = (_txtMessage.Text ?? string.Empty).Length;
        _lblCharCount.Text = $"Karakter sayısı: {len}";
    }

    private void OnCopyClicked(object? sender, EventArgs e)
    {
        var text = _txtMessage.Text?.Trim();
        if (string.IsNullOrWhiteSpace(text))
        {
            UiDisplayHelper.ShowWarning(this, "Kopyalanacak mesaj metni boş olamaz.");
            return;
        }

        Clipboard.SetText(text);
        UiDisplayHelper.ShowInfo(
            this,
            "Müşteri mesajı panoya kopyalandı. SMS veya WhatsApp ekranına doğrudan yapıştırabilirsiniz.",
            "Panoya Kopyalandı");
    }
}
