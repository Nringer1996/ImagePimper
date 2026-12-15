using System.Drawing;
using System.Windows.Forms;

namespace ImagePimper.Controls
{
    /// <summary>Small factory helpers for code-built layouts.</summary>
    internal static class Ui
    {
        public static TableLayoutPanel Grid(int columns, bool autoSize = true)
        {
            var t = new TableLayoutPanel
            {
                ColumnCount = columns,
                AutoSize = autoSize,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Dock = DockStyle.Top,
                Padding = new Padding(4),
            };
            for (int i = 0; i < columns; i++)
                t.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            return t;
        }

        public static Label Label(string text = "", bool bold = false) => new Label
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 7, 3, 3),
            Font = bold ? new Font(SystemFonts.MessageBoxFont, FontStyle.Bold) : SystemFonts.MessageBoxFont,
        };

        public static Label Hint(int maxWidth = 480) => new Label
        {
            AutoSize = true,
            MaximumSize = new Size(maxWidth, 0),
            ForeColor = SystemColors.GrayText,
            Margin = new Padding(3, 6, 3, 6),
        };

        public static NumericUpDown Number(decimal min, decimal max, decimal value, int decimals = 0, int width = 80) => new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Value = value < min ? min : value > max ? max : value,
            DecimalPlaces = decimals,
            Width = width,
            ThousandsSeparator = true,
            Anchor = AnchorStyles.Left,
        };

        public static ComboBox Combo(int width = 200) => new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = width,
            Anchor = AnchorStyles.Left,
        };

        public static CheckBox Check(string text = "") => new CheckBox
        {
            Text = text,
            AutoSize = true,
            Anchor = AnchorStyles.Left,
            Margin = new Padding(3, 6, 3, 3),
        };

        public static Button Button(string text = "", int minWidth = 90) => new Button
        {
            Text = text,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            MinimumSize = new Size(minWidth, 27),
            Padding = new Padding(6, 0, 6, 0),
            UseVisualStyleBackColor = true,
        };

        /// <summary>Simple item wrapper for combo boxes (value + localized text).</summary>
        public sealed class Item<T>
        {
            public Item(T value, string text) { Value = value; Text = text; }
            public T Value { get; }
            public string Text { get; }
            public override string ToString() => Text;
        }

        public static void Select<T>(ComboBox combo, T value)
        {
            for (int i = 0; i < combo.Items.Count; i++)
                if (combo.Items[i] is Item<T> it && Equals(it.Value, value)) { combo.SelectedIndex = i; return; }
            if (combo.Items.Count > 0 && combo.SelectedIndex < 0) combo.SelectedIndex = 0;
        }

        public static T Selected<T>(ComboBox combo, T fallback = default(T)) =>
            combo.SelectedItem is Item<T> it ? it.Value : fallback;
    }
}
