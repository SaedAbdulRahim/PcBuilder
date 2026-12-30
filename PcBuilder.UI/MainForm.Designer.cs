namespace PcBuilder.UI
{
    partial class MainForm
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null!;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            components = new System.ComponentModel.Container();
            fluentDesignFormContainer1 = new DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormContainer();
            accordionControl1 = new DevExpress.XtraBars.Navigation.AccordionControl();
            navGroupBrand = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            navDashboard = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            navCustomers = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            navTickets = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            navParts = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            navBuilder = new DevExpress.XtraBars.Navigation.AccordionControlElement();
            fluentDesignFormControl1 = new DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl();
            fluentFormDefaultManager1 = new DevExpress.XtraBars.FluentDesignSystem.FluentFormDefaultManager(components);
            barCheckDarkMode = new DevExpress.XtraBars.BarCheckItem();
            ((System.ComponentModel.ISupportInitialize)accordionControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)fluentDesignFormControl1).BeginInit();
            ((System.ComponentModel.ISupportInitialize)fluentFormDefaultManager1).BeginInit();
            SuspendLayout();
            // 
            // fluentDesignFormContainer1
            // 
            fluentDesignFormContainer1.Dock = System.Windows.Forms.DockStyle.Fill;
            fluentDesignFormContainer1.Location = new System.Drawing.Point(260, 46);
            fluentDesignFormContainer1.Name = "fluentDesignFormContainer1";
            fluentDesignFormContainer1.Size = new System.Drawing.Size(1020, 714);
            fluentDesignFormContainer1.TabIndex = 0;
            // 
            // accordionControl1
            // 
            accordionControl1.AllowItemSelection = true;
            accordionControl1.Dock = System.Windows.Forms.DockStyle.Left;
            accordionControl1.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[]
            {
                navGroupBrand
            });
            accordionControl1.Location = new System.Drawing.Point(0, 46);
            accordionControl1.Name = "accordionControl1";
            accordionControl1.ScrollBarMode = DevExpress.XtraBars.Navigation.ScrollBarMode.Touch;
            accordionControl1.Size = new System.Drawing.Size(260, 714);
            accordionControl1.TabIndex = 1;
            accordionControl1.ViewType = DevExpress.XtraBars.Navigation.AccordionControlViewType.HamburgerMenu;
            // 
            // navGroupBrand
            // 
            navGroupBrand.Elements.AddRange(new DevExpress.XtraBars.Navigation.AccordionControlElement[]
            {
                navDashboard,
                navCustomers,
                navTickets,
                navParts,
                navBuilder
            });
            navGroupBrand.Expanded = true;
            navGroupBrand.Name = "navGroupBrand";
            navGroupBrand.Text = "PcBuilder";
            // 
            // navDashboard
            // 
            navDashboard.Name = "navDashboard";
            navDashboard.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            navDashboard.Tag = "dashboard";
            navDashboard.Text = "Ana Sayfa";
            // 
            // navCustomers
            // 
            navCustomers.Name = "navCustomers";
            navCustomers.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            navCustomers.Tag = "customers";
            navCustomers.Text = "Müşteriler & Cihazlar";
            // 
            // navTickets
            // 
            navTickets.Name = "navTickets";
            navTickets.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            navTickets.Tag = "tickets";
            navTickets.Text = "Teknik Servis";
            // 
            // navParts
            // 
            navParts.Name = "navParts";
            navParts.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            navParts.Tag = "parts";
            navParts.Text = "Parça Stok";
            // 
            // navBuilder
            // 
            navBuilder.Name = "navBuilder";
            navBuilder.Style = DevExpress.XtraBars.Navigation.ElementStyle.Item;
            navBuilder.Tag = "builder";
            navBuilder.Text = "PC Toplama";
            // 
            // fluentDesignFormControl1
            // 
            fluentDesignFormControl1.FluentDesignForm = this;
            fluentDesignFormControl1.Items.AddRange(new DevExpress.XtraBars.BarItem[]
            {
                barCheckDarkMode
            });
            fluentDesignFormControl1.Location = new System.Drawing.Point(0, 0);
            fluentDesignFormControl1.Manager = fluentFormDefaultManager1;
            fluentDesignFormControl1.Name = "fluentDesignFormControl1";
            fluentDesignFormControl1.Size = new System.Drawing.Size(1280, 46);
            fluentDesignFormControl1.TabIndex = 2;
            fluentDesignFormControl1.TabStop = false;
            fluentDesignFormControl1.TitleItemLinks.AddRange(new DevExpress.XtraBars.BarItem[]
            {
                barCheckDarkMode
            });
            // 
            // fluentFormDefaultManager1
            // 
            fluentFormDefaultManager1.Form = this;
            fluentFormDefaultManager1.Items.AddRange(new DevExpress.XtraBars.BarItem[]
            {
                barCheckDarkMode
            });
            fluentFormDefaultManager1.MaxItemId = 2;
            // 
            // barCheckDarkMode
            // 
            barCheckDarkMode.Caption = "Karanlık Mod";
            barCheckDarkMode.Id = 1;
            barCheckDarkMode.Name = "barCheckDarkMode";
            barCheckDarkMode.PaintStyle = DevExpress.XtraBars.BarItemPaintStyle.CaptionGlyph;
            // 
            // MainForm
            // 
            AutoScaleDimensions = new System.Drawing.SizeF(9F, 19F);
            AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            ClientSize = new System.Drawing.Size(1280, 760);
            ControlContainer = fluentDesignFormContainer1;
            Controls.Add(fluentDesignFormContainer1);
            Controls.Add(accordionControl1);
            Controls.Add(fluentDesignFormControl1);
            FluentDesignFormControl = fluentDesignFormControl1;
            MinimumSize = new System.Drawing.Size(1160, 700);
            Name = "MainForm";
            NavigationControl = accordionControl1;
            StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            Text = "PcBuilder — Teknik Servis ve Sistem Toplama Otomasyonu";
            ((System.ComponentModel.ISupportInitialize)accordionControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)fluentDesignFormControl1).EndInit();
            ((System.ComponentModel.ISupportInitialize)fluentFormDefaultManager1).EndInit();
            ResumeLayout(false);
        }

        #endregion

        private DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormContainer fluentDesignFormContainer1 = null!;
        private DevExpress.XtraBars.Navigation.AccordionControl accordionControl1 = null!;
        private DevExpress.XtraBars.FluentDesignSystem.FluentDesignFormControl fluentDesignFormControl1 = null!;
        private DevExpress.XtraBars.FluentDesignSystem.FluentFormDefaultManager fluentFormDefaultManager1 = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navGroupBrand = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navDashboard = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navCustomers = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navTickets = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navParts = null!;
        private DevExpress.XtraBars.Navigation.AccordionControlElement navBuilder = null!;
        private DevExpress.XtraBars.BarCheckItem barCheckDarkMode = null!;
    }
}
