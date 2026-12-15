using System;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Operations;

namespace ImagePimper.Operations
{
    public sealed class GrayscaleEditor : OperationEditor
    {
        private readonly ComboBox _cmbMethod = Ui.Combo(300), _cmbDepth = Ui.Combo(120);
        private readonly CheckBox _chkDither = Ui.Check();
        private readonly Label _lblMethod = Ui.Label(), _lblDepth = Ui.Label(), _methodHint = Ui.Hint(), _hint = Ui.Hint();

        public GrayscaleEditor()
        {
            var g = Ui.Grid(2);
            g.Controls.Add(_lblMethod, 0, 0); g.Controls.Add(_cmbMethod, 1, 0);
            g.Controls.Add(_methodHint, 1, 1);
            g.Controls.Add(_lblDepth, 0, 2); g.Controls.Add(_cmbDepth, 1, 2);
            g.Controls.Add(_chkDither, 1, 3);
            g.Controls.Add(_hint, 0, 4); g.SetColumnSpan(_hint, 2);
            Controls.Add(g);

            foreach (var d in GrayscaleOperation.SupportedDepths)
                _cmbDepth.Items.Add(new Ui.Item<int>(d, d + " Bit" + (d == 1 ? " (s/w)" : "")));

            _cmbMethod.SelectedIndexChanged += (s, e) =>
            {
                var m = Ui.Selected(_cmbMethod, GrayMethod.Rec709Luma);
                _methodHint.Text = Loc.T("Gray." + m + ".Desc");
                if (!Loading) Settings.Grayscale.Method = m;
            };
            _cmbDepth.SelectedIndexChanged += (s, e) =>
            {
                int d = Ui.Selected(_cmbDepth, 8);
                _chkDither.Enabled = d < 8;
                if (!Loading) Settings.Grayscale.BitDepth = d;
            };
            _chkDither.CheckedChanged += (s, e) => { if (!Loading) Settings.Grayscale.Dither = _chkDither.Checked; };
            ApplyLanguage();
        }

        protected override void OnBind()
        {
            Ui.Select(_cmbMethod, Settings.Grayscale.Method);
            Ui.Select(_cmbDepth, Settings.Grayscale.BitDepth);
            _chkDither.Checked = Settings.Grayscale.Dither;
            _chkDither.Enabled = Settings.Grayscale.BitDepth < 8;
        }

        public override void ApplyLanguage()
        {
            bool l = Loading; Loading = true;
            _lblMethod.Text = Loc.T("Gray.Method");
            _lblDepth.Text = Loc.T("Gray.Depth");
            _chkDither.Text = Loc.T("Gray.Dither");
            _hint.Text = Loc.T("Gray.Hint");
            var sel = Ui.Selected(_cmbMethod, Settings?.Grayscale.Method ?? GrayMethod.Rec709Luma);
            _cmbMethod.Items.Clear();
            foreach (GrayMethod m in Enum.GetValues(typeof(GrayMethod)))
                _cmbMethod.Items.Add(new Ui.Item<GrayMethod>(m, Loc.T("Gray." + m)));
            Ui.Select(_cmbMethod, sel);
            _methodHint.Text = Loc.T("Gray." + sel + ".Desc");
            Loading = l;
        }
    }
}
