using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PcBuilder.Business.AI;
using PcBuilder.Business.Common;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Modal dialog presenting structured Turkish AI fault triage results (causes, diagnostic steps,
/// parts to check, and multi-line summary) with 1-click export into the repair ticket's <c>DiagnosisNotes</c>.
/// </summary>
public sealed class AiFaultTriageDialog : XtraForm
{
    private readonly AiFaultTriageResult _triage;
    private readonly Func<string, Task<ServiceResult>> _saveToDiagnosisNotesCallback;
    private readonly SimpleButton _btnSaveToTicket = new();
    private readonly List<MemoEdit> _readOnlyMemos = new();

    private bool _isSaving;

    public bool AppliedToTicket { get; private set; }

    public AiFaultTriageDialog(
        int ticketId,
        string deviceTitle,
        string faultDescription,
        bool canEditTicket,
        AiFaultTriageResult triage,
        Func<string, Task<ServiceResult>> saveToDiagnosisNotesCallback)
    {
        _triage = triage ?? throw new ArgumentNullException(nameof(triage));
        _saveToDiagnosisNotesCallback = saveToDiagnosisNotesCallback ?? throw new ArgumentNullException(nameof(saveToDiagnosisNotesCallback));

        Text = $"AI Arıza Analizi — Servis Kaydı #{ticketId}";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(680, 650);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 4
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50F));

        // Ticket context header
        var lblHeader = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            AllowHtmlString = true,
            Text = $"<b>Cihaz:</b> {deviceTitle}<br><b>Bildirilen Arıza:</b> {faultDescription}"
        };
        lblHeader.Appearance.TextOptions.WordWrap = WordWrap.Wrap;

        // Online / Offline Notice Banner (padded cleanly so no glyph ever overlaps 'Ç' in 'Çevrimdışı')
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

        if (triage.IsOfflineFallback)
        {
            noticeBanner.Appearance.BackColor = Color.FromArgb(254, 243, 199);
            lblNotice.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
            lblNotice.Text = triage.StatusNoticeTr ?? OfflineAiFallbackService.OfflineStatusNotice;
            if (!string.IsNullOrWhiteSpace(triage.FallbackDiagnostic))
            {
                lblNotice.ToolTip = $"Tanı Detayı: {triage.FallbackDiagnostic}";
            }
        }
        else
        {
            noticeBanner.Appearance.BackColor = Color.FromArgb(220, 252, 231);
            lblNotice.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
            lblNotice.Text = "Gemini Yapay Zeka Arıza Teşhis Raporu";
        }
        noticeBanner.Controls.Add(lblNotice);

        // Structured 4-Section Report with generous vertical proportions
        var sectionsGrid = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 3
        };
        sectionsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55F));
        sectionsGrid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45F));
        sectionsGrid.RowStyles.Add(new RowStyle(SizeType.Absolute, 100F)); // Multi-line ~62px MemoEdit inside GroupControl
        sectionsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));
        sectionsGrid.RowStyles.Add(new RowStyle(SizeType.Percent, 50F));

        var grpSummary = CreateReadOnlySection("Özet", triage.SummaryTr);
        sectionsGrid.Controls.Add(grpSummary, 0, 0);
        sectionsGrid.SetColumnSpan(grpSummary, 2);

        var causesText = string.Join(
            Environment.NewLine,
            triage.ProbableCausesTr.Select(c => $"• {c}"));
        var grpCauses = CreateReadOnlySection("Olası Nedenler", causesText);
        sectionsGrid.Controls.Add(grpCauses, 0, 1);

        var partsText = string.Join(
            Environment.NewLine,
            triage.RecommendedPartsToCheckTr.Select(p => $"• {p}"));
        var grpParts = CreateReadOnlySection("Kontrol Edilecek Parçalar", partsText);
        sectionsGrid.Controls.Add(grpParts, 1, 1);

        var stepsText = string.Join(
            Environment.NewLine,
            triage.DiagnosticStepsTr.Select((s, idx) => $"{idx + 1}. {s}"));
        var grpSteps = CreateReadOnlySection("Önerilen Kontrol Adımları", stepsText);
        sectionsGrid.Controls.Add(grpSteps, 0, 2);
        sectionsGrid.SetColumnSpan(grpSteps, 2);

        // Bottom Action Buttons
        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0)
        };

        var btnClose = new SimpleButton
        {
            Text = "Kapat",
            Width = 96,
            Height = 34,
            DialogResult = DialogResult.Cancel
        };

        _btnSaveToTicket.Text = "Teşhis Notlarına Aktar";
        _btnSaveToTicket.Width = 182;
        _btnSaveToTicket.Height = 34;
        _btnSaveToTicket.Enabled = canEditTicket;
        UiThemeHelper.StylePrimaryButton(_btnSaveToTicket);
        if (!canEditTicket)
        {
            _btnSaveToTicket.ToolTip = "Tamamlanmış veya iptal edilmiş servis kayıtlarının teşhis notu değiştirilemez.";
        }
        _btnSaveToTicket.Click += async (_, _) => await SaveToDiagnosisNotesAsync();

        buttonFlow.Controls.Add(btnClose);
        buttonFlow.Controls.Add(_btnSaveToTicket);

        root.Controls.Add(lblHeader, 0, 0);
        root.Controls.Add(noticeBanner, 0, 1);
        root.Controls.Add(sectionsGrid, 0, 2);
        root.Controls.Add(buttonFlow, 0, 3);

        Controls.Add(root);
        CancelButton = btnClose;

        // Clear automatic blue text highlight on initial focus when dialog opens
        Shown += (_, _) =>
        {
            foreach (var memo in _readOnlyMemos)
            {
                memo.SelectionStart = 0;
                memo.SelectionLength = 0;
            }
            btnClose.Focus();
        };
    }

    private GroupControl CreateReadOnlySection(string caption, string content)
    {
        var group = new GroupControl
        {
            Text = caption,
            Dock = DockStyle.Fill,
            Padding = new Padding(8, 6, 8, 6),
            Margin = new Padding(3)
        };

        var memo = new MemoEdit
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            TabStop = false,
            Text = content
        };
        memo.Properties.WordWrap = true;
        _readOnlyMemos.Add(memo);

        group.Controls.Add(memo);
        return group;
    }

    private string FormatFormattedDiagnosisNote()
    {
        var parts = _triage.RecommendedPartsToCheckTr.Count > 0
            ? $" Kontrol Edilecekler: {string.Join(", ", _triage.RecommendedPartsToCheckTr)}."
            : string.Empty;

        return $"[AI Ön Teşhis] {_triage.SummaryTr}{parts}";
    }

    private async Task SaveToDiagnosisNotesAsync()
    {
        if (_isSaving)
        {
            return;
        }

        _isSaving = true;
        _btnSaveToTicket.Enabled = false;
        UseWaitCursor = true;

        try
        {
            var noteText = FormatFormattedDiagnosisNote();
            var result = await _saveToDiagnosisNotesCallback(noteText);
            if (IsDisposed)
            {
                return;
            }

            if (!result.IsSuccess)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage);
                _btnSaveToTicket.Enabled = true;
                return;
            }

            AppliedToTicket = true;
            UiDisplayHelper.ShowInfo(
                this,
                "Yapay zeka ön teşhis özeti servis kaydının teşhis notlarına başarıyla aktarıldı.",
                "Teşhis Notu Güncellendi");

            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _isSaving = false;
            if (!IsDisposed)
            {
                UseWaitCursor = false;
            }
        }
    }
}
