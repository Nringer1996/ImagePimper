using System;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Naming;

namespace ImagePimper.Operations
{
    public sealed class RenameEditor : OperationEditor
    {
        private readonly TextBox _txtPattern = new TextBox { Width = 300, Anchor = AnchorStyles.Left };
        private readonly FlowLayoutPanel _tokens = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) };
        private readonly NumericUpDown _nudStart = Ui.Number(-1000000, 100000000, 1), _nudStep = Ui.Number(-1000, 1000, 1), _nudDigits = Ui.Number(1, 12, 3);
        private readonly ComboBox _cmbCase = Ui.Combo(200), _cmbDate = Ui.Combo(260);
        private readonly Label _lblPattern = Ui.Label(), _lblStart = Ui.Label(), _lblStep = Ui.Label(), _lblDigits = Ui.Label(),
            _lblCase = Ui.Label(), _lblDate = Ui.Label(), _lblExample = Ui.Label(), _example = Ui.Label("", true), _hint = Ui.Hint();

        public RenameEditor()
        {
            var g = Ui.Grid(2);
            g.Controls.Add(_lblPattern, 0, 0); g.Controls.Add(_txtPattern, 1, 0);
            g.Controls.Add(_tokens, 1, 1);
            g.Controls.Add(_lblStart, 0, 2); g.Controls.Add(_nudStart, 1, 2);
            g.Controls.Add(_lblStep, 0, 3); g.Controls.Add(_nudStep, 1, 3);
            g.Controls.Add(_lblDigits, 0, 4); g.Controls.Add(_nudDigits, 1, 4);
            g.Controls.Add(_lblCase, 0, 5); g.Controls.Add(_cmbCase, 1, 5);
            g.Controls.Add(_lblDate, 0, 6); g.Controls.Add(_cmbDate, 1, 6);
            g.Controls.Add(_lblExample, 0, 7); g.Controls.Add(_example, 1, 7);
            g.Controls.Add(_hint, 0, 8); g.SetColumnSpan(_hint, 2);
            Controls.Add(g);

            foreach (var token in new[] { "[N]", "[YMD]", "[hms]", "[C]" })
            {
                var b = Ui.Button(token, 54);
                b.Click += (s, e) => Insert(token);
                _tokens.Controls.Add(b);
            }

            _txtPattern.TextChanged += (s, e) => { if (!Loading) Settings.Rename.Pattern = _txtPattern.Text; UpdateExample(); };
            _nudStart.ValueChanged += (s, e) => { if (!Loading) Settings.Rename.CounterStart = (int)_nudStart.Value; UpdateExample(); };
            _nudStep.ValueChanged += (s, e) => { if (!Loading) Settings.Rename.CounterStep = (int)_nudStep.Value; UpdateExample(); };
            _nudDigits.ValueChanged += (s, e) => { if (!Loading) Settings.Rename.CounterDigits = (int)_nudDigits.Value; UpdateExample(); };
            _cmbCase.SelectedIndexChanged += (s, e) => { if (!Loading) Settings.Rename.Case = Ui.Selected(_cmbCase, CaseMode.Unchanged); UpdateExample(); };
            _cmbDate.SelectedIndexChanged += (s, e) => { if (!Loading) Settings.Rename.DateSource = Ui.Selected(_cmbDate, DateSource.ProcessingTime); };
            ApplyLanguage();
        }

        private void Insert(string token)
        {
            int pos = _txtPattern.SelectionStart;
            _txtPattern.Text = _txtPattern.Text.Remove(pos, _txtPattern.SelectionLength).Insert(pos, token);
            _txtPattern.SelectionStart = pos + token.Length;
            _txtPattern.Focus();
        }

        protected override void OnBind()
        {
            var r = Settings.Rename;
            _txtPattern.Text = r.Pattern;
            _nudStart.Value = r.CounterStart;
            _nudStep.Value = r.CounterStep;
            _nudDigits.Value = Math.Max(1, Math.Min(12, r.CounterDigits));
            Ui.Select(_cmbCase, r.Case);
            Ui.Select(_cmbDate, r.DateSource);
            UpdateExample();
        }

        private void UpdateExample()
        {
            if (Settings == null) return;
            var r = Settings.Rename;
            string ext = RenameSettings.ApplyCase(".jpg", r.Case);
            _example.Text = r.BuildName("IMG_4711", DateTime.Now, 0) + ext + "   " + r.BuildName("Urlaub", DateTime.Now, 1) + ext;
        }

        public override void ApplyLanguage()
        {
            bool l = Loading; Loading = true;
            _lblPattern.Text = Loc.T("Rename.Pattern");
            _lblStart.Text = Loc.T("Rename.Start");
            _lblStep.Text = Loc.T("Rename.Step");
            _lblDigits.Text = Loc.T("Rename.Digits");
            _lblCase.Text = Loc.T("Rename.Case");
            _lblDate.Text = Loc.T("Rename.DateSource");
            _lblExample.Text = Loc.T("Rename.Example");
            _hint.Text = Loc.T("Rename.Hint");

            var c = Ui.Selected(_cmbCase, Settings?.Rename.Case ?? CaseMode.Unchanged);
            _cmbCase.Items.Clear();
            foreach (CaseMode m in Enum.GetValues(typeof(CaseMode)))
                _cmbCase.Items.Add(new Ui.Item<CaseMode>(m, Loc.T("Case." + m)));
            Ui.Select(_cmbCase, c);

            var d = Ui.Selected(_cmbDate, Settings?.Rename.DateSource ?? DateSource.ProcessingTime);
            _cmbDate.Items.Clear();
            foreach (DateSource ds in Enum.GetValues(typeof(DateSource)))
                _cmbDate.Items.Add(new Ui.Item<DateSource>(ds, Loc.T("Date." + ds)));
            Ui.Select(_cmbDate, d);
            Loading = l;
        }
    }
}
