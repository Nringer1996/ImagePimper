using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Media;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Formats;
using ImagePimper.Core.Info;
using ImagePimper.Core.Localization;
using ImagePimper.Core.Processing;
using ImagePimper.Operations;
using ImagePimper.Settings;

namespace ImagePimper.Forms
{
    /// <summary>One entry of the image list (area 1).</summary>
    public sealed class ImageEntry
    {
        public ImageEntry(string path)
        {
            FullPath = path;
            Name = System.IO.Path.GetFileNameWithoutExtension(path);
            Extension = System.IO.Path.GetExtension(path).TrimStart('.').ToUpperInvariant();
            Directory = System.IO.Path.GetDirectoryName(path);
            try { var fi = new FileInfo(path); Size = ImageInfoReader.FormatBytes(fi.Length); Modified = fi.LastWriteTime; } catch { Size = "?"; }
        }
        public string FullPath { get; }
        public string Name { get; }
        public string Extension { get; }
        public string Directory { get; }
        public string Size { get; }
        public DateTime Modified { get; }
    }

    public sealed class MainForm : Form
    {
        private static readonly Color Accent = Color.FromArgb(124, 58, 237);
        private static readonly Color OkColor = Color.FromArgb(200, 237, 200);
        private static readonly Color WarnColor = Color.FromArgb(226, 241, 190);
        private static readonly Color ErrorColor = Color.FromArgb(255, 205, 210);
        private static readonly Color SkipColor = Color.FromArgb(236, 236, 236);

        private readonly AppSettings _settings;
        private readonly BindingList<ImageEntry> _images = new BindingList<ImageEntry>();
        private readonly Dictionary<string, OperationEditor> _editors = new Dictionary<string, OperationEditor>();
        private List<OperationDescriptor> _ops;
        private CancellationTokenSource _cts;
        private bool _running;
        private CancellationTokenSource _previewCts;
        private readonly ToolTip _toolTip = new ToolTip();
        private bool _fillingOps;

        // menu
        private readonly MenuStrip _menu = new MenuStrip();
        private readonly ToolStripMenuItem _mFile = new ToolStripMenuItem(), _mAddFiles = new ToolStripMenuItem(), _mAddFolder = new ToolStripMenuItem(),
            _mClear = new ToolStripMenuItem(), _mExit = new ToolStripMenuItem(),
            _mProcess = new ToolStripMenuItem(), _mStart = new ToolStripMenuItem(), _mCancel = new ToolStripMenuItem(), _mPreview = new ToolStripMenuItem(),
            _mTools = new ToolStripMenuItem(), _mOptions = new ToolStripMenuItem(), _mLanguage = new ToolStripMenuItem(),
            _mGerman = new ToolStripMenuItem("Deutsch"), _mEnglish = new ToolStripMenuItem("English"),
            _mHelp = new ToolStripMenuItem(), _mManual = new ToolStripMenuItem(), _mAbout = new ToolStripMenuItem();

        // layout
        private readonly TabControl _tabs = new TabControl { Dock = DockStyle.Fill, Padding = new Point(14, 6) };
        private readonly TabPage _tabImages = new TabPage(), _tabMethods = new TabPage(), _tabRun = new TabPage();
        private readonly StatusStrip _status = new StatusStrip();
        private readonly ToolStripStatusLabel _stCount = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right }, _stMethods = new ToolStripStatusLabel { Spring = true, TextAlign = ContentAlignment.MiddleLeft }, _stTarget = new ToolStripStatusLabel { BorderSides = ToolStripStatusLabelBorderSides.Right };

