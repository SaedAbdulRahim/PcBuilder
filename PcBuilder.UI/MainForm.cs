using DevExpress.XtraBars;
using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.UI.Helpers;
using PcBuilder.UI.Views;

namespace PcBuilder.UI;

public partial class MainForm : FluentDesignForm
{
    private const string NavDashboardRoute = "dashboard";
    private const string NavCustomersRoute = "customers";
    private const string NavTicketsRoute = "tickets";
    private const string NavPartsRoute = "parts";
    private const string NavBuilderRoute = "builder";

    private readonly IServiceScopeFactory? _scopeFactory;
    private IServiceScope? _activeNavigationScope;
    private XtraUserControl? _activeView;
    private string? _activeRouteKey;

    /// <summary>
    /// Parameterless constructor preserved for Visual Studio WinForms Designer support.
    /// </summary>
    public MainForm()
    {
        InitializeComponent();
        if (UiThemeHelper.AppIcon is not null)
        {
            Icon = UiThemeHelper.AppIcon;
        }
        ApplySidebarIconsAndTypography();
        WireShellEvents();
    }

    [ActivatorUtilitiesConstructor]
    public MainForm(IServiceScopeFactory scopeFactory)
        : this()
    {
        _scopeFactory = scopeFactory ?? throw new ArgumentNullException(nameof(scopeFactory));
    }

    protected override void OnShown(EventArgs e)
    {
        base.OnShown(e);

        if (_scopeFactory is not null && _activeView is null)
        {
            accordionControl1.SelectElement(navDashboard);
            NavigateTo(NavDashboardRoute);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        DisposeActiveViewAndScope();
        base.OnFormClosed(e);
    }

    private void ApplySidebarIconsAndTypography()
    {
        navGroupBrand.Appearance.Normal.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        navGroupBrand.Appearance.Normal.Options.UseFont = true;
        navGroupBrand.ImageOptions.SvgImage = UiThemeHelper.CreateSvgIcon("brand");
        navGroupBrand.ImageOptions.SvgImageSize = new Size(20, 20);

        ConfigureNavElementAppearance(navDashboard, "dashboard");
        ConfigureNavElementAppearance(navCustomers, "customers");
        ConfigureNavElementAppearance(navTickets, "tickets");
        ConfigureNavElementAppearance(navParts, "parts");
        ConfigureNavElementAppearance(navBuilder, "builder");

        barCheckDarkMode.ImageOptions.SvgImage = UiThemeHelper.CreateSvgIcon("moon");
        barCheckDarkMode.ImageOptions.SvgImageSize = new Size(16, 16);
    }

    private static void ConfigureNavElementAppearance(AccordionControlElement item, string iconKey)
    {
        item.Appearance.Normal.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        item.Appearance.Normal.Options.UseFont = true;
        item.Appearance.Pressed.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        item.Appearance.Pressed.Options.UseFont = true;
        item.ImageOptions.SvgImage = UiThemeHelper.CreateSvgIcon(iconKey);
        item.ImageOptions.SvgImageSize = new Size(18, 18);
    }

    private void WireShellEvents()
    {
        accordionControl1.ElementClick += OnAccordionElementClick;
        barCheckDarkMode.CheckedChanged += OnDarkModeToggled;
    }

    private void OnDarkModeToggled(object sender, ItemClickEventArgs e)
    {
        UiThemeHelper.SetDarkMode(barCheckDarkMode.Checked);
    }

    private void OnAccordionElementClick(object sender, ElementClickEventArgs e)
    {
        if (e.Element?.Style != ElementStyle.Item || e.Element.Tag is not string routeKey)
        {
            return;
        }

        NavigateTo(routeKey);
    }

    private void NavigateTo(string routeKey)
    {
        if (_scopeFactory is null)
        {
            return;
        }

        if (string.Equals(_activeRouteKey, routeKey, StringComparison.Ordinal) && _activeView is not null)
        {
            return;
        }

        var nextScope = _scopeFactory.CreateScope();
        XtraUserControl nextView;

        try
        {
            nextView = routeKey switch
            {
                NavDashboardRoute => nextScope.ServiceProvider.GetRequiredService<DashboardView>(),
                NavCustomersRoute => nextScope.ServiceProvider.GetRequiredService<CustomersView>(),
                NavTicketsRoute => nextScope.ServiceProvider.GetRequiredService<RepairTicketsView>(),
                NavPartsRoute => nextScope.ServiceProvider.GetRequiredService<PartsInventoryView>(),
                NavBuilderRoute => nextScope.ServiceProvider.GetRequiredService<PcBuilderView>(),
                _ => nextScope.ServiceProvider.GetRequiredService<DashboardView>()
            };
        }
        catch
        {
            nextScope.Dispose();
            throw;
        }

        fluentDesignFormContainer1.SuspendLayout();
        try
        {
            DisposeActiveViewAndScope();

            nextView.Dock = DockStyle.Fill;
            fluentDesignFormContainer1.Controls.Add(nextView);

            _activeView = nextView;
            _activeNavigationScope = nextScope;
            _activeRouteKey = routeKey;
        }
        finally
        {
            fluentDesignFormContainer1.ResumeLayout(performLayout: true);
        }
    }

    private void DisposeActiveViewAndScope()
    {
        if (_activeView is not null)
        {
            fluentDesignFormContainer1.Controls.Remove(_activeView);
            _activeView.Dispose();
            _activeView = null;
        }

        if (_activeNavigationScope is not null)
        {
            _activeNavigationScope.Dispose();
            _activeNavigationScope = null;
        }
    }
}
