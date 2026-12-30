using System;
using System.Drawing;
using System.Windows.Forms;

namespace VGMToolbox.plugin
{
    internal static class ActionButtonLayout
    {
        // Run on first load, after the derived designer has set the panel height
        // and the host has recorded the minimum size of the tool.
        internal static void Apply(Form tool, Panel bar, Button cancel)
        {
            const string gapName = "actionButtonGap";
            if (bar.Controls.ContainsKey(gapName)) return;

            int side = Scale(8, tool);
            int vertical = Scale(6, tool);
            int height = Scale(28, tool) + 2 * vertical;
            int extra = height - bar.Height;
            tool.SuspendLayout();
            bar.SuspendLayout();
            bar.Padding = new Padding(side, vertical, side, vertical);
            bar.Height = height;
            if (extra > 0 && tool.MinimumSize.Height > 0)
                tool.MinimumSize = new Size(tool.MinimumSize.Width, tool.MinimumSize.Height + extra);

            foreach (Control child in bar.Controls)
            {
                var button = child as Button;
                if (button != null)
                {
                    button.MinimumSize = new Size(Scale(84, tool), 0);
                    button.Padding = new Padding(side, 0, side, 0);
                    button.AutoSize = true;
                }
            }

            // Right-docked controls ignore Margin. Keep the spacer between the
            // buttons even when a derived form adds a left-docked Reset button.
            var gap = new Panel { Name = gapName, Dock = DockStyle.Right, Width = Scale(10, tool), TabStop = false };
            bar.Controls.Add(gap);
            bar.Controls.SetChildIndex(gap, bar.Controls.GetChildIndex(cancel));
            cancel.VisibleChanged += delegate { gap.Visible = cancel.Visible; };
            gap.Visible = cancel.Visible;
            bar.ResumeLayout(true);
            tool.ResumeLayout(true);
        }

        private static int Scale(int pixels, Control control)
        {
            return (int)Math.Round(pixels * control.DeviceDpi / 96.0);
        }
    }
}
