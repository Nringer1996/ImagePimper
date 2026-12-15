using System.Windows.Forms;
using ImagePimper.Settings;

namespace ImagePimper.Operations
{
    /// <summary>Base class for the settings panel of a conversion method. Changes are written directly to the settings.</summary>
    public class OperationEditor : UserControl
    {
        protected AppSettings Settings { get; private set; }
        protected bool Loading { get; set; }

        public OperationEditor()
        {
            AutoScroll = true;
            Dock = DockStyle.Fill;
        }

        public void Bind(AppSettings settings)
        {
            Settings = settings;
            Loading = true;
            try { OnBind(); } finally { Loading = false; }
        }

        protected virtual void OnBind() { }

        /// <summary>Relabels all controls in the current language.</summary>
        public virtual void ApplyLanguage() { }
    }
}
