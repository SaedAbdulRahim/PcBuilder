using System.IO;
using System.Text;
using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.Utils.Svg;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Grid;

namespace PcBuilder.UI.Helpers;

/// <summary>
/// Centralized WXI visual theme, Light/Dark palette switcher, modern GridView styling,
/// soft status badge coloring, button hierarchy helpers, and vector SVG icons.
/// </summary>
public static class UiThemeHelper
{
    private static readonly Lazy<Icon?> LazyAppIcon = new(LoadEmbeddedAppIcon);

    /// <summary>
    /// Gets the shared multi-resolution application icon loaded from embedded resources.
    /// </summary>
    public static Icon? AppIcon => LazyAppIcon.Value;

    public static bool IsDarkMode { get; private set; }

    public static event EventHandler? ThemeChanged;

    private static Icon? LoadEmbeddedAppIcon()
    {
        try
        {
            var assembly = typeof(UiThemeHelper).Assembly;
            const string resourceName = "PcBuilder.UI.Assets.app.ico";
            using var stream = assembly.GetManifestResourceStream(resourceName);
            if (stream is not null)
            {
                return new Icon(stream);
            }
        }
        catch
        {
            // Fall through to executable icon extraction.
        }

        try
        {
            return Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        }
        catch
        {
            return null;
        }
    }

    /// <summary>
    /// Applies the true Windows 11 WXI Light palette (<c>Default</c>).
    /// </summary>
    public static void ApplyLightPalette()
    {
        IsDarkMode = false;
        UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Default);
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    /// <summary>
    /// Applies the sleek WXI Dark palette (<c>Darkness</c>).
    /// </summary>
    public static void ApplyDarkPalette()
    {
        IsDarkMode = true;
        UserLookAndFeel.Default.SetSkinStyle(SkinSvgPalette.WXI.Darkness);
        ThemeChanged?.Invoke(null, EventArgs.Empty);
    }

    public static void SetDarkMode(bool enableDark)
    {
        if (enableDark)
        {
            ApplyDarkPalette();
        }
        else
        {
            ApplyLightPalette();
        }
    }

    /// <summary>
    /// Applies spacious, modern Windows 11 styling to a read-only DevExpress <see cref="GridView"/>.
    /// </summary>
    public static void ApplyModernGridStyle(
        GridView view,
        bool showAutoFilterRow = false,
        bool columnAutoWidth = false)
    {
        ArgumentNullException.ThrowIfNull(view);

        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;

        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        view.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ShowAutoFilterRow = showAutoFilterRow;
        view.OptionsView.ColumnAutoWidth = columnAutoWidth;

        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;

        view.RowHeight = 36;
        view.ColumnPanelRowHeight = 38;

        view.Appearance.HeaderPanel.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        view.Appearance.HeaderPanel.Options.UseFont = true;
        view.Appearance.Row.Font = new Font("Segoe UI", 9.25F, FontStyle.Regular);
        view.Appearance.Row.Options.UseFont = true;
    }

    /// <summary>
    /// Auto-fits visible columns after data binding and ensures minimum header width so Turkish captions never truncate.
    /// Snapshots the columns collection first because mutating <see cref="GridColumn.Width"/> updates <c>VisibleColumns</c>.
    /// </summary>
    public static void AutoFitGridColumns(GridView view, int maxColumnWidth = 340)
    {
        ArgumentNullException.ThrowIfNull(view);

        if (view.OptionsView.ColumnAutoWidth ||
            view.GridControl is null ||
            view.GridControl.IsDisposed ||
            view.Columns.Count == 0)
        {
            return;
        }

        view.BestFitMaxRowCount = 50;
        view.BestFitColumns();

        var columnsSnapshot = view.Columns
            .Cast<GridColumn>()
            .Where(c => c.Visible)
            .ToList();

        if (columnsSnapshot.Count == 0)
        {
            return;
        }

        view.BeginUpdate();
        try
        {
            foreach (var col in columnsSnapshot)
            {
                var padded = Math.Max(col.MinWidth > 0 ? col.MinWidth : 70, col.Width + 16);
                col.Width = Math.Min(padded, maxColumnWidth);
            }
        }
        finally
        {
            view.EndUpdate();
        }
    }

