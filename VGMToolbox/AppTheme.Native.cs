using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace VGMToolbox
{
    internal static partial class AppTheme
    {
        private static readonly Color Muted = Color.FromArgb(164, 164, 164);
        private static readonly Color DisabledField = Color.FromArgb(40, 40, 40);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

        [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
        private static extern int SetWindowTheme(IntPtr window, string appName, string idList);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SendMessage(IntPtr window, int message, IntPtr wParam, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool GetComboBoxInfo(IntPtr window, ref ComboBoxInfo info);

        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr window, out NativeRect bounds);

        [StructLayout(LayoutKind.Sequential)]
        private struct NativeRect
        {
            public int Left, Top, Right, Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct ComboBoxInfo
        {
            public int Size;
            public NativeRect Item, Button;
            public int State;
            public IntPtr Combo, Edit, List;
        }

        private static void StyleNativeControl(Control control)
        {
            if (control is Label || control is ButtonBase)
                control.Paint += PaintDisabledCaption;

            if (control.Parent is UpDownBase && !(control is TextBoxBase))
                control.Paint += PaintSpinButtons;

            var textBox = control as TextBox;
            if (control is ComboBox || (textBox != null && !textBox.Multiline))
                new FieldWindow(control);

            var list = control as ListView;
            if (list != null && list.View == View.Details)
            {
                list.OwnerDraw = true;
                list.DrawColumnHeader += PaintColumnHeader;
                list.DrawItem += (sender, args) => args.DrawDefault = true;
                list.DrawSubItem += (sender, args) => args.DrawDefault = true;
            }

            var progress = control as ProgressBar;
            if (progress != null)
            {
                progress.BackColor = Field;
                progress.ForeColor = Color.FromArgb(64, 168, 116);
            }

            if (control is Form || control is ScrollableControl || control is ScrollBar ||
                control is TextBoxBase || control is ListControl || control is TreeView ||
                control is ListView || control is DataGridView || progress != null)
            {
                // Tool forms create their HWNDs lazily and may recreate them after a style change.
                control.HandleCreated += ApplyWindowTheme;
                if (control.IsHandleCreated) ApplyWindowTheme(control, EventArgs.Empty);
            }
        }

        private static void ApplyWindowTheme(object sender, EventArgs args)
        {
            var control = (Control)sender;
            IntPtr handle = control.Handle;
            if (control is ProgressBar)
            {
                // The visual-style renderer ignores ProgressBar.BackColor and ForeColor.
                SetWindowTheme(handle, "", "");
                return;
            }

            var version = Environment.OSVersion.Version;
            if (version.Major < 10 || version.Build < 17763) return;
            var form = control as Form;
            if (form != null && form.TopLevel)
            {
                const int UseImmersiveDarkMode = 20;
                int enabled = 1;
                if (DwmSetWindowAttribute(handle, UseImmersiveDarkMode, ref enabled, sizeof(int)) != 0)
                    DwmSetWindowAttribute(handle, 19, ref enabled, sizeof(int));

                // Explicit colors also work when the app overrides a light system theme.
                if (version.Build >= 22000)
                {
                    const int CaptionColor = 35, TextColor = 36;
                    int background = ColorTranslator.ToWin32(Surface);
                    int foreground = ColorTranslator.ToWin32(Text);
                    DwmSetWindowAttribute(handle, CaptionColor, ref background, sizeof(int));
                    DwmSetWindowAttribute(handle, TextColor, ref foreground, sizeof(int));
                }
            }

            SetWindowTheme(handle, "DarkMode_Explorer", null);
            if (control is ListView)
            {
                // The separate header HWND paints the unused space after the last column.
                const int LvmGetHeader = 0x101F;
                IntPtr header = SendMessage(handle, LvmGetHeader, IntPtr.Zero, IntPtr.Zero);
                if (header != IntPtr.Zero) SetWindowTheme(header, "DarkMode_ItemsView", null);
            }
            if (control is ComboBox)
            {
                var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };
                if (GetComboBoxInfo(handle, ref info) && info.List != IntPtr.Zero)
                    SetWindowTheme(info.List, "DarkMode_Explorer", null);
            }
        }

        private static void PaintColumnHeader(object sender, DrawListViewColumnHeaderEventArgs e)
        {
            var bounds = e.Bounds;
            if (bounds.Width == 0) return;
            bool hot = (e.State & (ListViewItemStates.Hot | ListViewItemStates.Selected)) != 0;
            using (var brush = new SolidBrush(hot ? Highlight : Surface))
                e.Graphics.FillRectangle(brush, bounds);
            e.Graphics.DrawLine(Pens.DimGray, bounds.Right - 1, bounds.Top, bounds.Right - 1, bounds.Bottom - 1);

            bounds.Inflate(-(int)Math.Round(4 * e.Graphics.DpiX / 96), 0);
            if (bounds.Width <= 0) return;
            var flags = TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter |
                TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            if (e.Header.TextAlign == HorizontalAlignment.Right) flags |= TextFormatFlags.Right;
            if (e.Header.TextAlign == HorizontalAlignment.Center) flags |= TextFormatFlags.HorizontalCenter;
            TextRenderer.DrawText(e.Graphics, e.Header.Text, e.Font, bounds, Text, flags);
        }

        // WinForms paints disabled captions in system colors regardless of ForeColor.
        private static void PaintDisabledCaption(object sender, PaintEventArgs e)
        {
            var control = (Control)sender;
            if (control.Enabled || String.IsNullOrEmpty(control.Text)) return;
            var button = control as ButtonBase;
            var label = control as Label;
            if ((button != null && button.Image != null) || (label != null && label.Image != null)) return;

            var bounds = control.ClientRectangle;
            Color background = control.BackColor.A == 0 ? control.Parent.BackColor : control.BackColor;
            if (control is Button) bounds.Inflate(-1, -1);
            using (var brush = new SolidBrush(background)) e.Graphics.FillRectangle(brush, bounds);

            var check = control as CheckBox;
            var radio = control as RadioButton;
            if (check != null || radio != null)
            {
                int size = (int)Math.Round(13 * e.Graphics.DpiX / 96);
                var mark = new Rectangle(0, (bounds.Height - size) / 2, size - 1, size - 1);
                using (var pen = new Pen(Muted))
                {
                    if (check != null)
                    {
                        e.Graphics.DrawRectangle(pen, mark);
                        if (check.Checked) ControlPaint.DrawMenuGlyph(e.Graphics, mark, MenuGlyph.Checkmark, Muted, background);
                    }
                    else
                    {
                        e.Graphics.DrawEllipse(pen, mark);
                        mark.Inflate(-3, -3);
                        if (radio.Checked)
                            using (var brush = new SolidBrush(Muted)) e.Graphics.FillEllipse(brush, mark);
                    }
                }
                bounds.X += size + 2;
                bounds.Width -= size + 2;
            }

            var align = label != null ? label.TextAlign : button.TextAlign;
            var flags = TextFormatFlags.WordBreak;
            if ((align & (ContentAlignment.TopCenter | ContentAlignment.MiddleCenter | ContentAlignment.BottomCenter)) != 0)
                flags |= TextFormatFlags.HorizontalCenter;
            if ((align & (ContentAlignment.TopRight | ContentAlignment.MiddleRight | ContentAlignment.BottomRight)) != 0)
                flags |= TextFormatFlags.Right;
            if ((align & (ContentAlignment.MiddleLeft | ContentAlignment.MiddleCenter | ContentAlignment.MiddleRight)) != 0)
                flags |= TextFormatFlags.VerticalCenter;
            if ((align & (ContentAlignment.BottomLeft | ContentAlignment.BottomCenter | ContentAlignment.BottomRight)) != 0)
                flags |= TextFormatFlags.Bottom;
            TextRenderer.DrawText(e.Graphics, control.Text, control.Font, bounds, Muted, flags);
        }

        private static void PaintSpinButtons(object sender, PaintEventArgs e)
        {
            var buttons = (Control)sender;
            e.Graphics.Clear(Field);
            int middle = buttons.Height / 2;
            DrawArrow(e.Graphics, buttons.Width / 2, middle / 2, -1, buttons.Enabled);
            DrawArrow(e.Graphics, buttons.Width / 2, middle + middle / 2, 1, buttons.Enabled);
        }

        private static void DrawArrow(Graphics graphics, int x, int y, int direction, bool enabled)
        {
            int size = (int)Math.Round(3 * graphics.DpiX / 96);
            using (var brush = new SolidBrush(enabled ? Text : Muted))
                graphics.FillPolygon(brush, new[] { new Point(x - size, y - direction),
                    new Point(x + size, y - direction), new Point(x, y + direction * (size - 1)) });
        }

        // Native edits and combo boxes do not expose a managed Paint event.
        private sealed class FieldWindow : NativeWindow
        {
            private readonly Control field;
            private readonly bool edit;

            internal FieldWindow(Control control, bool edit = false)
            {
                field = control;
                this.edit = edit;
                control.HandleCreated += Attach;
                if (control.IsHandleCreated) Attach(control, EventArgs.Empty);
                if (!edit && control is ComboBox) new FieldWindow(control, true);
            }

            private void Attach(object sender, EventArgs args)
            {
                IntPtr handle = field.Handle;
                if (edit)
                {
                    var info = new ComboBoxInfo { Size = Marshal.SizeOf(typeof(ComboBoxInfo)) };
                    if (!GetComboBoxInfo(handle, ref info) || info.Edit == IntPtr.Zero || info.Edit == handle)
                        return;
                    handle = info.Edit;
                }
                AssignHandle(handle);
            }

            protected override void WndProc(ref Message message)
            {
                const int Paint = 0x000F, PrintClient = 0x0318;
                base.WndProc(ref message);
                if (message.Msg != Paint && message.Msg != PrintClient) return;
                var combo = field as ComboBox;
                if (field.Enabled && (combo == null || edit)) return;
                var textBox = field as TextBox;
                if (textBox != null && (textBox.Multiline || textBox.UseSystemPasswordChar || textBox.PasswordChar != 0)) return;

                NativeRect rect;
                if (!GetClientRect(Handle, out rect)) return;
                using (var graphics = message.WParam == IntPtr.Zero
                    ? Graphics.FromHwnd(Handle) : Graphics.FromHdc(message.WParam))
                {
                    var bounds = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
                    bool arrow = combo != null && !edit && combo.DropDownStyle != ComboBoxStyle.Simple;
                    if (!field.Enabled)
                    {
                        using (var brush = new SolidBrush(DisabledField)) graphics.FillRectangle(brush, bounds);
                        if (arrow) bounds.Width -= SystemInformation.VerticalScrollBarWidth;
                        var flags = TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine | TextFormatFlags.VerticalCenter;
                        if (textBox != null && textBox.TextAlign == HorizontalAlignment.Right) flags |= TextFormatFlags.Right;
                        // Editable combos have a separate child HWND for their text.
                        if (edit || combo == null || combo.DropDownStyle == ComboBoxStyle.DropDownList)
                            TextRenderer.DrawText(graphics, field.Text, field.Font, bounds, Muted, flags);
                    }
                    if (arrow)
                    {
                        var area = Rectangle.FromLTRB(rect.Left, rect.Top, rect.Right, rect.Bottom);
                        area.X = area.Right - SystemInformation.VerticalScrollBarWidth;
                        area.Width = SystemInformation.VerticalScrollBarWidth;
                        using (var brush = new SolidBrush(Field)) graphics.FillRectangle(brush, area);
                        DrawArrow(graphics, area.X + area.Width / 2, area.Height / 2, 1, field.Enabled);
                    }
                }
            }
        }
    }
}