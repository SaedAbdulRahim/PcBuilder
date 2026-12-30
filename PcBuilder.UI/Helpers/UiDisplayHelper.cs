using DevExpress.XtraEditors;
using DevExpress.XtraGrid.Views.Grid;
using PcBuilder.Business.Services;
using PcBuilder.Entities.Enums;

namespace PcBuilder.UI.Helpers;

/// <summary>
/// Centralized Turkish UI formatting helpers, message box wrappers, and DevExpress GridView defaults.
/// </summary>
public static class UiDisplayHelper
{
    private static readonly IReadOnlyDictionary<DeviceType, string> DeviceTypeLabels =
        new Dictionary<DeviceType, string>
        {
            [DeviceType.Desktop] = "Masaüstü Bilgisayar",
            [DeviceType.Laptop] = "Dizüstü Bilgisayar",
            [DeviceType.Monitor] = "Monitör",
            [DeviceType.Other] = "Diğer"
        };

    private static readonly IReadOnlyDictionary<PartCategory, string> PartCategoryLabels =
        new Dictionary<PartCategory, string>
        {
            [PartCategory.Cpu] = "İşlemci (CPU)",
            [PartCategory.Gpu] = "Ekran Kartı (GPU)",
            [PartCategory.Motherboard] = "Anakart",
            [PartCategory.Ram] = "Bellek (RAM)",
            [PartCategory.Storage] = "Depolama (SSD/HDD)",
            [PartCategory.PowerSupply] = "Güç Kaynağı (PSU)",
            [PartCategory.PcCase] = "Kasa"
        };

    public static string GetDeviceTypeLabel(DeviceType deviceType) =>
        DeviceTypeLabels.TryGetValue(deviceType, out var label) ? label : deviceType.ToString();

    public static string GetPartCategoryLabel(PartCategory category) =>
        PartCategoryLabels.TryGetValue(category, out var label) ? label : category.ToString();

    public static string GetTicketStatusLabel(TicketStatus status) =>
        TicketStatusWorkflow.GetStatusLabel(status);

    public static IReadOnlyList<KeyValuePair<DeviceType, string>> GetDeviceTypeOptions() =>
        DeviceTypeLabels.ToList();

    public static void ConfigureReadOnlyGrid(GridView view, bool showAutoFilterRow = false)
    {
        view.OptionsBehavior.Editable = false;
        view.OptionsBehavior.ReadOnly = true;
        view.OptionsView.ShowGroupPanel = false;
        view.OptionsView.ShowIndicator = false;
        view.OptionsView.EnableAppearanceEvenRow = true;
        view.OptionsView.ShowAutoFilterRow = showAutoFilterRow;
        view.OptionsSelection.EnableAppearanceFocusedCell = false;
        view.FocusRectStyle = DrawFocusRectStyle.RowFullFocus;
        view.RowHeight = 28;
    }

    public static void ShowError(IWin32Window? owner, string? message, string title = "İşlem Başarısız")
    {
        var text = string.IsNullOrWhiteSpace(message)
            ? "Beklenmeyen bir hata oluştu."
            : message;

        XtraMessageBox.Show(owner, text, title, MessageBoxButtons.OK, MessageBoxIcon.Error);
    }

    public static void ShowWarning(IWin32Window? owner, string message, string title = "Uyarı")
    {
        XtraMessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    public static void ShowInfo(IWin32Window? owner, string message, string title = "Bilgi")
    {
        XtraMessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    public static bool Confirm(IWin32Window? owner, string question, string title = "Onay")
    {
        return XtraMessageBox.Show(
            owner,
            question,
            title,
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question) == DialogResult.Yes;
    }
}
