using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;
using ImagePimper.Core.Localization;
using ImagePimper.Settings;

namespace ImagePimper.Forms
{
    /// <summary>Opens an image with the configured external tool or the internal viewer.</summary>
    internal static class ViewerLauncher
    {
        public static void Show(IWin32Window owner, string path, AppSettings settings, bool forceInternal = false, string title = null)
        {
            if (!File.Exists(path))
            {
                MessageBox.Show(owner, Loc.T("Msg.FileNotFound", path), "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            if (!forceInternal && !string.IsNullOrWhiteSpace(settings.ExternalViewerPath))
            {
                try
                {
                    var args = string.IsNullOrWhiteSpace(settings.ExternalViewerArguments) ? "\"{0}\"" : settings.ExternalViewerArguments;
                    Process.Start(new ProcessStartInfo(settings.ExternalViewerPath, args.Replace("{0}", path)) { UseShellExecute = false });
                    return;
                }
                catch (Exception ex)
                {
                    MessageBox.Show(owner, Loc.T("Msg.ViewerFailed", ex.Message), "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            }
            new ImageViewerForm(path, settings.SvgDensity, title).Show(owner);
        }

        public static void OpenWithShell(IWin32Window owner, string path)
        {
            try { Process.Start(new ProcessStartInfo(path) { UseShellExecute = true }); }
            catch (Exception ex) { MessageBox.Show(owner, ex.Message, "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Warning); }
        }

        public static void ShowInExplorer(string path)
        {
            if (File.Exists(path)) Process.Start("explorer.exe", "/select,\"" + path + "\"");
            else if (Directory.Exists(path)) Process.Start("explorer.exe", "\"" + path + "\"");
        }
    }
}