    /// <summary>
    /// Creates a consistent page header with a bold 18pt title, muted 9.5pt subtitle, and optional right-side action control.
    /// </summary>
    public static PanelControl CreatePageHeader(
        string title,
        string subtitle,
        Control? rightActionControl = null)
    {
        var panel = new PanelControl
        {
            Dock = DockStyle.Top,
            Height = 66,
            BorderStyle = BorderStyles.NoBorder,
            Padding = new Padding(2, 0, 2, 10)
        };

        var textStack = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = rightActionControl is null ? 1 : 2,
            RowCount = 2,
            Margin = Padding.Empty
        };
        textStack.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
        if (rightActionControl is not null)
        {
            textStack.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
        }
        textStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        textStack.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));

        var lblTitle = new LabelControl
        {
            Text = title,
            Anchor = AnchorStyles.Left | AnchorStyles.Bottom,
            Margin = new Padding(0, 0, 0, 1)
        };
        lblTitle.Appearance.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        lblTitle.Appearance.Options.UseFont = true;

        var lblSubtitle = new LabelControl
        {
            Text = subtitle,
            Anchor = AnchorStyles.Left | AnchorStyles.Top,
            Margin = Padding.Empty
        };
        lblSubtitle.Appearance.Font = new Font("Segoe UI", 9.5F, FontStyle.Regular);
        lblSubtitle.Appearance.ForeColor = Color.FromArgb(120, 130, 145);
        lblSubtitle.Appearance.Options.UseFont = true;
        lblSubtitle.Appearance.Options.UseForeColor = true;

        textStack.Controls.Add(lblTitle, 0, 0);
        textStack.Controls.Add(lblSubtitle, 0, 1);

        if (rightActionControl is not null)
        {
            rightActionControl.Anchor = AnchorStyles.Right;
            rightActionControl.Margin = new Padding(12, 8, 0, 0);
            textStack.Controls.Add(rightActionControl, 1, 0);
            textStack.SetRowSpan(rightActionControl, 2);
        }

        panel.Controls.Add(textStack);
        return panel;
    }

    /// <summary>
    /// Styles Turkish <c>TicketStatus</c> cells with soft, readable badge fills in both Light and Dark modes.
    /// </summary>
    public static void ApplyStatusCellStyling(GridView view, string statusColumnName)
    {
        ArgumentNullException.ThrowIfNull(view);

        view.RowCellStyle += (_, e) =>
        {
            if (!string.Equals(e.Column.FieldName, statusColumnName, StringComparison.Ordinal))
            {
                return;
            }

            var statusText = e.CellValue as string;
            if (string.IsNullOrWhiteSpace(statusText))
            {
                return;
            }

            var (back, fore) = GetStatusBadgePalette(statusText, IsDarkMode);
            e.Appearance.BackColor = back;
            e.Appearance.ForeColor = fore;
            e.Appearance.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            e.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        };
    }

    private static (Color Back, Color Fore) GetStatusBadgePalette(string statusText, bool dark)
    {
        return statusText switch
        {
            "Teslime Hazır" => dark
                ? (Color.FromArgb(20, 83, 45), Color.FromArgb(187, 247, 208))
                : (Color.FromArgb(220, 252, 231), Color.FromArgb(22, 101, 52)),

            "Teslim Edildi" => dark
                ? (Color.FromArgb(19, 78, 74), Color.FromArgb(153, 246, 228))
                : (Color.FromArgb(204, 251, 241), Color.FromArgb(17, 94, 89)),

            "Parça Bekleniyor" => dark
                ? (Color.FromArgb(120, 53, 15), Color.FromArgb(253, 230, 138))
                : (Color.FromArgb(254, 243, 199), Color.FromArgb(146, 64, 14)),

            "Onarımda" => dark
                ? (Color.FromArgb(30, 58, 138), Color.FromArgb(191, 219, 254))
                : (Color.FromArgb(219, 234, 254), Color.FromArgb(30, 64, 175)),

            "Arıza Tespiti Yapılıyor" => dark
                ? (Color.FromArgb(49, 46, 129), Color.FromArgb(199, 210, 254))
                : (Color.FromArgb(224, 231, 255), Color.FromArgb(55, 48, 163)),

            "Teslim Alındı" => dark
                ? (Color.FromArgb(51, 65, 85), Color.FromArgb(226, 232, 240))
                : (Color.FromArgb(241, 245, 249), Color.FromArgb(51, 65, 85)),

            "İptal Edildi" => dark
                ? (Color.FromArgb(127, 29, 29), Color.FromArgb(254, 202, 202))
                : (Color.FromArgb(254, 226, 226), Color.FromArgb(153, 27, 27)),

            _ => dark
                ? (Color.FromArgb(55, 65, 81), Color.FromArgb(229, 231, 235))
                : (Color.FromArgb(243, 244, 246), Color.FromArgb(55, 65, 81))
        };
    }

    public static void StylePrimaryButton(SimpleButton btn)
    {
        ArgumentNullException.ThrowIfNull(btn);
        btn.Appearance.BackColor = DXSkinColors.FillColors.Primary;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
    }

    public static void StyleDangerButton(SimpleButton btn)
    {
        ArgumentNullException.ThrowIfNull(btn);
        btn.Appearance.BackColor = DXSkinColors.FillColors.Danger;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
    }

    public static void StyleAiButton(SimpleButton btn)
    {
        ArgumentNullException.ThrowIfNull(btn);
        btn.Appearance.BackColor = DXSkinColors.FillColors.Question;
        btn.Appearance.ForeColor = Color.White;
        btn.Appearance.Font = new Font("Segoe UI", 9.25F, FontStyle.Bold);
        btn.Appearance.Options.UseBackColor = true;
        btn.Appearance.Options.UseForeColor = true;
        btn.Appearance.Options.UseFont = true;
    }

    /// <summary>
    /// Creates crisp skin-adaptive 16x16/20x20 vector SVG icons using DevExpress's built-in palette CSS classes
    /// (<c>.Black</c> and <c>.Blue</c> automatically invert cleanly between Light and Dark skins).
    /// </summary>
    public static SvgImage CreateSvgIcon(string iconKey)
    {
        var pathBody = iconKey switch
        {
            // Dashboard grid
            "dashboard" =>
                "<rect x='2' y='2' width='8' height='8' rx='1.5' class='Blue'/>" +
                "<rect x='12' y='2' width='8' height='5' rx='1.5' class='Black'/>" +
                "<rect x='12' y='9' width='8' height='11' rx='1.5' class='Black'/>" +
                "<rect x='2' y='12' width='8' height='8' rx='1.5' class='Black'/>",

            // Customers & Devices
            "customers" =>
                "<circle cx='9' cy='7' r='4' class='Blue'/>" +
                "<path d='M2,19 C2,15.2 5.1,13 9,13 C12.9,13 16,15.2 16,19 Z' class='Black'/>" +
                "<rect x='15' y='4' width='6' height='10' rx='1.2' class='Black'/>",

            // Technical Service wrench/clipboard
            "tickets" =>
                "<path d='M14.7,6.3 C15.1,5.9 15.1,5.3 14.7,4.9 L13.1,3.3 C12.7,2.9 12.1,2.9 11.7,3.3 L4,11 L4,16 L9,16 Z' class='Blue'/>" +
                "<rect x='3' y='18' width='16' height='2.2' rx='1' class='Black'/>",

            // Parts Inventory cube/box
            "parts" =>
                "<polygon points='11,2 20,6.5 11,11 2,6.5' class='Blue'/>" +
                "<polygon points='2,8.5 10,12.5 10,20 2,16' class='Black'/>" +
                "<polygon points='20,8.5 12,12.5 12,20 20,16' class='Black'/>",

            // PC Builder CPU chip
            "builder" =>
                "<rect x='5' y='5' width='12' height='12' rx='2' class='Black'/>" +
                "<rect x='8' y='8' width='6' height='6' rx='1' class='Blue'/>" +
                "<rect x='8' y='2' width='1.8' height='2.5' class='Black'/>" +
                "<rect x='12.2' y='2' width='1.8' height='2.5' class='Black'/>" +
                "<rect x='8' y='17.5' width='1.8' height='2.5' class='Black'/>" +
                "<rect x='12.2' y='17.5' width='1.8' height='2.5' class='Black'/>" +
                "<rect x='2' y='8' width='2.5' height='1.8' class='Black'/>" +
                "<rect x='2' y='12.2' width='2.5' height='1.8' class='Black'/>" +
                "<rect x='17.5' y='8' width='2.5' height='1.8' class='Black'/>" +
                "<rect x='17.5' y='12.2' width='2.5' height='1.8' class='Black'/>",

            // Brand PC tower icon
            "brand" =>
                "<rect x='4' y='2' width='14' height='18' rx='2' class='Blue'/>" +
                "<circle cx='11' cy='15.5' r='1.6' fill='#FFFFFF'/>" +
                "<rect x='7' y='5.5' width='8' height='2' rx='0.8' fill='#FFFFFF'/>",

            // Dark mode crescent moon
            "moon" =>
                "<path d='M14.5,2.5 C10.2,3.1 7,6.8 7,11.2 C7,16.1 10.9,20 15.8,20 C17.5,20 19.1,19.5 20.4,18.6 C16.3,18.9 12.8,15.6 12.8,11.4 C12.8,7.6 15.5,4.4 19.1,3.8 C17.7,2.9 16.1,2.5 14.5,2.5 Z' class='Black'/>",

            _ =>
                "<circle cx='11' cy='11' r='7' class='Blue'/>"
        };

        var svg =
            "<?xml version='1.0' encoding='UTF-8'?>" +
            "<svg xmlns='http://www.w3.org/2000/svg' viewBox='0 0 22 22'>" +
            "<style type='text/css'>.Black{fill:#475569;} .Blue{fill:#2563EB;}</style>" +
            pathBody +
            "</svg>";

        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(svg));
        return SvgImage.FromStream(stream);
    }
}
