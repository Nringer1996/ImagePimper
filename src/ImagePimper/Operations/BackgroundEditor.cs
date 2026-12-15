using System.Drawing;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;

namespace ImagePimper.Operations
{
    public sealed class BackgroundEditor : OperationEditor
    {
        private readonly Button _btnColor = Ui.Button("", 140);
        private readonly Panel _swatch = new Panel { Size = new Size(40, 24), BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Left };
        private readonly CheckBox _chkTransparent = Ui.Check(), _chkCenter = Ui.Check();
        private readonly NumericUpDown _nudMargin = Ui.Number(0, 40, 5), _nudIter = Ui.Number(1, 20, 5), _nudSoft = Ui.Number(0, 20, 2), _nudWork = Ui.Number(200, 4000, 800);
        private readonly Label _lblColor = Ui.Label(), _lblMargin = Ui.Label(), _lblIter = Ui.Label(), _lblSoft = Ui.Label(), _lblWork = Ui.Label(), _hint = Ui.Hint();

        public BackgroundEditor()
        {
            var g = Ui.Grid(3);
            g.Controls.Add(_lblColor, 0, 0); g.Controls.Add(_swatch, 1, 0); g.Controls.Add(_btnColor, 2, 0);
            g.Controls.Add(_chkTransparent, 1, 1); g.SetColumnSpan(_chkTransparent, 2);
            g.Controls.Add(_lblMargin, 0, 2); g.Controls.Add(_nudMargin, 1, 2);
            g.Controls.Add(_lblIter, 0, 3); g.Controls.Add(_nudIter, 1, 3);
            g.Controls.Add(_lblSoft, 0, 4); g.Controls.Add(_nudSoft, 1, 4);
            g.Controls.Add(_lblWork, 0, 5); g.Controls.Add(_nudWork, 1, 5);
            g.Controls.Add(_chkCenter, 1, 6); g.SetColumnSpan(_chkCenter, 2);
            g.Controls.Add(_hint, 0, 7); g.SetColumnSpan(_hint, 3);
            Controls.Add(g);

            _btnColor.Click += (s, e) => PickColor();
            _swatch.Click += (s, e) => PickColor();
            _swatch.Cursor = Cursors.Hand;
            _chkTransparent.CheckedChanged += (s, e) => { if (!Loading) Settings.Background.Transparent = _chkTransparent.Checked; };
            _chkCenter.CheckedChanged += (s, e) => { if (!Loading) Settings.Background.CenterPrior = _chkCenter.Checked; };
            _nudMargin.ValueChanged += (s, e) => { if (!Loading) Settings.Background.MarginPercent = (int)_nudMargin.Value; };
            _nudIter.ValueChanged += (s, e) => { if (!Loading) Settings.Background.Iterations = (int)_nudIter.Value; };
            _nudSoft.ValueChanged += (s, e) => { if (!Loading) Settings.Background.EdgeSoftness = (int)_nudSoft.Value; };
            _nudWork.ValueChanged += (s, e) => { if (!Loading) Settings.Background.WorkSize = (int)_nudWork.Value; };
            ApplyLanguage();
        }

        private void PickColor()
        {
            using (var dlg = new ColorDialog { FullOpen = true, AnyColor = true, Color = Settings.Background.BackgroundColor })
            {
                if (dlg.ShowDialog(FindForm()) == DialogResult.OK)
                {
                    Settings.Background.BackgroundColor = dlg.Color;
                    _swatch.BackColor = dlg.Color;
                }
            }
        }

        protected override void OnBind()
        {
            var b = Settings.Background;
            _swatch.BackColor = b.BackgroundColor;
            _chkTransparent.Checked = b.Transparent;
            _chkCenter.Checked = b.CenterPrior;
            _nudMargin.Value = b.MarginPercent;
            _nudIter.Value = b.Iterations;
            _nudSoft.Value = b.EdgeSoftness;
            _nudWork.Value = System.Math.Max(_nudWork.Minimum, System.Math.Min(_nudWork.Maximum, b.WorkSize));
        }

        public override void ApplyLanguage()
        {
            _lblColor.Text = Loc.T("Bg.Color");
            _btnColor.Text = Loc.T("Bg.PickColor");
            _chkTransparent.Text = Loc.T("Bg.Transparent");
            _lblMargin.Text = Loc.T("Bg.Margin");
            _lblIter.Text = Loc.T("Bg.Iterations");
            _lblSoft.Text = Loc.T("Bg.Softness");
            _lblWork.Text = Loc.T("Bg.WorkSize");
            _chkCenter.Text = Loc.T("Bg.CenterPrior");
            _hint.Text = Loc.T("Bg.Hint");
        }
    }
}
