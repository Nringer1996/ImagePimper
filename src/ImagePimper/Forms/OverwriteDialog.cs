using System.Drawing;
using System.IO;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Processing;

namespace ImagePimper.Forms
{
    /// <summary>Asks whether an existing file may be overwritten (Yes / Yes to all / No / No to all / Cancel).</summary>
    public sealed class OverwriteDialog : Form
    {
        public OverwriteDecision Decision { get; private set; } = OverwriteDecision.Cancel;

        private OverwriteDialog(string path, bool isSource)
        {
            Text = Loc.T("Overwrite.Title");
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(12);

            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 2, Dock = DockStyle.Fill };
            var icon = new PictureBox { Image = (isSource ? SystemIcons.Warning : SystemIcons.Question).ToBitmap(), Size = new Size(36, 36), Margin = new Padding(0, 0, 12, 0) };
            var msg = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(560, 0),
                Text = Loc.T(isSource ? "Overwrite.Source" : "Overwrite.Text", Path.GetFileName(path), Path.GetDirectoryName(path)),
            };
            layout.Controls.Add(icon, 0, 0);
            layout.Controls.Add(msg, 1, 0);

            var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Bottom, Padding = new Padding(0, 14, 0, 0) };
            void Add(string key, OverwriteDecision d)
            {
                var b = Ui.Button(Loc.T(key));
                b.Click += (s, e) => { Decision = d; DialogResult = DialogResult.OK; };
                buttons.Controls.Add(b);
            }
            Add("Overwrite.Yes", OverwriteDecision.Yes);
            Add("Overwrite.YesAll", OverwriteDecision.YesToAll);
            Add("Overwrite.No", OverwriteDecision.No);
            Add("Overwrite.NoAll", OverwriteDecision.NoToAll);
            Add("Overwrite.Cancel", OverwriteDecision.Cancel);
            layout.Controls.Add(buttons, 0, 1);
            layout.SetColumnSpan(buttons, 2);
            Controls.Add(layout);
        }

        public static OverwriteDecision Ask(IWin32Window owner, string path, bool isSource)
        {
            using (var dlg = new OverwriteDialog(path, isSource))
                return dlg.ShowDialog(owner) == DialogResult.OK ? dlg.Decision : OverwriteDecision.Cancel;
        }
    }
}