        // area 1
        private readonly Button _btnAddFiles = Ui.Button("", 120), _btnAddFolder = Ui.Button("", 120), _btnRemove = Ui.Button(), _btnClear = Ui.Button(), _btnNext1 = Ui.Button("", 120);
        private readonly CheckBox _chkSubfolders = Ui.Check();
        private readonly KeyGrid _gridImages = (KeyGrid)NewGrid(true);
        private readonly PictureBox _preview = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.FromArgb(245, 245, 248) };
        private readonly Label _previewInfo = new Label { Dock = DockStyle.Bottom, Height = 44, TextAlign = ContentAlignment.MiddleCenter, ForeColor = SystemColors.GrayText };
        private readonly Label _dropHint = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, ForeColor = SystemColors.GrayText, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 12f) };
        private readonly ContextMenuStrip _ctxImages = new ContextMenuStrip();
        private readonly ToolStripMenuItem _cView = new ToolStripMenuItem(), _cViewInternal = new ToolStripMenuItem(), _cInfo = new ToolStripMenuItem(),
            _cExplorer = new ToolStripMenuItem(), _cRemove = new ToolStripMenuItem();

        // area 2
        private readonly CheckedListBox _lstOps = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = true, IntegralHeight = false, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 10.5f) };
        private readonly Button _btnUp = Ui.Button("▲", 40), _btnDown = Ui.Button("▼", 40);
        private readonly Label _lblOps = Ui.Label("", true), _opsHint = new Label { Dock = DockStyle.Bottom, AutoSize = false, Height = 84, ForeColor = SystemColors.GrayText, Padding = new Padding(2, 6, 2, 0) };
        private readonly GroupBox _grpEditor = new GroupBox { Dock = DockStyle.Fill, Padding = new Padding(8) };
        private readonly Label _opDesc = new Label { Dock = DockStyle.Top, AutoSize = false, Height = 48, ForeColor = SystemColors.GrayText };
        private readonly Panel _editorHost = new Panel { Dock = DockStyle.Fill };
        private readonly GroupBox _grpOutput = new GroupBox { Dock = DockStyle.Bottom, AutoSize = true, Padding = new Padding(8) };
        private readonly Label _lblTarget = Ui.Label();
        private readonly TextBox _txtTarget = new TextBox { Anchor = AnchorStyles.Left | AnchorStyles.Right, Width = 500 };
        private readonly Button _btnBrowseTarget = Ui.Button("…", 34), _btnOpenTarget = Ui.Button(), _btnPreview = Ui.Button("", 160), _btnNext2 = Ui.Button("", 140);
        private readonly CheckBox _chkMeta = Ui.Check(), _chkOverwrite = Ui.Check();

        // area 3
        private readonly Button _btnStart = Ui.Button("", 150), _btnCancel = Ui.Button("", 110), _btnOpenTarget3 = Ui.Button(), _btnExport = Ui.Button(), _btnClearLog = Ui.Button();
        private readonly ProgressBar _progress = new ProgressBar { Width = 320, Height = 22, Margin = new Padding(12, 9, 6, 3) };
        private readonly Label _lblProgress = Ui.Label();
        private readonly Label _lblSummary = new Label { Dock = DockStyle.Top, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(6, 0, 0, 0), Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold) };
        private readonly DataGridView _gridLog = NewGrid();
        private readonly ContextMenuStrip _ctxLog = new ContextMenuStrip();
        private readonly ToolStripMenuItem _lViewTarget = new ToolStripMenuItem(), _lViewSource = new ToolStripMenuItem(), _lInfoTarget = new ToolStripMenuItem(), _lExplorer = new ToolStripMenuItem();

        public MainForm(AppSettings settings)
        {
            _settings = settings;
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            MinimumSize = new Size(900, 600);
            StartPosition = FormStartPosition.Manual;
            AllowDrop = true;
            KeyPreview = true;
            RestoreWindow();

            BuildMenu();
            BuildImagesTab();
            BuildMethodsTab();
            BuildRunTab();

            _tabs.TabPages.AddRange(new[] { _tabImages, _tabMethods, _tabRun });
            _status.Items.AddRange(new ToolStripItem[] { _stCount, _stTarget, _stMethods });
            Controls.Add(_tabs);
            Controls.Add(_status);
            Controls.Add(_menu);
            MainMenuStrip = _menu;

            DragEnter += OnDragEnter;
            DragDrop += OnDragDrop;
            _images.ListChanged += (s, e) => UpdateState();
            Loc.LanguageChanged += (s, e) => ApplyLanguage();
            FormClosing += OnFormClosing;
            KeyDown += (s, e) => { if (e.KeyCode == Keys.F5 && !_running) { e.Handled = true; StartProcessing(); } };

            ApplyLanguage();
            UpdateState();
        }

        private static DataGridView NewGrid(bool keyGrid = false)
        {
            var g = keyGrid ? new KeyGrid() : new DataGridView();
            g.Dock = DockStyle.Fill;
            g.AllowUserToAddRows = false;
            g.AllowUserToDeleteRows = false;
            g.AllowUserToResizeRows = false;
            g.ReadOnly = true;
            g.RowHeadersVisible = false;
            g.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            g.AutoGenerateColumns = false;
            g.BackgroundColor = SystemColors.Window;
            g.BorderStyle = BorderStyle.None;
            g.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            g.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            g.EnableHeadersVisualStyles = false;
            g.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(243, 240, 252);
            g.ColumnHeadersDefaultCellStyle.Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold);
            g.ColumnHeadersDefaultCellStyle.Padding = new Padding(2, 4, 2, 4);
            g.ColumnHeadersDefaultCellStyle.SelectionBackColor = g.ColumnHeadersDefaultCellStyle.BackColor;
            g.ColumnHeadersDefaultCellStyle.SelectionForeColor = SystemColors.ControlText;
            g.DefaultCellStyle.SelectionBackColor = Color.FromArgb(221, 214, 254);
            g.DefaultCellStyle.SelectionForeColor = Color.Black;
            typeof(DataGridView).GetProperty("DoubleBuffered", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic)?.SetValue(g, true);
            return g;
        }

        private static DataGridViewTextBoxColumn Col(string prop, int width, bool fill = false) => new DataGridViewTextBoxColumn
        {
            DataPropertyName = prop,
            Name = prop,
            Width = width,
            AutoSizeMode = fill ? DataGridViewAutoSizeColumnMode.Fill : DataGridViewAutoSizeColumnMode.None,
            SortMode = DataGridViewColumnSortMode.Programmatic,
        };

        #region Build UI

        private void BuildMenu()
        {
            _mAddFiles.ShortcutKeys = Keys.Control | Keys.O;
            _mAddFolder.ShortcutKeys = Keys.Control | Keys.Shift | Keys.O;
            _mStart.ShortcutKeys = Keys.F5;
            _mCancel.ShortcutKeys = Keys.Shift | Keys.F5;
            _mManual.ShortcutKeys = Keys.F1;
            _mFile.DropDownItems.AddRange(new ToolStripItem[] { _mAddFiles, _mAddFolder, new ToolStripSeparator(), _mClear, new ToolStripSeparator(), _mExit });
            _mProcess.DropDownItems.AddRange(new ToolStripItem[] { _mStart, _mCancel, new ToolStripSeparator(), _mPreview });
            _mLanguage.DropDownItems.AddRange(new ToolStripItem[] { _mGerman, _mEnglish });
            _mTools.DropDownItems.AddRange(new ToolStripItem[] { _mOptions, _mLanguage });
            _mHelp.DropDownItems.AddRange(new ToolStripItem[] { _mManual, new ToolStripSeparator(), _mAbout });
            _menu.Items.AddRange(new ToolStripItem[] { _mFile, _mProcess, _mTools, _mHelp });

            _mAddFiles.Click += (s, e) => AddFilesDialog();
            _mAddFolder.Click += (s, e) => AddFolderDialog();
            _mClear.Click += (s, e) => _images.Clear();
            _mExit.Click += (s, e) => Close();
            _mStart.Click += (s, e) => StartProcessing();
            _mCancel.Click += (s, e) => _cts?.Cancel();
            _mPreview.Click += (s, e) => ShowPreview();
            _mOptions.Click += (s, e) => ShowOptions();
            _mGerman.Click += (s, e) => SetLanguage(AppLanguage.German);
            _mEnglish.Click += (s, e) => SetLanguage(AppLanguage.English);
            _mManual.Click += (s, e) => OpenManual();
            _mAbout.Click += (s, e) => { using (var f = new AboutForm()) f.ShowDialog(this); };
        }

        private void BuildImagesTab()
        {
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
            _btnRemove.Margin = new Padding(20, 3, 3, 3);
            bar.Controls.AddRange(new Control[] { _btnAddFiles, _btnAddFolder, _chkSubfolders, _btnRemove, _btnClear });
            var barRight = new FlowLayoutPanel { Dock = DockStyle.Right, AutoSize = true, Padding = new Padding(4), FlowDirection = FlowDirection.RightToLeft };
            barRight.Controls.Add(_btnNext1);
            var top = new Panel { Dock = DockStyle.Top, Height = 40 };
            top.Controls.Add(bar);
            top.Controls.Add(barRight);
            bar.Dock = DockStyle.Fill;

            _gridImages.Columns.AddRange(Col(nameof(ImageEntry.Name), 220), Col(nameof(ImageEntry.Extension), 70),
                Col(nameof(ImageEntry.Directory), 300, true), Col(nameof(ImageEntry.Size), 80));
            _gridImages.Columns[nameof(ImageEntry.Size)].DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            _gridImages.Columns[nameof(ImageEntry.Name)].DefaultCellStyle.Font = new Font(SystemFonts.MessageBoxFont, FontStyle.Bold);
            _gridImages.DataSource = _images;
            _gridImages.AllowDrop = true;
            _gridImages.DragEnter += OnDragEnter;
            _gridImages.DragDrop += OnDragDrop;
            _gridImages.Name = "gridImages";
            _gridImages.EnterPressed += (s, e) => { if (Current() != null) ShowInfo(Current().FullPath); };
            _gridImages.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) ShowInfo(_images[e.RowIndex].FullPath); };
            _gridImages.SelectionChanged += (s, e) => LoadPreview();
            _gridImages.ColumnHeaderMouseClick += (s, e) => SortImages(e.ColumnIndex);
            _gridImages.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Delete) RemoveSelected();
                else if (e.KeyCode == Keys.Space && Current() != null) { ViewerLauncher.Show(this, Current().FullPath, _settings); e.Handled = true; }
            };
            _gridImages.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0 && !_gridImages.Rows[e.RowIndex].Selected)
                {
                    _gridImages.ClearSelection();
                    _gridImages.Rows[e.RowIndex].Selected = true;
                    _gridImages.CurrentCell = _gridImages.Rows[e.RowIndex].Cells[0];
                }
            };

            _cView.Font = new Font(_cView.Font, FontStyle.Bold);
            _ctxImages.Items.AddRange(new ToolStripItem[] { _cView, _cViewInternal, _cInfo, _cExplorer, new ToolStripSeparator(), _cRemove });
            _ctxImages.Opening += (s, e) => { if (Current() == null) e.Cancel = true; };
            _cView.Click += (s, e) => ViewerLauncher.Show(this, Current().FullPath, _settings);
            _cViewInternal.Click += (s, e) => ViewerLauncher.Show(this, Current().FullPath, _settings, forceInternal: true);
            _cInfo.Click += (s, e) => ShowInfo(Current().FullPath);
            _cExplorer.Click += (s, e) => ViewerLauncher.ShowInExplorer(Current().FullPath);
            _cRemove.Click += (s, e) => RemoveSelected();
            _gridImages.ContextMenuStrip = _ctxImages;

            var gridHost = new Panel { Dock = DockStyle.Fill };
            gridHost.Controls.Add(_gridImages);
            gridHost.Controls.Add(_dropHint);
            _dropHint.AllowDrop = true;
            _dropHint.DragEnter += OnDragEnter;
            _dropHint.DragDrop += OnDragDrop;
            _dropHint.DoubleClick += (s, e) => AddFilesDialog();

            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel2, SplitterWidth = 6 };
            split.Panel1.Controls.Add(gridHost);
            split.Panel2.Controls.Add(_preview);
            split.Panel2.Controls.Add(_previewInfo);
            split.Panel2.Padding = new Padding(4);
            _tabImages.Controls.Add(split);
            _tabImages.Controls.Add(top);
            _tabImages.Padding = new Padding(6);
            Shown += (s, e) => { try { split.SplitterDistance = Math.Max(200, split.Width - 320); } catch { } };

            _btnAddFiles.Click += (s, e) => AddFilesDialog();
            _btnAddFolder.Click += (s, e) => AddFolderDialog();
            _btnRemove.Click += (s, e) => RemoveSelected();
            _btnClear.Click += (s, e) => _images.Clear();
            _btnNext1.Click += (s, e) => _tabs.SelectedTab = _tabMethods;
            _chkSubfolders.Checked = _settings.IncludeSubfolders;
            _chkSubfolders.CheckedChanged += (s, e) => _settings.IncludeSubfolders = _chkSubfolders.Checked;
        }

        private void BuildMethodsTab()
        {
            // method list (left)
            var left = new Panel { Dock = DockStyle.Fill, Padding = new Padding(4) };
            var orderButtons = new FlowLayoutPanel { Dock = DockStyle.Right, FlowDirection = FlowDirection.TopDown, AutoSize = true, Padding = new Padding(4, 0, 0, 0) };
            orderButtons.Controls.AddRange(new Control[] { _btnUp, _btnDown });
            _lblOps.Dock = DockStyle.Top;
            left.Controls.Add(_lstOps);
            left.Controls.Add(orderButtons);
            left.Controls.Add(_opsHint);
            left.Controls.Add(_lblOps);

            _ops = OperationRegistry.Ordered(_settings.OperationOrder);
            foreach (var d in _ops)
            {
                var editor = d.CreateEditor();
                editor.Bind(_settings);
                _editors[d.Id] = editor;
            }
            FillOpsList();
            _lstOps.SelectedIndexChanged += (s, e) => ShowEditor();
            _lstOps.ItemCheck += (s, e) =>
            {
                if (_fillingOps) return;
                // ItemCheck fires before the state changes -> evaluate with the new value
                _settings.EnabledOperations = _ops.Where((d, i) => i == e.Index ? e.NewValue == CheckState.Checked : _lstOps.GetItemChecked(i))
                    .Select(d => d.Id).ToList();
                UpdateState();
            };
            _btnUp.Click += (s, e) => MoveOp(-1);
            _btnDown.Click += (s, e) => MoveOp(1);

            // editor (right)
            _grpEditor.Controls.Add(_editorHost);
            _grpEditor.Controls.Add(_opDesc);

            var split = new SplitContainer { Dock = DockStyle.Fill, FixedPanel = FixedPanel.Panel1, SplitterWidth = 6 };
            split.Panel1.Controls.Add(left);
            split.Panel2.Controls.Add(_grpEditor);
            split.Panel2.Padding = new Padding(4, 0, 0, 0);
            Shown += (s, e) => { try { split.SplitterDistance = 300; } catch { } };

            // output options (bottom)
            var g = new TableLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, ColumnCount = 5 };
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            g.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            _txtTarget.Dock = DockStyle.Fill;
            _txtTarget.Margin = new Padding(3, 5, 3, 3);
            g.Controls.Add(_lblTarget, 0, 0); g.Controls.Add(_txtTarget, 1, 0); g.Controls.Add(_btnBrowseTarget, 2, 0); g.Controls.Add(_btnOpenTarget, 3, 0);
            var checks = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0) };
            checks.Controls.AddRange(new Control[] { _chkMeta, _chkOverwrite });
            g.Controls.Add(checks, 1, 1); g.SetColumnSpan(checks, 2);
            var actions = new FlowLayoutPanel { AutoSize = true, FlowDirection = FlowDirection.RightToLeft, Dock = DockStyle.Fill, Margin = new Padding(0) };
            actions.Controls.AddRange(new Control[] { _btnNext2, _btnPreview });
            g.Controls.Add(actions, 2, 1); g.SetColumnSpan(actions, 3);
            _grpOutput.Controls.Add(g);

            _tabMethods.Padding = new Padding(6);
            _tabMethods.Controls.Add(split);
            _tabMethods.Controls.Add(_grpOutput);

            _txtTarget.Text = _settings.TargetDirectory ?? "";
            _txtTarget.TextChanged += (s, e) => { _settings.TargetDirectory = _txtTarget.Text.Trim(); UpdateState(); };
            _btnBrowseTarget.Click += (s, e) => BrowseTarget();
            _btnOpenTarget.Click += (s, e) => OpenTarget();
            _chkMeta.Checked = _settings.KeepMetadata;
            _chkMeta.CheckedChanged += (s, e) => _settings.KeepMetadata = _chkMeta.Checked;
            _chkOverwrite.Checked = _settings.OverwriteWithoutAsking;
            _chkOverwrite.CheckedChanged += (s, e) => _settings.OverwriteWithoutAsking = _chkOverwrite.Checked;
            _btnPreview.Click += (s, e) => ShowPreview();
            _btnNext2.Click += (s, e) => _tabs.SelectedTab = _tabRun;
        }

        private void BuildRunTab()
        {
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4) };
            _btnStart.Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 10.5f, FontStyle.Bold);
            _btnStart.BackColor = Accent;
            _btnStart.ForeColor = Color.White;
            _btnStart.FlatStyle = FlatStyle.Flat;
            _btnStart.FlatAppearance.BorderSize = 0;
            _btnStart.MinimumSize = new Size(150, 32);
            _btnCancel.MinimumSize = new Size(110, 32);
            _btnOpenTarget3.Margin = new Padding(24, 3, 3, 3);
            bar.Controls.AddRange(new Control[] { _btnStart, _btnCancel, _progress, _lblProgress, _btnOpenTarget3, _btnExport, _btnClearLog });

            _gridLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "No", Width = 44, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } });
            _gridLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "Source", Width = 300 });
            _gridLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "Target", Width = 300 });
            _gridLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "Result", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, DefaultCellStyle = { WrapMode = DataGridViewTriState.True } });
            _gridLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "Time", Width = 70, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } });
            foreach (DataGridViewColumn c in _gridLog.Columns) c.SortMode = DataGridViewColumnSortMode.NotSortable;
            _gridLog.RowTemplate.Height = 42;
            _gridLog.CellPainting += PaintTwoLineCell;
            _gridLog.CellDoubleClick += (s, e) => { if (e.RowIndex >= 0) OpenLogFile(e.RowIndex, true); };
            _gridLog.CellMouseDown += (s, e) =>
            {
                if (e.Button == MouseButtons.Right && e.RowIndex >= 0) { _gridLog.ClearSelection(); _gridLog.Rows[e.RowIndex].Selected = true; }
            };

            _ctxLog.Items.AddRange(new ToolStripItem[] { _lViewTarget, _lViewSource, _lInfoTarget, _lExplorer });
            _ctxLog.Opening += (s, e) => { if (_gridLog.SelectedRows.Count == 0) e.Cancel = true; };
            _lViewTarget.Click += (s, e) => OpenLogFile(_gridLog.SelectedRows[0].Index, true);
            _lViewSource.Click += (s, e) => OpenLogFile(_gridLog.SelectedRows[0].Index, false);
            _lInfoTarget.Click += (s, e) => { var r = (FileResult)_gridLog.SelectedRows[0].Tag; if (File.Exists(r.Target)) ShowInfo(r.Target); };
            _lExplorer.Click += (s, e) => { var r = (FileResult)_gridLog.SelectedRows[0].Tag; ViewerLauncher.ShowInExplorer(File.Exists(r.Target ?? "") ? r.Target : r.Source); };
            _gridLog.ContextMenuStrip = _ctxLog;

            _tabRun.Padding = new Padding(6);
            _tabRun.Controls.Add(_gridLog);
            _tabRun.Controls.Add(_lblSummary);
            _tabRun.Controls.Add(bar);

            _btnStart.Click += (s, e) => StartProcessing();
            _btnCancel.Click += (s, e) => _cts?.Cancel();
            _btnOpenTarget3.Click += (s, e) => OpenTarget();
            _btnExport.Click += (s, e) => ExportLog();
            _btnClearLog.Click += (s, e) => { _gridLog.Rows.Clear(); _lblSummary.Text = ""; _progress.Value = 0; _lblProgress.Text = ""; };
        }

        #endregion

        #region Language

        private void SetLanguage(AppLanguage lang)
        {
            _settings.Language = lang;
            Loc.Language = lang;
        }

        private void ApplyLanguage()
        {
            Text = "ImagePimper";
            _mFile.Text = Loc.T("Menu.File");
            _mAddFiles.Text = Loc.T("Menu.AddFiles");
            _mAddFolder.Text = Loc.T("Menu.AddFolder");
            _mClear.Text = Loc.T("Menu.ClearList");
            _mExit.Text = Loc.T("Menu.Exit");
            _mProcess.Text = Loc.T("Menu.Process");
            _mStart.Text = Loc.T("Menu.Start");
            _mCancel.Text = Loc.T("Menu.Cancel");
            _mPreview.Text = Loc.T("Menu.Preview");
            _mTools.Text = Loc.T("Menu.Tools");
            _mOptions.Text = Loc.T("Menu.Options");
            _mLanguage.Text = Loc.T("Menu.Language");
            _mGerman.Checked = Loc.Language == AppLanguage.German;
            _mEnglish.Checked = Loc.Language == AppLanguage.English;
            _mHelp.Text = Loc.T("Menu.Help");
            _mManual.Text = Loc.T("Menu.Manual");
            _mAbout.Text = Loc.T("Menu.About");

            _tabImages.Text = "1. " + Loc.T("Tab.Images");
            _tabMethods.Text = "2. " + Loc.T("Tab.Methods");
            _tabRun.Text = "3. " + Loc.T("Tab.Run");

            _btnAddFiles.Text = Loc.T("Images.AddFiles");
            _btnAddFolder.Text = Loc.T("Images.AddFolder");
            _chkSubfolders.Text = Loc.T("Images.Subfolders");
            _btnRemove.Text = Loc.T("Images.Remove");
            _btnClear.Text = Loc.T("Images.Clear");
            _btnNext1.Text = Loc.T("Images.Next");
            _dropHint.Text = Loc.T("Images.DropHint", string.Join(", ", FormatRegistry.Readable.Select(f => f.Id)));
            _gridImages.Columns[nameof(ImageEntry.Name)].HeaderText = Loc.T("Col.Name");
            _gridImages.Columns[nameof(ImageEntry.Extension)].HeaderText = Loc.T("Col.Extension");
            _gridImages.Columns[nameof(ImageEntry.Directory)].HeaderText = Loc.T("Col.SourcePath");
            _gridImages.Columns[nameof(ImageEntry.Size)].HeaderText = Loc.T("Col.Size");
            _cView.Text = Loc.T("Ctx.View");
            _cViewInternal.Text = Loc.T("Ctx.ViewInternal");
            _cInfo.Text = Loc.T("Ctx.Info");
            _cExplorer.Text = Loc.T("Ctx.Explorer");
            _cRemove.Text = Loc.T("Images.Remove");

            _lblOps.Text = Loc.T("Methods.List");
            _opsHint.Text = Loc.T("Methods.Hint");
            _btnUp.Text = "▲"; _btnDown.Text = "▼";
            _toolTip.SetToolTip(_btnUp, Loc.T("Methods.Up"));
            _toolTip.SetToolTip(_btnDown, Loc.T("Methods.Down"));
            FillOpsList();
            foreach (var ed in _editors.Values) ed.ApplyLanguage();
            ShowEditor();
            _grpOutput.Text = Loc.T("Output.Title");
            _lblTarget.Text = Loc.T("Output.TargetDir");
            _btnOpenTarget.Text = Loc.T("Output.Open");
            _chkMeta.Text = Loc.T("Output.KeepMeta");
            _chkOverwrite.Text = Loc.T("Output.Overwrite");
            _btnPreview.Text = Loc.T("Output.Preview");
            _btnNext2.Text = Loc.T("Methods.Next");

            _btnStart.Text = "▶  " + Loc.T("Run.Start");
            _btnCancel.Text = Loc.T("Run.Cancel");
            _btnOpenTarget3.Text = Loc.T("Run.OpenTarget");
            _btnExport.Text = Loc.T("Run.Export");
            _btnClearLog.Text = Loc.T("Run.ClearLog");
            _gridLog.Columns["No"].HeaderText = "#";
            _gridLog.Columns["Source"].HeaderText = Loc.T("Col.Source");
            _gridLog.Columns["Target"].HeaderText = Loc.T("Col.Target");
            _gridLog.Columns["Result"].HeaderText = Loc.T("Col.Result");
            _gridLog.Columns["Time"].HeaderText = Loc.T("Col.Duration");
            _lViewTarget.Text = Loc.T("Log.ViewTarget");
            _lViewSource.Text = Loc.T("Log.ViewSource");
            _lInfoTarget.Text = Loc.T("Log.InfoTarget");
            _lExplorer.Text = Loc.T("Ctx.Explorer");
            UpdateState();
        }

        #endregion

        #region Area 1 – images

        private ImageEntry Current() => _gridImages.CurrentRow != null && _gridImages.CurrentRow.Index < _images.Count ? _images[_gridImages.CurrentRow.Index] : null;

        private void AddFilesDialog()
        {
            using (var dlg = new OpenFileDialog
            {
                Multiselect = true,
                Title = Loc.T("Images.AddFiles"),
                Filter = FormatRegistry.OpenFileFilter(Loc.T("Filter.AllImages"), Loc.T("Filter.AllFiles")),
                InitialDirectory = Directory.Exists(_settings.LastSourceDirectory ?? "") ? _settings.LastSourceDirectory : Environment.GetFolderPath(Environment.SpecialFolder.MyPictures),
            })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _settings.LastSourceDirectory = Path.GetDirectoryName(dlg.FileNames[0]);
                AddPaths(dlg.FileNames);
            }
        }

        private void AddFolderDialog()
        {
            using (var dlg = new FolderBrowserDialog { Description = Loc.T("Images.AddFolder"), ShowNewFolderButton = false, SelectedPath = _settings.LastSourceDirectory ?? "" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                _settings.LastSourceDirectory = dlg.SelectedPath;
                AddPaths(new[] { dlg.SelectedPath });
            }
        }

        /// <summary>Adds files and folders; unsupported files and duplicates are ignored.</summary>
        private void AddPaths(IEnumerable<string> paths)
        {
            var existing = new HashSet<string>(_images.Select(i => i.FullPath), StringComparer.OrdinalIgnoreCase);
            int ignored = 0;
            var files = new List<string>();
            foreach (var p in paths)
            {
                if (Directory.Exists(p))
                {
                    try
                    {
                        files.AddRange(Directory.EnumerateFiles(p, "*.*", _chkSubfolders.Checked ? SearchOption.AllDirectories : SearchOption.TopDirectoryOnly)
                            .Where(FormatRegistry.IsSupportedInput).OrderBy(f => f, StringComparer.OrdinalIgnoreCase));
                    }
                    catch (Exception ex) { MessageBox.Show(this, ex.Message, "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
                }
                else if (File.Exists(p))
                {
                    if (FormatRegistry.IsSupportedInput(p)) files.Add(p); else ignored++;
                }
            }
            _images.RaiseListChangedEvents = false;
            foreach (var f in files)
                if (existing.Add(f)) _images.Add(new ImageEntry(f));
            _images.RaiseListChangedEvents = true;
            _images.ResetBindings();
            if (ignored > 0)
                MessageBox.Show(this, Loc.T("Msg.Ignored", ignored), "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>Files/folders passed on the command line (e.g. "Send to" or drag onto the exe).</summary>
        public void AddFromCommandLine(string[] paths) => AddPaths(paths);

        private void RemoveSelected()
        {
            var sel = _gridImages.SelectedRows.Cast<DataGridViewRow>().Select(r => _images[r.Index]).ToList();
            foreach (var s in sel) _images.Remove(s);
        }

        private int _sortColumn = -1;
        private bool _sortAsc = true;

        private void SortImages(int column)
        {
            _sortAsc = column == _sortColumn ? !_sortAsc : true;
            _sortColumn = column;
            var prop = _gridImages.Columns[column].DataPropertyName;
            Func<ImageEntry, IComparable> key;
            switch (prop)
            {
                case nameof(ImageEntry.Extension): key = i => i.Extension; break;
                case nameof(ImageEntry.Directory): key = i => i.Directory; break;
                case nameof(ImageEntry.Size): key = i => { try { return new FileInfo(i.FullPath).Length; } catch { return 0L; } }; break;
                default: key = i => i.Name; break;
            }
            var sorted = (_sortAsc ? _images.OrderBy(key) : _images.OrderByDescending(key)).ToList();
            _images.RaiseListChangedEvents = false;
            _images.Clear();
            foreach (var s in sorted) _images.Add(s);
            _images.RaiseListChangedEvents = true;
            _images.ResetBindings();
            foreach (DataGridViewColumn c in _gridImages.Columns) c.HeaderCell.SortGlyphDirection = SortOrder.None;
            _gridImages.Columns[column].HeaderCell.SortGlyphDirection = _sortAsc ? SortOrder.Ascending : SortOrder.Descending;
        }

        private async void LoadPreview()
        {
            _previewCts?.Cancel();
            var cur = Current();
            if (cur == null) { SetPreview(null, ""); return; }
            var cts = _previewCts = new CancellationTokenSource();
            _previewInfo.Text = Loc.T("Common.Loading");
            try
            {
                await Task.Delay(120, cts.Token);
                var path = cur.FullPath;
                var bmp = await Task.Run(() => ImageLoader.LoadBitmap(path, _settings.SvgDensity, 600), cts.Token);
                if (cts.IsCancellationRequested) { bmp.Dispose(); return; }
                SetPreview(bmp, $"{cur.Name}.{cur.Extension.ToLowerInvariant()}\n{cur.Size}");
            }
            catch (OperationCanceledException) { }
            catch (Exception ex) { SetPreview(null, Loc.T("Msg.Error", ex.Message)); }
        }

        private void SetPreview(Image img, string text)
        {
            var old = _preview.Image;
            _preview.Image = img;
            old?.Dispose();
            _previewInfo.Text = text;
        }

        private void ShowInfo(string path) => new ImageInfoForm(path, _settings.SvgDensity).Show(this);

        private void OnDragEnter(object sender, DragEventArgs e)
        {
            e.Effect = !_running && e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        }

        private void OnDragDrop(object sender, DragEventArgs e)
        {
            if (e.Data.GetData(DataFormats.FileDrop) is string[] paths)
            {
                AddPaths(paths);
                _tabs.SelectedTab = _tabImages;
            }
        }

        #endregion

        #region Area 2 – methods

        private void FillOpsList()
        {
            if (_ops == null) return;
            int sel = _lstOps.SelectedIndex;
            _fillingOps = true;
            _lstOps.BeginUpdate();
            _lstOps.Items.Clear();
            foreach (var d in _ops)
                _lstOps.Items.Add(Loc.T(d.TitleKey) + (d.IsOutputStage ? "  ⤓" : ""), _settings.EnabledOperations.Contains(d.Id));
            _lstOps.EndUpdate();
            _fillingOps = false;
            _lstOps.SelectedIndex = sel >= 0 && sel < _lstOps.Items.Count ? sel : 0;
        }

        private void ShowEditor()
        {
            int i = _lstOps.SelectedIndex;
            if (_ops == null || i < 0) return;
            var d = _ops[i];
            _grpEditor.Text = Loc.T(d.TitleKey);
            _opDesc.Text = Loc.T(d.DescriptionKey);
            var ed = _editors[d.Id];
            if (_editorHost.Controls.Count == 0 || _editorHost.Controls[0] != ed)
            {
                _editorHost.Controls.Clear();
                _editorHost.Controls.Add(ed);
            }
            _btnUp.Enabled = !d.IsOutputStage && i > 0;
            _btnDown.Enabled = !d.IsOutputStage && i + 1 < _ops.Count && !_ops[i + 1].IsOutputStage;
        }

        private void MoveOp(int delta)
        {
            int i = _lstOps.SelectedIndex, j = i + delta;
            if (i < 0 || j < 0 || j >= _ops.Count || _ops[i].IsOutputStage || _ops[j].IsOutputStage) return;
            var tmp = _ops[i]; _ops[i] = _ops[j]; _ops[j] = tmp;
            _settings.OperationOrder = _ops.Select(d => d.Id).ToList();
            FillOpsList();
            _lstOps.SelectedIndex = j;
        }

        private List<OperationDescriptor> EnabledOps() => _ops.Where(d => _settings.EnabledOperations.Contains(d.Id)).ToList();

        private void BrowseTarget()
        {
            using (var dlg = new FolderBrowserDialog { Description = Loc.T("Output.TargetDir"), ShowNewFolderButton = true, SelectedPath = _txtTarget.Text })
                if (dlg.ShowDialog(this) == DialogResult.OK) _txtTarget.Text = dlg.SelectedPath;
        }

        private void OpenTarget()
        {
            if (Directory.Exists(_settings.TargetDirectory ?? "")) ViewerLauncher.ShowInExplorer(_settings.TargetDirectory);
        }

        private BatchJob BuildJob(IEnumerable<string> files, string targetDir)
        {
            var job = new BatchJob();
            job.Files.AddRange(files);
            var enabled = EnabledOps();
            foreach (var d in enabled.Where(d => !d.IsOutputStage))
                job.Operations.Add(d.CreateOperation(_settings));
            job.Output = new OutputOptions
            {
                TargetDirectory = targetDir,
                TargetFormatId = enabled.Any(d => d.Id == "Format") ? _settings.TargetFormatId : null,
                Rename = enabled.Any(d => d.Id == "Rename") ? _settings.Rename : null,
                KeepMetadata = _settings.KeepMetadata,
                OverwriteWithoutAsking = _settings.OverwriteWithoutAsking,
                AutoOrient = _settings.AutoOrient,
                Quality = _settings.Quality,
                SvgDensity = _settings.SvgDensity,
            };
            return job;
        }

        /// <summary>Runs the configured methods on the selected image into a temp folder and shows the result.</summary>
        private async void ShowPreview()
        {
            var cur = Current() ?? _images.FirstOrDefault();
            if (cur == null) { Info(Loc.T("Msg.NoImages")); return; }
            if (EnabledOps().Count == 0) { Info(Loc.T("Msg.NoMethods")); return; }
            var dir = Path.Combine(Path.GetTempPath(), "ImagePimper", "Preview");
            var job = BuildJob(new[] { cur.FullPath }, dir);
            job.Output.OverwriteWithoutAsking = true;
            Cursor = Cursors.WaitCursor;
            _btnPreview.Enabled = false;
            try
            {
                var result = await Task.Run(() => new BatchProcessor().Run(job, CancellationToken.None)[0]);
                if (result.IsSuccess) ViewerLauncher.Show(this, result.Target, _settings, forceInternal: true, title: Loc.T("Output.PreviewTitle"));
                else MessageBox.Show(this, result.Message, "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                Cursor = Cursors.Default;
                _btnPreview.Enabled = true;
            }
        }

        #endregion

        #region Area 3 – run & protocol

        private async void StartProcessing()
        {
            if (_running) return;
            if (_images.Count == 0) { Info(Loc.T("Msg.NoImages")); _tabs.SelectedTab = _tabImages; return; }
            if (EnabledOps().Count == 0) { Info(Loc.T("Msg.NoMethods")); _tabs.SelectedTab = _tabMethods; return; }
            var target = (_settings.TargetDirectory ?? "").Trim();
            if (target.Length == 0 || !Path.IsPathRooted(target)) { Info(Loc.T("Msg.NoTargetDir")); _tabs.SelectedTab = _tabMethods; _txtTarget.Focus(); return; }
            if (!Directory.Exists(target))
            {
                if (MessageBox.Show(this, Loc.T("Msg.CreateTargetDir", target), "ImagePimper", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                try { Directory.CreateDirectory(target); }
                catch (Exception ex) { Info(ex.Message); return; }
            }
            _settings.Save();

            var job = BuildJob(_images.Select(i => i.FullPath), target);
            var processor = new BatchProcessor
            {
                ConfirmOverwrite = (path, isSource) => (OverwriteDecision)Invoke(new Func<OverwriteDecision>(() => OverwriteDialog.Ask(this, path, isSource))),
            };
            int done = 0, total = job.Files.Count;
            processor.FileProcessed += (s, r) => BeginInvoke(new Action(() =>
            {
                AddLogRow(r);
                done++;
                _progress.Value = Math.Min(_progress.Maximum, done);
                _lblProgress.Text = $"{done} / {total}";
            }));

            _tabs.SelectedTab = _tabRun;
            _gridLog.Rows.Clear();
            _lblSummary.Text = "";
            _lblSummary.BackColor = SystemColors.Control;
            _progress.Maximum = total;
            _progress.Value = 0;
            _lblProgress.Text = $"0 / {total}";
            _cts = new CancellationTokenSource();
            SetRunning(true);
            List<FileResult> results = null;
            try
            {
                var token = _cts.Token;
                results = await Task.Run(() => processor.Run(job, token));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                SetRunning(false);
            }
            if (results != null) ShowSummary(results);
        }

        private void SetRunning(bool running)
        {
            _running = running;
            _tabImages.Enabled = _tabMethods.Enabled = !running;
            _btnStart.Enabled = _mStart.Enabled = !running;
            _btnCancel.Enabled = _mCancel.Enabled = running;
            _mFile.Enabled = _mTools.Enabled = _mPreview.Enabled = !running;
            _btnClearLog.Enabled = !running;
            _btnStart.BackColor = running ? Color.Gray : Accent;
            UseWaitCursor = false;
        }

        private void AddLogRow(FileResult r)
        {
            int idx = _gridLog.Rows.Add(r.Index + 1, r.Source, r.Target ?? "", StatusText(r) + (string.IsNullOrEmpty(r.Message) ? "" : "\n" + r.Message),
                r.Duration.TotalSeconds.ToString("0.0 s", Loc.Culture));
            var row = _gridLog.Rows[idx];
            row.Tag = r;
            var color = RowColor(r.Status);
            row.DefaultCellStyle.BackColor = color;
            row.DefaultCellStyle.SelectionBackColor = ControlPaint.Dark(color, 0.05f);
            row.DefaultCellStyle.SelectionForeColor = Color.Black;
            int lines = Math.Max(2, row.Cells["Result"].Value.ToString().Split('\n').Length);
            row.Height = Math.Max(42, 8 + lines * (Font.Height + 2));
            _gridLog.FirstDisplayedScrollingRowIndex = idx;
        }

        private static Color RowColor(ResultStatus s)
        {
            switch (s)
            {
                case ResultStatus.Success: return OkColor;
                case ResultStatus.Warning: return WarnColor;
                case ResultStatus.Error: return ErrorColor;
                default: return SkipColor;
            }
        }

        private static string StatusText(FileResult r) => Loc.T("Status." + r.Status);

        /// <summary>Draws file name (bold) and folder (gray) in two lines.</summary>
        private void PaintTwoLineCell(object sender, DataGridViewCellPaintingEventArgs e)
        {
            if (e.RowIndex < 0 || (e.ColumnIndex != 1 && e.ColumnIndex != 2)) return;
            e.PaintBackground(e.ClipBounds, (e.State & DataGridViewElementStates.Selected) != 0);
            var path = e.Value as string;
            if (!string.IsNullOrEmpty(path))
            {
                var b = e.CellBounds;
                var r1 = new Rectangle(b.X + 4, b.Y + 4, b.Width - 8, b.Height / 2 - 2);
                var r2 = new Rectangle(b.X + 4, b.Y + b.Height / 2, b.Width - 8, b.Height / 2 - 4);
                if (_gridLog.Rows[e.RowIndex].Height > 46) { r1.Height = Font.Height + 4; r2.Y = r1.Bottom; r2.Height = Font.Height + 4; }
                const TextFormatFlags f = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
                using (var bold = new Font(e.CellStyle.Font, FontStyle.Bold))
                    TextRenderer.DrawText(e.Graphics, Path.GetFileName(path), bold, r1, Color.Black, f);
                TextRenderer.DrawText(e.Graphics, Path.GetDirectoryName(path), e.CellStyle.Font, r2, Color.FromArgb(90, 90, 90), TextFormatFlags.PathEllipsis | f);
            }
            e.Handled = true;
        }

        private void ShowSummary(List<FileResult> results)
        {
            int ok = results.Count(r => r.Status == ResultStatus.Success);
            int warn = results.Count(r => r.Status == ResultStatus.Warning);
            int err = results.Count(r => r.Status == ResultStatus.Error);
            int skip = results.Count(r => r.Status == ResultStatus.Skipped || r.Status == ResultStatus.Cancelled);
            _lblSummary.Text = Loc.T("Run.Summary", ok, warn, err, skip, results.Sum(r => r.Duration.TotalSeconds).ToString("0.0", Loc.Culture));
            _lblSummary.BackColor = err > 0 ? ErrorColor : OkColor;
            (err > 0 ? SystemSounds.Exclamation : SystemSounds.Asterisk).Play();
        }

        private void OpenLogFile(int row, bool target)
        {
            if (row < 0 || !(_gridLog.Rows[row].Tag is FileResult r)) return;
            var path = target ? r.Target : r.Source;
            if (!string.IsNullOrEmpty(path) && File.Exists(path)) ViewerLauncher.Show(this, path, _settings);
        }

        private void ExportLog()
        {
            if (_gridLog.Rows.Count == 0) return;
            using (var dlg = new SaveFileDialog { Filter = "CSV (*.csv)|*.csv", FileName = $"ImagePimper_{DateTime.Now:yyyyMMdd_HHmmss}.csv" })
            {
                if (dlg.ShowDialog(this) != DialogResult.OK) return;
                var sb = new StringBuilder();
                sb.AppendLine("No;Source;Target;Status;Message;Seconds");
                foreach (DataGridViewRow row in _gridLog.Rows)
                {
                    var r = (FileResult)row.Tag;
                    string Q(string s) => "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
                    sb.AppendLine(string.Join(";", r.Index + 1, Q(r.Source), Q(r.Target), r.Status, Q(r.Message), r.Duration.TotalSeconds.ToString("0.00", Loc.Culture)));
                }
                File.WriteAllText(dlg.FileName, sb.ToString(), new UTF8Encoding(true));
            }
        }

        #endregion

        #region misc

        private void UpdateState()
        {
            if (_stCount == null) return;
            bool has = _images.Count > 0;
            _dropHint.Visible = !has;
            _gridImages.Visible = has;
            _btnRemove.Enabled = _btnClear.Enabled = _mClear.Enabled = has;
            _stCount.Text = Loc.T("Status.Images", _images.Count);
            var en = _ops == null ? new List<OperationDescriptor>() : EnabledOps();
            _stMethods.Text = Loc.T("Status.Methods") + " " + (en.Count == 0 ? "–" : string.Join(" → ", en.Select(d => Loc.T(d.TitleKey))));
            _stTarget.Text = Loc.T("Status.Target") + " " + (string.IsNullOrEmpty(_settings.TargetDirectory) ? "–" : _settings.TargetDirectory);
            if (!_running) { _btnCancel.Enabled = _mCancel.Enabled = false; }
        }

        private void Info(string text) => MessageBox.Show(this, text, "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Information);

        private void ShowOptions()
        {
            using (var f = new OptionsForm(_settings))
            {
                if (f.ShowDialog(this) != DialogResult.OK) return;
                _chkMeta.Checked = _settings.KeepMetadata;
                _chkOverwrite.Checked = _settings.OverwriteWithoutAsking;
                foreach (var ed in _editors.Values) ed.Bind(_settings);
            }
        }

        private void OpenManual()
        {
            var name = Loc.Language == AppLanguage.German ? "Benutzerhandbuch_DE" : "UserManual_EN";
            var dir = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "docs");
            foreach (var ext in new[] { ".docx", ".md" })
            {
                var p = Path.Combine(dir, name + ext);
                if (File.Exists(p)) { ViewerLauncher.OpenWithShell(this, p); return; }
            }
            Info(Loc.T("Msg.ManualMissing", dir));
        }

        private void RestoreWindow()
        {
            var bounds = new Rectangle(_settings.WindowX, _settings.WindowY, Math.Max(900, _settings.WindowWidth), Math.Max(600, _settings.WindowHeight));
            if (_settings.WindowX < 0 || !Screen.AllScreens.Any(s => s.WorkingArea.IntersectsWith(bounds)))
            {
                var wa = Screen.PrimaryScreen.WorkingArea;
                bounds = new Rectangle(wa.X + (wa.Width - bounds.Width) / 2, wa.Y + (wa.Height - bounds.Height) / 2, Math.Min(bounds.Width, wa.Width), Math.Min(bounds.Height, wa.Height));
            }
            Bounds = bounds;
            if (_settings.WindowMaximized) WindowState = FormWindowState.Maximized;
        }

        private void OnFormClosing(object sender, FormClosingEventArgs e)
        {
            if (_running)
            {
                if (MessageBox.Show(this, Loc.T("Msg.CancelRunning"), "ImagePimper", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                {
                    e.Cancel = true;
                    return;
                }
                _cts?.Cancel();
            }
            var b = WindowState == FormWindowState.Normal ? Bounds : RestoreBounds;
            _settings.WindowX = b.X; _settings.WindowY = b.Y; _settings.WindowWidth = b.Width; _settings.WindowHeight = b.Height;
            _settings.WindowMaximized = WindowState == FormWindowState.Maximized;
            _settings.OperationOrder = _ops.Select(d => d.Id).ToList();
            _settings.Save();
        }

        #endregion
    }
}
