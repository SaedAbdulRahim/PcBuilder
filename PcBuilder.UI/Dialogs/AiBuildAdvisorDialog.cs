using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using PcBuilder.Business.AI;
using PcBuilder.Business.Common;
using PcBuilder.Entities.Entities.Hardware;
using PcBuilder.UI.Helpers;

namespace PcBuilder.UI.Dialogs;

/// <summary>
/// Modal dialog that gathers target TL budget and use case, invokes <see cref="IAiService.RecommendBuildAsync"/>,
/// displays the Turkish explanation (plus offline fallback notice and diagnostic tooltip if used),
/// and applies picks to <c>PcBuilderView</c>.
/// </summary>
public sealed class AiBuildAdvisorDialog : XtraForm
{
    private readonly IReadOnlyList<HardwarePart> _inStockParts;
    private readonly Func<decimal, string, Task<ServiceResult<AiBuildRecommendation>>> _recommendCallback;

    private readonly SpinEdit _spnBudget = new();
    private readonly ComboBoxEdit _cmbUseCase = new();
    private readonly SimpleButton _btnGenerate = new();
    private readonly SimpleButton _btnApply = new();
    private readonly SimpleButton _btnCancel = new();

    private readonly PanelControl _noticeBanner = new();
    private readonly LabelControl _lblNotice = new();
    private readonly MemoEdit _txtPreview = new();

    private bool _isRunning;

    public AiBuildRecommendation? ResultRecommendation { get; private set; }
    public string SelectedUseCase => _cmbUseCase.Text.Trim();
    public decimal SelectedBudgetTl => _spnBudget.Value;

