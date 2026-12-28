using Microsoft.Win32;
using System;
using System.Configuration;
using System.Drawing;
using System.Windows.Forms;

namespace VGMToolbox
{
    internal static partial class AppTheme
    {
        private static readonly Color Surface = Color.FromArgb(32, 32, 32);
        private static readonly Color Field = Color.FromArgb(48, 48, 48);
        private static readonly Color Text = Color.WhiteSmoke;
        private static readonly Color Highlight = Color.FromArgb(44, 86, 128);

        internal static void Apply(Form form)
        {
            if (SystemInformation.HighContrast) return;
            string mode = ConfigurationManager.AppSettings["Theme"];
            if (String.Equals(mode, "Light", StringComparison.OrdinalIgnoreCase)) return;
            if (!String.Equals(mode, "Dark", StringComparison.OrdinalIgnoreCase))
            {
                const string key = @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
                if (!Object.Equals(Registry.GetValue(key, "AppsUseLightTheme", 1), 0)) return;
            }
            Style(form);
        }

        private static void Style(Control control)
        {
            control.SuspendLayout();
            control.ForeColor = Text;
            if (control is TextBoxBase || control is ListControl || control is TreeView ||
                control is ListView || control is UpDownBase || control.Name == "pnlTitle")
                control.BackColor = Field;
            else if (!(control is Label) && !(control is ButtonBase))
                control.BackColor = Surface;

            var link = control as LinkLabel;
            if (link != null)
            {
                link.LinkColor = Color.LightSkyBlue;
                link.ActiveLinkColor = Color.White;
                link.VisitedLinkColor = Color.Plum;
            }
            var button = control as Button;
            if (button != null)
            {
                button.FlatStyle = FlatStyle.Flat;
                button.FlatAppearance.BorderColor = Color.Gray;
                button.BackColor = Field;
            }
            var combo = control as ComboBox;
            if (combo != null) combo.FlatStyle = FlatStyle.Flat;
            var grid = control as DataGridView;
            if (grid != null)
            {
                grid.EnableHeadersVisualStyles = false;
                grid.BackgroundColor = Surface;
                grid.GridColor = Color.DimGray;
                grid.DefaultCellStyle.BackColor = Field;
                grid.DefaultCellStyle.ForeColor = Text;
                grid.ColumnHeadersDefaultCellStyle.BackColor = Surface;
                grid.ColumnHeadersDefaultCellStyle.ForeColor = Text;
                grid.RowHeadersDefaultCellStyle = grid.ColumnHeadersDefaultCellStyle.Clone();
            }
            StyleNativeControl(control);
            var strip = control as ToolStrip;
            if (strip != null) StyleMenu(strip);
            if (control.ContextMenuStrip != null) StyleMenu(control.ContextMenuStrip);
            foreach (Control child in control.Controls) Style(child);
            control.ResumeLayout();
        }

        private static void StyleMenu(ToolStrip strip)
        {
            strip.Renderer = new ToolStripProfessionalRenderer(new MenuColors());
            strip.BackColor = Surface;
            strip.ForeColor = Text;
            foreach (ToolStripItem item in strip.Items)
            {
                item.ForeColor = Text;
                var menu = item as ToolStripDropDownItem;
                if (menu != null && menu.HasDropDownItems) StyleMenu(menu.DropDown);
            }
        }

        private sealed class MenuColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color MenuStripGradientBegin { get { return Surface; } }
            public override Color MenuStripGradientEnd { get { return Surface; } }
            public override Color StatusStripGradientBegin { get { return Surface; } }
            public override Color StatusStripGradientEnd { get { return Surface; } }
            public override Color ImageMarginGradientBegin { get { return Field; } }
            public override Color ImageMarginGradientMiddle { get { return Field; } }
            public override Color ImageMarginGradientEnd { get { return Field; } }
            public override Color MenuItemSelected { get { return Highlight; } }
            public override Color MenuItemSelectedGradientBegin { get { return Highlight; } }
            public override Color MenuItemSelectedGradientEnd { get { return Highlight; } }
            public override Color MenuItemPressedGradientBegin { get { return Field; } }
            public override Color MenuItemPressedGradientMiddle { get { return Field; } }
            public override Color MenuItemPressedGradientEnd { get { return Field; } }
        }
    }
}
