using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

internal static class ArchiveTheme
{
    internal static readonly Color Background = Color.FromArgb(32, 42, 52);
    internal static readonly Color Panel = Color.FromArgb(29, 40, 51);
    internal static readonly Color Field = Color.FromArgb(18, 28, 37);
    internal static readonly Color Text = Color.FromArgb(245, 246, 250);
    internal static readonly Color Muted = Color.FromArgb(194, 207, 219);
    internal static readonly Color Border = Color.FromArgb(70, 85, 99);
    internal static readonly Color Hover = Color.FromArgb(55, 73, 90);
    internal static readonly Color Blue = Color.FromArgb(32, 77, 115);

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    internal static void Apply(Form form)
    {
        if (SystemInformation.HighContrast) return;
        ApplyControl(form);
        form.HandleCreated += delegate {
            int enabled = 1;
            try { DwmSetWindowAttribute(form.Handle, 20, ref enabled, sizeof(int)); }
            catch (DllNotFoundException) { }
            catch (EntryPointNotFoundException) { }
        };
    }

    private static void ApplyControl(Control control)
    {
        control.ForeColor = Text;
        if (control is Form || control is TableLayoutPanel || control is FlowLayoutPanel)
            control.BackColor = Background;

        var button = control as Button;
        if (button != null)
        {
            bool primary = Equals(button.Tag, "primary");
            button.UseVisualStyleBackColor = false;
            button.FlatStyle = FlatStyle.Flat;
            button.BackColor = primary ? Blue : Panel;
            button.FlatAppearance.BorderColor = primary ? Hover : Border;
            button.FlatAppearance.MouseOverBackColor = Hover;
            button.FlatAppearance.MouseDownBackColor = Field;
            button.MinimumSize = new Size(0, 33);
            button.Padding = new Padding(10, 0, 10, 0);
            button.Margin = new Padding(3, 5, 3, 5);
        }
        var input = control as TextBox;
        if (input != null)
        {
            input.BackColor = Field;
            input.BorderStyle = BorderStyle.FixedSingle;
        }
        var combo = control as ComboBox;
        if (combo != null)
        {
            combo.BackColor = Field;
            combo.FlatStyle = FlatStyle.Flat;
            combo.DrawMode = DrawMode.OwnerDrawFixed;
            combo.ItemHeight = 25;
            combo.DrawItem += delegate(object sender, DrawItemEventArgs args) {
                bool selected = (args.State & DrawItemState.Selected) != 0;
                using (var brush = new SolidBrush(selected ? Hover : Field))
                    args.Graphics.FillRectangle(brush, args.Bounds);
                string label = args.Index >= 0 ? combo.GetItemText(combo.Items[args.Index]) : "";
                var bounds = Rectangle.Inflate(args.Bounds, -6, 0);
                TextRenderer.DrawText(args.Graphics, label, combo.Font, bounds, Text,
                    TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
                if ((args.State & DrawItemState.Focus) != 0) args.DrawFocusRectangle();
            };
        }
        var date = control as DateTimePicker;
        if (date != null)
        {
            date.CalendarMonthBackground = Field;
            date.CalendarForeColor = Text;
            date.CalendarTitleBackColor = Panel;
            date.CalendarTitleForeColor = Text;
        }
        var checks = control as CheckedListBox;
        if (checks != null)
        {
            checks.BackColor = Field;
            checks.BorderStyle = BorderStyle.FixedSingle;
        }
        var list = control as ListView;
        if (list != null) StyleList(list);

        foreach (Control child in control.Controls) ApplyControl(child);
    }

    private static void StyleList(ListView list)
    {
        list.BackColor = Field;
        list.BorderStyle = BorderStyle.FixedSingle;
        list.OwnerDraw = true;
        list.DrawColumnHeader += delegate(object sender, DrawListViewColumnHeaderEventArgs args) {
            using (var brush = new SolidBrush(Panel)) args.Graphics.FillRectangle(brush, args.Bounds);
            using (var pen = new Pen(Border)) args.Graphics.DrawLine(pen, args.Bounds.Left, args.Bounds.Bottom - 1, args.Bounds.Right, args.Bounds.Bottom - 1);
            TextRenderer.DrawText(args.Graphics, args.Header.Text, list.Font, Rectangle.Inflate(args.Bounds, -7, 0), Muted,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
        };
        list.DrawSubItem += delegate(object sender, DrawListViewSubItemEventArgs args) {
            var background = args.Item.Selected ? Blue : (args.ItemIndex % 2 == 0 ? Field : Panel);
            using (var brush = new SolidBrush(background)) args.Graphics.FillRectangle(brush, args.Bounds);
            TextRenderer.DrawText(args.Graphics, args.SubItem.Text, list.Font, Rectangle.Inflate(args.Bounds, -7, 0), Text,
                TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        };
    }

    internal static Color CampaignColour(string value)
    {
        if (String.IsNullOrEmpty(value)) return Blue;
        try { return ColorTranslator.FromHtml(value); }
        catch (ArgumentException) { return Blue; }
    }

    internal static Color Blend(Color first, Color second, double amount)
    {
        return Color.FromArgb((int)(first.R + (second.R - first.R) * amount),
            (int)(first.G + (second.G - first.G) * amount),
            (int)(first.B + (second.B - first.B) * amount));
    }
}