    public AiBuildAdvisorDialog(
        IReadOnlyList<HardwarePart> inStockParts,
        Func<decimal, string, Task<ServiceResult<AiBuildRecommendation>>> recommendCallback)
    {
        _inStockParts = inStockParts ?? throw new ArgumentNullException(nameof(inStockParts));
        _recommendCallback = recommendCallback ?? throw new ArgumentNullException(nameof(recommendCallback));

        Text = "Yapay Zeka (AI) Sistem Toplama Danışmanı";
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterParent;
        ClientSize = new Size(620, 500);

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(18),
            ColumnCount = 1,
            RowCount = 4
        };
        root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 96F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 48F));

        // Top inputs panel
        var inputsTable = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 2
        };
        inputsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 135F));
        inputsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        inputsTable.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 155F));
        inputsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        inputsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));

        _spnBudget.Dock = DockStyle.Fill;
        _spnBudget.Properties.IsFloatValue = true;
        _spnBudget.Properties.MinValue = 5_000m;
        _spnBudget.Properties.MaxValue = 1_000_000m;
        _spnBudget.Properties.Increment = 2_500m;
        _spnBudget.Properties.DisplayFormat.FormatType = FormatType.Numeric;
        _spnBudget.Properties.DisplayFormat.FormatString = "N2";
        _spnBudget.Properties.EditFormat.FormatType = FormatType.Numeric;
        _spnBudget.Properties.EditFormat.FormatString = "N2";
        _spnBudget.Value = 55_000m;

        _cmbUseCase.Dock = DockStyle.Fill;
        _cmbUseCase.Properties.TextEditStyle = TextEditStyles.DisableTextEditor;
        _cmbUseCase.Properties.Items.AddRange(new object[]
        {
            "Oyun",
            "Ofis / Günlük",
            "Yazılım / Render",
            "Genel Amaçlı"
        });
        _cmbUseCase.SelectedIndex = 0;

        _btnGenerate.Text = "Öneri Oluştur";
        _btnGenerate.Dock = DockStyle.Fill;
        _btnGenerate.Margin = new Padding(10, 2, 0, 6);
        UiThemeHelper.StyleAiButton(_btnGenerate);
        _btnGenerate.Click += async (_, _) => await GenerateRecommendationAsync();

        inputsTable.Controls.Add(new LabelControl { Text = "Hedef Bütçe (TL) *", Anchor = AnchorStyles.Left }, 0, 0);
        inputsTable.Controls.Add(_spnBudget, 1, 0);
        inputsTable.Controls.Add(_btnGenerate, 2, 0);
        inputsTable.SetRowSpan(_btnGenerate, 2);

        inputsTable.Controls.Add(new LabelControl { Text = "Kullanım Amacı *", Anchor = AnchorStyles.Left }, 0, 1);
        inputsTable.Controls.Add(_cmbUseCase, 1, 1);

        // Status / Offline Notice Banner (generous left padding prevents any overlap with 'Ç')
        _noticeBanner.Dock = DockStyle.Fill;
        _noticeBanner.BorderStyle = BorderStyles.NoBorder;
        _noticeBanner.Padding = new Padding(14, 6, 14, 6);
        _noticeBanner.Appearance.BackColor = Color.FromArgb(241, 245, 249);
        _noticeBanner.Appearance.Options.UseBackColor = true;

        _lblNotice.Dock = DockStyle.Fill;
        _lblNotice.AutoSizeMode = LabelAutoSizeMode.None;
        _lblNotice.Padding = new Padding(4, 0, 0, 0);
        _lblNotice.Text = "Bütçe ve kullanım amacını seçip 'Öneri Oluştur' butonuna tıklayın.";
        _lblNotice.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        _lblNotice.Appearance.ForeColor = Color.FromArgb(51, 65, 85);
        _lblNotice.Appearance.Options.UseForeColor = true;
        _lblNotice.Appearance.TextOptions.VAlignment = VertAlignment.Center;
        _noticeBanner.Controls.Add(_lblNotice);

        var grpPreview = new GroupControl
        {
            Text = "Önerilen Sistem Özeti ve Açıklama",
            Dock = DockStyle.Fill,
            Padding = new Padding(8)
        };

        _txtPreview.Dock = DockStyle.Fill;
        _txtPreview.ReadOnly = true;
        _txtPreview.Properties.WordWrap = true;
        _txtPreview.Properties.NullValuePrompt = "Yapay zeka sistem önerisi ve Türkçe teknik açıklaması burada görüntülenecek...";
        grpPreview.Controls.Add(_txtPreview);

        var buttonFlow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.RightToLeft,
            Padding = new Padding(0, 8, 0, 0)
        };

        _btnCancel.Text = "İptal";
        _btnCancel.Width = 96;
        _btnCancel.Height = 34;
        _btnCancel.DialogResult = DialogResult.Cancel;

        _btnApply.Text = "Seçimleri Forma Uygula";
        _btnApply.Width = 178;
        _btnApply.Height = 34;
        _btnApply.Enabled = false;
        UiThemeHelper.StylePrimaryButton(_btnApply);
        _btnApply.Click += (_, _) =>
        {
            if (ResultRecommendation is not null)
            {
                DialogResult = DialogResult.OK;
                Close();
            }
        };

        buttonFlow.Controls.Add(_btnCancel);
        buttonFlow.Controls.Add(_btnApply);

        root.Controls.Add(inputsTable, 0, 0);
        root.Controls.Add(_noticeBanner, 0, 1);
        root.Controls.Add(grpPreview, 0, 2);
        root.Controls.Add(buttonFlow, 0, 3);

        Controls.Add(root);
        CancelButton = _btnCancel;
    }

    private async Task GenerateRecommendationAsync()
    {
        if (_isRunning)
        {
            return;
        }

        _isRunning = true;
        SetBusyState(true);

        try
        {
            var budget = _spnBudget.Value;
            var useCase = _cmbUseCase.Text;

            var result = await _recommendCallback(budget, useCase);
            if (IsDisposed)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                UiDisplayHelper.ShowError(this, result.ErrorMessage, "AI Sistem Önerisi Hatası");
                return;
            }

            var rec = result.Data;
            ResultRecommendation = rec;

            if (rec.IsOfflineFallback)
            {
                _noticeBanner.Appearance.BackColor = Color.FromArgb(254, 243, 199);
                _lblNotice.Appearance.ForeColor = Color.FromArgb(146, 64, 14);
                _lblNotice.Text = rec.StatusNoticeTr ?? OfflineAiFallbackService.OfflineStatusNotice;
                _lblNotice.ToolTip = string.IsNullOrWhiteSpace(rec.FallbackDiagnostic)
                    ? string.Empty
                    : $"Tanı Detayı: {rec.FallbackDiagnostic}";
            }
            else
            {
                _noticeBanner.Appearance.BackColor = Color.FromArgb(220, 252, 231);
                _lblNotice.Appearance.ForeColor = Color.FromArgb(22, 101, 52);
                _lblNotice.Text = "Gemini Yapay Zeka önerisi hazırlandı ve uyumluluk kurallarından geçti.";
                _lblNotice.ToolTip = string.Empty;
            }

            var lines = new List<string>
            {
                $"Tahmini Toplam Tutar: {rec.EstimatedTotalTl:N2} ₺  (Hedef Bütçe: {budget:N2} ₺ | Amaç: {useCase})",
                string.Empty,
                "AÇIKLAMA:",
                rec.ExplanationTr,
                string.Empty,
                "SEÇİLEN PARÇALAR:"
            };

            foreach (var (category, partId) in rec.SelectedPartIds.OrderBy(kv => kv.Key))
            {
                var part = _inStockParts.FirstOrDefault(p => p.Id == partId);
                var catLabel = UiDisplayHelper.GetPartCategoryLabel(category);
                if (part is not null)
                {
                    lines.Add($"• {catLabel}: {part.Brand} {part.Name} ({part.GetSpecSummary()}) — {part.Price:N2} ₺");
                }
            }

            _txtPreview.Text = string.Join(Environment.NewLine, lines);
            _txtPreview.SelectionStart = 0;
            _txtPreview.SelectionLength = 0;

            _btnApply.Enabled = true;
            AcceptButton = _btnApply;
        }
        catch (Exception ex)
        {
            if (!IsDisposed)
            {
                UiDisplayHelper.ShowError(this, $"Öneri oluşturulurken beklenmeyen hata oluştu: {ex.Message}");
            }
        }
        finally
        {
            _isRunning = false;
            if (!IsDisposed)
            {
                SetBusyState(false);
            }
        }
    }

    private void SetBusyState(bool busy)
    {
        UseWaitCursor = busy;
        _spnBudget.Enabled = !busy;
        _cmbUseCase.Enabled = !busy;
        _btnGenerate.Enabled = !busy;
        _btnGenerate.Text = busy ? "Analiz Ediliyor..." : "Öneri Oluştur";
        if (busy)
        {
            _btnApply.Enabled = false;
        }
        else if (ResultRecommendation is not null)
        {
            _btnApply.Enabled = true;
        }
    }
}
