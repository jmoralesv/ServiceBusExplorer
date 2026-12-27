using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using ServiceBusExplorer.UIHelpers;

namespace ServiceBusExplorer.Controls
{
    public partial class AccidentalDeletionPreventionCheckControl : UserControl
    {
        #region Private Constants
        private const string DeletionBlockedTitle = "Deletion Blocked";
        private const string DeletionBlockedMessage = "The deletion will not proceed unless you indicate your intention by typing the name of the item shown.";
        #endregion

        private readonly Dictionary<Control, Padding> logicalMargins = new Dictionary<Control, Padding>();

        #region Public Constructors
        public AccidentalDeletionPreventionCheckControl()
        {
            InitializeComponent();
            foreach (Control child in tableLayoutPanel.Controls)
            {
                logicalMargins[child] = ScaleMargin(child.Margin, DeviceDpi, 96);
            }
        }
        #endregion

        #region Public Properties
        public string DeletionScopePromptText
        {
            get => lblDeletionScopePromptText.Text;
            set => lblDeletionScopePromptText.Text = value;
        }

        public bool DisableFurtherChecks
        {
            get => chkDisableAccidentalDeletionPrevention.Checked;
            set => chkDisableAccidentalDeletionPrevention.Checked = value;
        }
        #endregion

        #region Public Methods
        public bool CheckAcceptanceAndNotifyUser()
        {
            bool isAccepted = string.Equals(
                txtDeletionScopePromptCheck.Text.Trim(),
                lblDeletionScopePromptText.Text,
                StringComparison.InvariantCultureIgnoreCase);

            if (!isAccepted)
            {
                MessageBox.Show(
                    FindForm(),
                    DeletionBlockedMessage,
                    DeletionBlockedTitle,
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Warning);
            }

            return isAccepted;
        }

        // WinForms does not rescale the margins of this control's children reliably when the form's DPI
        // changes, so the form restores them from their 96-DPI values and sizes the control to its content.
        public void UpdateLayout(int dpi, int width)
        {
            foreach (var logicalMargin in logicalMargins)
            {
                logicalMargin.Key.Margin = ScaleMargin(logicalMargin.Value, 96, dpi);
            }

            Size = new Size(width, tableLayoutPanel.GetPreferredSize(new Size(width, 0)).Height);
        }
        #endregion

        private static Padding ScaleMargin(Padding margin, int sourceDpi, int targetDpi)
        {
            return new Padding(
                DpiAwareHelper.ScaleBetweenDpi(margin.Left, sourceDpi, targetDpi),
                DpiAwareHelper.ScaleBetweenDpi(margin.Top, sourceDpi, targetDpi),
                DpiAwareHelper.ScaleBetweenDpi(margin.Right, sourceDpi, targetDpi),
                DpiAwareHelper.ScaleBetweenDpi(margin.Bottom, sourceDpi, targetDpi));
        }
    }
}
