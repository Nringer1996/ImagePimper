using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Info;
using ImagePimper.Core.Localization;

namespace ImagePimper.Forms
{
    /// <summary>Shows all technical data and metadata of an image.</summary>
    public sealed class ImageInfoForm : Form
    {
        private readonly string _path;
        private readonly PictureBox _thumb = new PictureBox { Size = new Size(160, 120), SizeMode = PictureBoxSizeMode.Zoom, BorderStyle = BorderStyle.FixedSingle, Margin = new Padding(8) };
        private readonly Label _lblName = Ui.Label("", true);
        private readonly Label _lblSub = Ui.Hint(600);
        private readonly ListView _list = new ListView { View = View.Details, FullRowSelect = true, Dock = DockStyle.Fill, ShowItemToolTips = true, HideSelection = false };
        private readonly TextBox _txtFilter = new TextBox { Width = 220 };
        private readonly Label _lblFilter = Ui.Label();
        private readonly Button _btnCopy = Ui.Button(), _btnClose = Ui.Button();
        private List<ImageInfoEntry> _entries = new List<ImageInfoEntry>();

        public ImageInfoForm(string path, double svgDensity)
        {
            _path = path;
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(820, 720);
            MinimumSize = new Size(500, 400);
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            KeyPreview = true;

            var header = new TableLayoutPanel { Dock = DockStyle.Top, AutoSize = true, ColumnCount = 2 };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            var texts = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, Dock = DockStyle.Fill, WrapContents = false };
            _lblName.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f, FontStyle.Bold);
            texts.Controls.Add(_lblName);
            texts.Controls.Add(_lblSub);
            header.Controls.Add(_thumb, 0, 0);
            header.Controls.Add(texts, 1, 0);

            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(6) };
            bottom.Controls.AddRange(new Control[] { _lblFilter, _txtFilter, _btnCopy, _btnClose });

            _list.Columns.Add("", 230);
            _list.Columns.Add("", 520);
            Controls.Add(_list);
            Controls.Add(header);
            Controls.Add(bottom);

            _txtFilter.TextChanged += (s, e) => Fill();
            _btnCopy.Click += (s, e) => CopyAll();
            _btnClose.Click += (s, e) => Close();
            CancelButton = _btnClose;
            Loc.LanguageChanged += OnLanguageChanged;
            FormClosed += (s, e) => { Loc.LanguageChanged -= OnLanguageChanged; _thumb.Image?.Dispose(); };
            ApplyLanguage();

            Load += async (s, e) =>
            {
                _lblSub.Text = Loc.T("Common.Loading");
                try
                {
                    var thumbTask = Task.Run(() => ImageLoader.LoadBitmap(path, svgDensity, 400));
                    _entries = await Task.Run(() => ImageInfoReader.Read(path, svgDensity));
                    if (IsDisposed) return;
                    Fill();
                    var w = _entries.FirstOrDefault(x => x.Name == "Info.Width")?.Value;
                    var h = _entries.FirstOrDefault(x => x.Name == "Info.Height")?.Value;
                    var f = _entries.FirstOrDefault(x => x.Name == "Info.FormatGroup")?.Value;
                    _lblSub.Text = $"{f} · {w} × {h} · {ImageInfoReader.FormatBytes(new FileInfo(path).Length)}\n{Path.GetDirectoryName(path)}";
                    _thumb.Image = await thumbTask;
                }
                catch (Exception ex)
                {
                    _lblSub.Text = Loc.T("Msg.Error", ex.Message);
                }
            };
        }

        private void OnLanguageChanged(object sender, EventArgs e) { ApplyLanguage(); Fill(); }

        private void ApplyLanguage()
        {
            Text = Loc.T("Info.Title") + " – " + Path.GetFileName(_path);
            _lblName.Text = Path.GetFileName(_path);
            _list.Columns[0].Text = Loc.T("Info.Property");
            _list.Columns[1].Text = Loc.T("Info.Value");
            _lblFilter.Text = Loc.T("Info.Filter");
            _btnCopy.Text = Loc.T("Info.Copy");
            _btnClose.Text = Loc.T("Common.Close");
        }

        private static readonly string[] GroupOrder = { "File", "Image", "EXIF", "GPS", "IPTC", "XMP", "ICC" };

        private void Fill()
        {
            string filter = _txtFilter.Text.Trim();
            _list.BeginUpdate();
            _list.Items.Clear();
            _list.Groups.Clear();
            foreach (var g in GroupOrder)
            {
                var items = _entries.Where(x => x.Group == g).Select(x => new { Name = x.LocalizeName ? Loc.T(x.Name) : x.Name, x.Value })
                    .Where(x => filter.Length == 0 || x.Name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0 || (x.Value ?? "").IndexOf(filter, StringComparison.OrdinalIgnoreCase) >= 0)
                    .ToList();
                if (items.Count == 0) continue;
                var grp = new ListViewGroup(g, Loc.T("Info.Group." + g) + $" ({items.Count})");
                _list.Groups.Add(grp);
                foreach (var it in items)
                    _list.Items.Add(new ListViewItem(new[] { it.Name, it.Value }, grp) { ToolTipText = it.Value });
            }
            _list.EndUpdate();
        }

        private void CopyAll()
        {
            var sb = new StringBuilder();
            sb.AppendLine(_path);
            foreach (ListViewGroup g in _list.Groups)
            {
                sb.AppendLine().AppendLine("[" + g.Header + "]");
                foreach (ListViewItem it in g.Items)
                    sb.AppendLine(it.SubItems[0].Text + ": " + it.SubItems[1].Text);
            }
            Clipboard.SetText(sb.ToString());
        }
    }
}
