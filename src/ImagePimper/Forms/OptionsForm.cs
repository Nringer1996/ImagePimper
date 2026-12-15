using System;
using System.Drawing;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;
using ImagePimper.Settings;

namespace ImagePimper.Forms
{
    /// <summary>Program options: language, external viewer, processing defaults.</summary>
    public sealed class OptionsForm : Form
    {
        private readonly AppSettings _settings;
        private readonly ComboBox _cmbLanguage = Ui.Combo(200);
        private readonly TextBox _txtViewer = new TextBox { Width = 360 }, _txtArgs = new TextBox { Width = 200 };
        private readonly Button _btnBrowse = Ui.Button("…", 30), _btnClearViewer = Ui.Button("", 60), _btnOk = Ui.Button(), _btnCancel = Ui.Button();
        private readonly CheckBox _chkMeta = Ui.Check(), _chkOverwrite = Ui.Check(), _chkOrient = Ui.Check();
        private readonly NumericUpDown _nudQuality = Ui.Number(1, 100, 90), _nudSvg = Ui.Number(24, 1200, 96);
        private readonly GroupBox _grpGeneral = new GroupBox(), _grpViewer = new GroupBox(), _grpProc = new GroupBox();
        private readonly Label _lblLang = Ui.Label(), _lblViewer = Ui.Label(), _lblArgs = Ui.Label(), _hintViewer = Ui.Hint(520),
            _lblQuality = Ui.Label(), _lblSvg = Ui.Label(), _lblSettingsFile = Ui.Hint(560);

        public OptionsForm(AppSettings settings)
        {
            _settings = settings;
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(10);

            var root = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false, Dock = DockStyle.Fill };

            var g1 = Ui.Grid(2); g1.Dock = DockStyle.Fill;
            g1.Controls.Add(_lblLang, 0, 0); g1.Controls.Add(_cmbLanguage, 1, 0);
            Wrap(_grpGeneral, g1);

            var g2 = Ui.Grid(4); g2.Dock = DockStyle.Fill;
            g2.Controls.Add(_lblViewer, 0, 0); g2.Controls.Add(_txtViewer, 1, 0); g2.Controls.Add(_btnBrowse, 2, 0); g2.Controls.Add(_btnClearViewer, 3, 0);
            g2.Controls.Add(_lblArgs, 0, 1); g2.Controls.Add(_txtArgs, 1, 1);
            g2.Controls.Add(_hintViewer, 1, 2); g2.SetColumnSpan(_hintViewer, 3);
            Wrap(_grpViewer, g2);

            var g3 = Ui.Grid(2); g3.Dock = DockStyle.Fill;
            g3.Controls.Add(_chkMeta, 0, 0); g3.SetColumnSpan(_chkMeta, 2);
            g3.Controls.Add(_chkOverwrite, 0, 1); g3.SetColumnSpan(_chkOverwrite, 2);
            g3.Controls.Add(_chkOrient, 0, 2); g3.SetColumnSpan(_chkOrient, 2);
            g3.Controls.Add(_lblQuality, 0, 3); g3.Controls.Add(_nudQuality, 1, 3);
            g3.Controls.Add(_lblSvg, 0, 4); g3.Controls.Add(_nudSvg, 1, 4);
            Wrap(_grpProc, g3);

            var buttons = new FlowLayoutPanel { FlowDirection = FlowDirection.RightToLeft, AutoSize = true, Anchor = AnchorStyles.Right };
            buttons.Controls.Add(_btnCancel);
            buttons.Controls.Add(_btnOk);

            root.Controls.AddRange(new Control[] { _grpGeneral, _grpViewer, _grpProc, _lblSettingsFile, buttons });
            Controls.Add(root);

            _cmbLanguage.Items.Add(new Ui.Item<AppLanguage>(AppLanguage.German, "Deutsch"));
            _cmbLanguage.Items.Add(new Ui.Item<AppLanguage>(AppLanguage.English, "English"));
            Ui.Select(_cmbLanguage, settings.Language);
            _txtViewer.Text = settings.ExternalViewerPath ?? "";
            _txtArgs.Text = settings.ExternalViewerArguments ?? "\"{0}\"";
            _chkMeta.Checked = settings.KeepMetadata;
            _chkOverwrite.Checked = settings.OverwriteWithoutAsking;
            _chkOrient.Checked = settings.AutoOrient;
            _nudQuality.Value = Math.Max(1, Math.Min(100, settings.Quality));
            _nudSvg.Value = (decimal)Math.Max(24, Math.Min(1200, settings.SvgDensity));

            _btnBrowse.Click += (s, e) =>
            {
                using (var dlg = new OpenFileDialog { Filter = "Programme (*.exe)|*.exe|*.*|*.*" })
                    if (dlg.ShowDialog(this) == DialogResult.OK) _txtViewer.Text = dlg.FileName;
            };
            _btnClearViewer.Click += (s, e) => _txtViewer.Text = "";
            _btnOk.Click += (s, e) => { Commit(); DialogResult = DialogResult.OK; };
            _btnCancel.DialogResult = DialogResult.Cancel;
            AcceptButton = _btnOk;
            CancelButton = _btnCancel;
            ApplyLanguage();
        }

        private static void Wrap(GroupBox box, Control content)
        {
            box.AutoSize = true;
            box.AutoSizeMode = AutoSizeMode.GrowAndShrink;
            box.MinimumSize = new Size(600, 0);
            box.Padding = new Padding(6);
            box.Controls.Add(content);
        }

        private void Commit()
        {
            _settings.ExternalViewerPath = _txtViewer.Text.Trim();
            _settings.ExternalViewerArguments = string.IsNullOrWhiteSpace(_txtArgs.Text) ? "\"{0}\"" : _txtArgs.Text.Trim();
            _settings.KeepMetadata = _chkMeta.Checked;
            _settings.OverwriteWithoutAsking = _chkOverwrite.Checked;
            _settings.AutoOrient = _chkOrient.Checked;
            _settings.Quality = (int)_nudQuality.Value;
            _settings.SvgDensity = (double)_nudSvg.Value;
            _settings.Language = Ui.Selected(_cmbLanguage, AppLanguage.German);
            Loc.Language = _settings.Language;
            _settings.Save();
        }

        private void ApplyLanguage()
        {
            Text = Loc.T("Options.Title");
            _grpGeneral.Text = Loc.T("Options.General");
            _grpViewer.Text = Loc.T("Options.Viewer");
            _grpProc.Text = Loc.T("Options.Processing");
            _lblLang.Text = Loc.T("Options.Language");
            _lblViewer.Text = Loc.T("Options.ViewerPath");
            _lblArgs.Text = Loc.T("Options.ViewerArgs");
            _hintViewer.Text = Loc.T("Options.ViewerHint");
            _btnClearViewer.Text = Loc.T("Options.Internal");
            _chkMeta.Text = Loc.T("Output.KeepMeta");
            _chkOverwrite.Text = Loc.T("Output.Overwrite");
            _chkOrient.Text = Loc.T("Options.AutoOrient");
            _lblQuality.Text = Loc.T("Format.Quality");
            _lblSvg.Text = Loc.T("Options.SvgDpi");
            _lblSettingsFile.Text = Loc.T("Options.SettingsFile", AppSettings.FilePath);
            _btnOk.Text = Loc.T("Common.OK");
            _btnCancel.Text = Loc.T("Common.Cancel");
        }
    }
}
