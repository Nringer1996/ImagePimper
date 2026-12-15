using System;
using System.Windows.Forms;

namespace ImagePimper.Controls
{
    /// <summary>DataGridView that reports the Enter key instead of moving to the next row.</summary>
    public sealed class KeyGrid : DataGridView
    {
        public event EventHandler EnterPressed;

        protected override bool ProcessDialogKey(Keys keyData)
        {
            if (keyData == Keys.Enter && EnterPressed != null && CurrentRow != null) { EnterPressed(this, EventArgs.Empty); return true; }
            return base.ProcessDialogKey(keyData);
        }

        protected override bool ProcessDataGridViewKey(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && e.Modifiers == Keys.None && EnterPressed != null && CurrentRow != null) { EnterPressed(this, EventArgs.Empty); return true; }
            return base.ProcessDataGridViewKey(e);
        }
    }
}
