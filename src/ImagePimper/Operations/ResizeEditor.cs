using System;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Operations;

namespace ImagePimper.Operations
{
    public sealed class ResizeEditor : OperationEditor
    {
        private readonly CheckBox _chkWidth = Ui.Check(), _chkHeight = Ui.Check(), _chkSize = Ui.Check(), _chkUpscale = Ui.Check();
        private readonly NumericUpDown _nudWidth = Ui.Number(1, 50000, 1920, 0, 90), _nudHeight = Ui.Number(1, 50000, 1080, 0, 90), _nudSize = Ui.Number(1, 1000000, 500, 0, 90);
        private readonly ComboBox _cmbWidthUnit = Ui.Combo(70), _cmbHeightUnit = Ui.Combo(70), _cmbFilter = Ui.Combo(260);
        private readonly Label _lblKB = Ui.Label("KB"), _lblFilter = Ui.Label(), _hint = Ui.Hint();

        public ResizeEditor()
        {
            var g = Ui.Grid(3);
            g.Controls.Add(_chkWidth, 0, 0); g.Controls.Add(_nudWidth, 1, 0); g.Controls.Add(_cmbWidthUnit, 2, 0);
            g.Controls.Add(_chkHeight, 0, 1); g.Controls.Add(_nudHeight, 1, 1); g.Controls.Add(_cmbHeightUnit, 2, 1);
            g.Controls.Add(_chkSize, 0, 2); g.Controls.Add(_nudSize, 1, 2); g.Controls.Add(_lblKB, 2, 2);
            g.Controls.Add(_lblFilter, 0, 3); g.Controls.Add(_cmbFilter, 1, 3); g.SetColumnSpan(_cmbFilter, 2);
            g.Controls.Add(_chkUpscale, 0, 4); g.SetColumnSpan(_chkUpscale, 3);
            g.Controls.Add(_hint, 0, 5); g.SetColumnSpan(_hint, 3);
            Controls.Add(g);

            foreach (var cmb in new[] { _cmbWidthUnit, _cmbHeightUnit })
            {
                cmb.Items.Add(new Ui.Item<SizeUnit>(SizeUnit.Pixel, "px"));
                cmb.Items.Add(new Ui.Item<SizeUnit>(SizeUnit.Percent, "%"));
            }

            _chkWidth.CheckedChanged += (s, e) => { if (!Loading) Settings.Resize.UseMaxWidth = _chkWidth.Checked; UpdateEnabled(); };
            _chkHeight.CheckedChanged += (s, e) => { if (!Loading) Settings.Resize.UseMaxHeight = _chkHeight.Checked; UpdateEnabled(); };
            _chkSize.CheckedChanged += (s, e) => { if (!Loading) Settings.Resize.UseMaxFileSize = _chkSize.Checked; UpdateEnabled(); };
            _chkUpscale.CheckedChanged += (s, e) => { if (!Loading) Settings.Resize.AllowUpscale = _chkUpscale.Checked; };
            _nudWidth.ValueChanged += (s, e) => { if (!Loading) Settings.Resize.MaxWidth = (double)_nudWidth.Value; };
            _nudHeight.ValueChanged += (s, e) => { if (!Loading) Settings.Resize.MaxHeight = (double)_nudHeight.Value; };
            _nudSize.ValueChanged += (s, e) => { if (!Loading) Settings.Resize.MaxFileSizeKB = (int)_nudSize.Value; };
            _cmbWidthUnit.SelectedIndexChanged += (s, e) => { if (!Loading) { Settings.Resize.WidthUnit = Ui.Selected(_cmbWidthUnit, SizeUnit.Pixel); } };
            _cmbHeightUnit.SelectedIndexChanged += (s, e) => { if (!Loading) { Settings.Resize.HeightUnit = Ui.Selected(_cmbHeightUnit, SizeUnit.Pixel); } };
            _cmbFilter.SelectedIndexChanged += (s, e) => { if (!Loading) Settings.Resize.Filter = Ui.Selected(_cmbFilter, ResizeFilter.Lanczos); };
            ApplyLanguage();
        }

        protected override void OnBind()
        {
            var r = Settings.Resize;
            _chkWidth.Checked = r.UseMaxWidth; _nudWidth.Value = Clamp(_nudWidth, r.MaxWidth); Ui.Select(_cmbWidthUnit, r.WidthUnit);
            _chkHeight.Checked = r.UseMaxHeight; _nudHeight.Value = Clamp(_nudHeight, r.MaxHeight); Ui.Select(_cmbHeightUnit, r.HeightUnit);
            _chkSize.Checked = r.UseMaxFileSize; _nudSize.Value = Clamp(_nudSize, r.MaxFileSizeKB);
            _chkUpscale.Checked = r.AllowUpscale;
            Ui.Select(_cmbFilter, r.Filter);
            UpdateEnabled();
        }

        private static decimal Clamp(NumericUpDown n, double v) => Math.Max(n.Minimum, Math.Min(n.Maximum, (decimal)v));

        private void UpdateEnabled()
        {
            _nudWidth.Enabled = _cmbWidthUnit.Enabled = _chkWidth.Checked;
            _nudHeight.Enabled = _cmbHeightUnit.Enabled = _chkHeight.Checked;
            _nudSize.Enabled = _chkSize.Checked;
        }

        public override void ApplyLanguage()
        {
            bool l = Loading; Loading = true;
            _chkWidth.Text = Loc.T("Resize.MaxWidth");
            _chkHeight.Text = Loc.T("Resize.MaxHeight");
            _chkSize.Text = Loc.T("Resize.MaxFileSize");
            _chkUpscale.Text = Loc.T("Resize.AllowUpscale");
            _lblFilter.Text = Loc.T("Resize.Filter");
            _hint.Text = Loc.T("Resize.Hint");
            var sel = Ui.Selected(_cmbFilter, Settings?.Resize.Filter ?? ResizeFilter.Lanczos);
            _cmbFilter.Items.Clear();
            foreach (ResizeFilter f in Enum.GetValues(typeof(ResizeFilter)))
                _cmbFilter.Items.Add(new Ui.Item<ResizeFilter>(f, Loc.T("Filter." + f)));
            Ui.Select(_cmbFilter, sel);
            Loading = l;
        }
    }
}
