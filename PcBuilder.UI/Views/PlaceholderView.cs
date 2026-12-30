using DevExpress.Utils;
using DevExpress.XtraEditors;

namespace PcBuilder.UI.Views;

/// <summary>
/// Clean placeholder view shown for modules scheduled in upcoming development phases.
/// </summary>
public sealed class PlaceholderView : XtraUserControl
{
    public PlaceholderView(string moduleTitle, string statusMessage = "Faz 6'da eklenecek")
    {
        Padding = new Padding(32);

        var card = new PanelControl
        {
            Dock = DockStyle.Fill,
            BorderStyle = DevExpress.XtraEditors.Controls.BorderStyles.Simple
        };

        var label = new LabelControl
        {
            Dock = DockStyle.Fill,
            AutoSizeMode = LabelAutoSizeMode.None,
            AllowHtmlString = true,
            Text = $"<size=+6><b>{moduleTitle}</b></size><br><br><color=gray><size=+2>{statusMessage}</size></color>"
        };
        label.Appearance.TextOptions.HAlignment = HorzAlignment.Center;
        label.Appearance.TextOptions.VAlignment = VertAlignment.Center;

        card.Controls.Add(label);
        Controls.Add(card);
    }
}
