using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using ImagePimper.Controls;
using ImagePimper.Core.Localization;

namespace ImagePimper.Forms
{
    public sealed class AboutForm : Form
    {
        public AboutForm()
        {
            Text = Loc.T("About.Title");
            Icon = AppIcon.Icon;
            AutoScaleDimensions = new SizeF(96F, 96F);
            AutoScaleMode = AutoScaleMode.Dpi;
            FormBorderStyle = FormBorderStyle.FixedDialog;
            MaximizeBox = MinimizeBox = false;
            ShowInTaskbar = false;
            StartPosition = FormStartPosition.CenterParent;
            AutoSize = true;
            AutoSizeMode = AutoSizeMode.GrowAndShrink;
            Padding = new Padding(16);

            var layout = new TableLayoutPanel { AutoSize = true, ColumnCount = 2 };
            var pic = new PictureBox { Image = AppIcon.Large(128), Size = new Size(128, 128), SizeMode = PictureBoxSizeMode.Zoom, Margin = new Padding(0, 0, 16, 0) };
            var text = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            var title = new Label { Text = "ImagePimper", AutoSize = true, Font = new Font(SystemFonts.MessageBoxFont.FontFamily, 20f, FontStyle.Bold), ForeColor = Color.FromArgb(124, 58, 237) };
            var version = Assembly.GetExecutingAssembly().GetName().Version;
            var info = new Label
            {
                AutoSize = true,
                MaximumSize = new Size(420, 0),
                Text = Loc.T("About.Text", version.ToString(3)) + "\n\nMagick.NET " + typeof(ImageMagick.MagickImage).Assembly.GetName().Version.ToString(3) +
                       " (ImageMagick, Apache 2.0)\nOpenCvSharp4 " + typeof(OpenCvSharp.Mat).Assembly.GetName().Version.ToString(3) + " (OpenCV, Apache 2.0)",
            };
            var ok = Ui.Button(Loc.T("Common.OK"));
            ok.DialogResult = DialogResult.OK;
            AcceptButton = CancelButton = ok;
            text.Controls.AddRange(new Control[] { title, info, ok });
            layout.Controls.Add(pic, 0, 0);
            layout.Controls.Add(text, 1, 0);
            Controls.Add(layout);
        }
    }
}
