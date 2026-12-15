using System;
using System.Threading;
using System.Windows.Forms;
using ImagePimper.Core.Localization;
using ImagePimper.Forms;
using ImagePimper.Settings;

namespace ImagePimper
{
    internal static class Program
    {
        [STAThread]
        private static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (s, e) => ShowError(e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (s, e) => ShowError(e.ExceptionObject as Exception);

            var settings = AppSettings.Load();
            Loc.Language = settings.Language;
            Thread.CurrentThread.CurrentUICulture = Loc.Culture;

            var form = new MainForm(settings);
            if (args.Length > 0) form.Shown += (s, e) => form.AddFromCommandLine(args);
            Application.Run(form);
        }

        private static void ShowError(Exception ex)
        {
            MessageBox.Show(Loc.T("Msg.Unexpected", ex?.Message), "ImagePimper", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }
}
