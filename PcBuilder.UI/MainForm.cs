using DevExpress.XtraBars.FluentDesignSystem;
using DevExpress.XtraBars.Navigation;
using DevExpress.XtraEditors;
using Microsoft.Extensions.DependencyInjection;
using PcBuilder.UI.Views;

namespace PcBuilder.UI;

public partial class MainForm : FluentDesignForm
{
    private const string NavDashboard = "dashboard";
    private const string NavCustomers = "customers";
    private const string NavTickets = "tickets";
    private const string NavParts = "parts";
    private const string NavBuilder = "builder";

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
        ConfigureShellAppearance();
        ConfigureNavigationMenu();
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
            var homeElement = accordionControl1.Elements
                .FirstOrDefault(el => Equals(el.Tag, NavDashboard));

            if (homeElement is not null)
            {
                accordionControl1.SelectElement(homeElement);
            }

            NavigateTo(NavDashboard);
        }
    }

    protected override void OnFormClosed(FormClosedEventArgs e)
    {
        DisposeActiveViewAndScope();
        base.OnFormClosed(e);
    }

    private void ConfigureShellAppearance()
    {
        Text = "PcBuilder — Teknik Servis ve Sistem Toplama Otomasyonu";
        MinimumSize = new Size(1180, 720);
        Size = new Size(1380, 840);
        StartPosition = FormStartPosition.CenterScreen;
    }

    private void ConfigureNavigationMenu()
    {
        accordionControl1.BeginUpdate();
        try
        {
            accordionControl1.Elements.Clear();
            accordionControl1.AllowItemSelection = true;

            var dashboardItem = CreateNavItem("navDashboard", "Ana Sayfa", NavDashboard);
            var customersItem = CreateNavItem("navCustomers", "Müşteriler & Cihazlar", NavCustomers);
            var ticketsItem = CreateNavItem("navTickets", "Teknik Servis", NavTickets);
            var partsItem = CreateNavItem("navParts", "Parça Stok", NavParts);
            var builderItem = CreateNavItem("navBuilder", "PC Toplama", NavBuilder);

            accordionControl1.Elements.AddRange(new[]
            {
                dashboardItem,
                customersItem,
                ticketsItem,
                partsItem,
                builderItem
            });
        }
        finally
        {
            accordionControl1.EndUpdate();
        }

        accordionControl1.ElementClick += OnAccordionElementClick;
    }

    private static AccordionControlElement CreateNavItem(string name, string caption, string routeKey)
    {
        var item = new AccordionControlElement(ElementStyle.Item)
        {
            Name = name,
            Text = caption,
            Tag = routeKey
        };
        item.Appearance.Normal.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
        item.Appearance.Pressed.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        return item;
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
                NavDashboard => nextScope.ServiceProvider.GetRequiredService<DashboardView>(),
                NavCustomers => nextScope.ServiceProvider.GetRequiredService<CustomersView>(),
                NavTickets => nextScope.ServiceProvider.GetRequiredService<RepairTicketsView>(),
                NavParts => new PlaceholderView("Parça Stok ve Envanter Yönetimi", "Faz 6'da eklenecek"),
                NavBuilder => new PlaceholderView("PC Sistem Toplama Sihirbazı", "Faz 6'da eklenecek"),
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
