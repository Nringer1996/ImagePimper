using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Info;
using ImagePimper.Core.Localization;

namespace ImagePimper.Forms
{
    /// <summary>Internal image viewer with zoom.</summary>
    public sealed class ImageViewerForm : Form
    {
        private readonly ZoomImageBox _box = new ZoomImageBox { Dock = DockStyle.Fill };
        private readonly ToolStrip _tool = new ToolStrip { GripStyle = ToolStripGripStyle.Hidden };
        private readonly ToolStripButton _btnFit = new ToolStripButton(), _btn100 = new ToolStripButton(), _btnIn = new ToolStripButton("+"), _btnOut = new ToolStripButton("−");
        private readonly ToolStripLabel _lblInfo = new ToolStripLabel();
        private readonly string _path;
        private readonly string _title;
        private string _sizeText = "";

        public ImageViewerForm(string path, double svgDensity, string title = null)
        {
            _path = path;
            _title = title;
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            Size = new Size(1000, 760);
            StartPosition = FormStartPosition.CenterParent;
            KeyPreview = true;

            _tool.Items.AddRange(new ToolStripItem[] { _btnFit, _btn100, _btnIn, _btnOut, new ToolStripSeparator(), _lblInfo });
            Controls.Add(_box);
            Controls.Add(_tool);

            _btnFit.Click += (s, e) => _box.FitToWindow();
            _btn100.Click += (s, e) => _box.SetZoom(1f);
            _btnIn.Click += (s, e) => _box.SetZoom(_box.Zoom * 1.25f);
            _btnOut.Click += (s, e) => _box.SetZoom(_box.Zoom * 0.8f);
            _box.ZoomChanged += (s, e) => UpdateInfo();
            KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Escape) Close();
                else if (e.KeyCode == Keys.Add || e.KeyCode == Keys.Oemplus) _box.SetZoom(_box.Zoom * 1.25f);
                else if (e.KeyCode == Keys.Subtract || e.KeyCode == Keys.OemMinus) _box.SetZoom(_box.Zoom * 0.8f);
                else if (e.KeyCode == Keys.D0 || e.KeyCode == Keys.NumPad0) _box.FitToWindow();
                else if (e.KeyCode == Keys.D1 || e.KeyCode == Keys.NumPad1) _box.SetZoom(1f);
            };
            Loc.LanguageChanged += OnLanguageChanged;
            FormClosed += (s, e) => { Loc.LanguageChanged -= OnLanguageChanged; _box.Image?.Dispose(); };
            ApplyLanguage();

            Load += async (s, e) =>
            {
                _lblInfo.Text = Loc.T("Common.Loading");
                try
                {
                    var bmp = await Task.Run(() => ImageLoader.LoadBitmap(path, svgDensity));
                    if (IsDisposed) { bmp.Dispose(); return; }
                    _sizeText = $"{bmp.Width} × {bmp.Height} px · {ImageInfoReader.FormatBytes(new FileInfo(path).Length)}";
                    _box.Image = bmp;
                }
                catch (Exception ex)
                {
                    _lblInfo.Text = Loc.T("Msg.Error", ex.Message);
                }
            };
        }

        private void OnLanguageChanged(object sender, EventArgs e) => ApplyLanguage();

        private void ApplyLanguage()
        {
            Text = (_title ?? Loc.T("Viewer.Title")) + " – " + Path.GetFileName(_path);
            _btnFit.Text = Loc.T("Viewer.Fit");
            _btn100.Text = "100 %";
            _btnIn.ToolTipText = Loc.T("Viewer.ZoomIn");
            _btnOut.ToolTipText = Loc.T("Viewer.ZoomOut");
            UpdateInfo();
        }

        private void UpdateInfo()
        {
            if (_box.Image == null) return;
            _lblInfo.Text = $"{_sizeText} · {Loc.T("Viewer.Zoom")} {_box.Zoom * 100:0} %";
        }
    }
}
