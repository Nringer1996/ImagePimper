using System.Linq;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Formats;
using ImagePimper.Core.Localization;

namespace ImagePimper.Operations
{
    public sealed class FormatEditor : OperationEditor
    {
        private readonly ComboBox _cmbFormat = Ui.Combo(260);
        private readonly NumericUpDown _nudQuality = Ui.Number(1, 100, 90);
        private readonly Label _lblFormat = Ui.Label(), _lblQuality = Ui.Label(), _formatInfo = Ui.Hint(), _hint = Ui.Hint();

        public FormatEditor()
        {
            var g = Ui.Grid(2);
            g.Controls.Add(_lblFormat, 0, 0); g.Controls.Add(_cmbFormat, 1, 0);
            g.Controls.Add(_formatInfo, 1, 1);
            g.Controls.Add(_lblQuality, 0, 2); g.Controls.Add(_nudQuality, 1, 2);
            g.Controls.Add(_hint, 0, 3); g.SetColumnSpan(_hint, 2);
            Controls.Add(g);

            foreach (var f in FormatRegistry.Writable)
                _cmbFormat.Items.Add(new Ui.Item<string>(f.Id, f.DisplayName));

            _cmbFormat.SelectedIndexChanged += (s, e) =>
            {
                var id = Ui.Selected<string>(_cmbFormat);
                if (!Loading && id != null) Settings.TargetFormatId = id;
                UpdateInfo();
            };
            _nudQuality.ValueChanged += (s, e) => { if (!Loading) Settings.Quality = (int)_nudQuality.Value; };
            ApplyLanguage();
        }

        protected override void OnBind()
        {
            Ui.Select(_cmbFormat, Settings.TargetFormatId);
            _nudQuality.Value = System.Math.Max(1, System.Math.Min(100, Settings.Quality));
            UpdateInfo();
        }

        private void UpdateInfo()
        {
            var f = FormatRegistry.Get(Ui.Selected<string>(_cmbFormat));
            if (f == null) { _formatInfo.Text = ""; return; }
            string yes = Loc.T("Common.Yes"), no = Loc.T("Common.No");
            _formatInfo.Text = Loc.T("Format.Info", f.IsLossy ? yes : no, f.SupportsAlpha ? yes : no,
                f.MinBitDepth == f.MaxBitDepth ? f.MaxBitDepth.ToString() : f.MinBitDepth + "–" + f.MaxBitDepth,
                string.Join(", ", f.Extensions))
                + (f.Id == "SVG" ? "\n" + Loc.T("Format.SvgNote") : "")
                + (f.Id == "ICO" ? "\n" + Loc.T("Format.IcoNote") : "");
            _nudQuality.Enabled = f.IsLossy;
        }

        public override void ApplyLanguage()
        {
            _lblFormat.Text = Loc.T("Format.Target");
            _lblQuality.Text = Loc.T("Format.Quality");
            var readOnly = FormatRegistry.All.Where(f => f.CanRead && !f.CanWrite).Select(f => f.Id).ToList();
            _hint.Text = Loc.T("Format.Hint") +
                (readOnly.Count > 0 ? "\n\n" + Loc.T("Format.ReadOnly", string.Join(", ", readOnly)) : "");
            UpdateInfo();
        }
    }
}
