using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using ServiceBusExplorer.UIHelpers;

namespace ServiceBusExplorer.Forms
{
    /// <summary>
    /// Base form for PerMonitorV2 on .NET Framework 4.8. WinForms initializes Form.DeviceDpi with the
    /// system DPI, and Windows sends no WM_DPICHANGED when it creates the window on a monitor with
    /// another DPI, so the form replays that message once its handle exists. Later monitor moves then
    /// take the regular WinForms DPI-change path.
    /// Also re-runs layout after a DPI change so anchored controls fit the rescaled bounds, and attaches the
    /// menu check mark workaround in DpiAwareHelper to the form's menus.
    /// </summary>
    public class DpiAwareForm : ThemedForm
    {
        private const int TreeViewLogicalItemHeight = 20;
        private bool startupDpiApplied;
        private bool replayingDpiChange;
        private bool activationDeferred;

        // During the replay, every MinimumSize change (by Form.OnDpiChanged when the DPI decreases, and by
        // OnDpiChanged below) calls SetWindowPos without SWP_NOACTIVATE, which activates the hidden form.
        // WinForms would raise Activated and pick the initial focus before the child controls exist, and
        // Windows does not activate the form again when it is shown. The activation is therefore passed to
        // WinForms once the form is visible.
        protected override void WndProc(ref Message m)
        {
            if (replayingDpiChange && m.Msg == NativeMethods.WM_ACTIVATE && (m.WParam.ToInt64() & 0xFFFF) != 0)
            {
                activationDeferred = true;
                return;
            }

            base.WndProc(ref m);
        }

        protected override void SetVisibleCore(bool value)
        {
            base.SetVisibleCore(value);
            if (value && activationDeferred)
            {
                activationDeferred = false;
                if (ActiveForm == this)
                {
                    NativeMethods.SendMessage(Handle, NativeMethods.WM_ACTIVATE, NativeMethods.WA_ACTIVE, 0);
                }
            }
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (startupDpiApplied)
            {
                return;
            }

            startupDpiApplied = true;
            DpiAwareHelper.AttachMenuCheckMarkScaling(this);
            var windowDpi = DpiAwareHelper.GetCurrentDpi(this);
            if (windowDpi != DeviceDpi)
            {
                ReplayDpiChange(windowDpi);
                return;
            }

            OnDpiScaleChanged();
            PerformLayout();
            SynchronizeDpiAutoScaleDimensions(DeviceDpi);
            Invalidate(true);
        }

        protected override void OnDpiChanged(DpiChangedEventArgs e)
        {
            if (e.DeviceDpiNew == e.DeviceDpiOld)
            {
                base.OnDpiChanged(e);
                return;
            }

            var minimumSize = MinimumSize;
            // CurrentAutoScaleDimensions keeps the old DPI until base rescales the form. Any other baseline
            // would autoscale explicitly sized controls before base scales them back, pinning their padding
            // and margins to the old DPI.
            SynchronizeDpiAutoScaleDimensions(e.DeviceDpiOld);
            base.OnDpiChanged(e);

            // Form.OnDpiChanged pins MinimumSize to the new window size when the DPI decreases.
            MinimumSize = ScaleSize(minimumSize, (float)e.DeviceDpiNew / e.DeviceDpiOld);
            OnDpiScaleChanged();
            PerformLayout();
            SynchronizeDpiAutoScaleDimensions(DeviceDpi);
            Invalidate(true);
        }

        /// <summary>
        /// Recomputes DPI-dependent values (item heights, image sizes, custom metrics).
        /// Called once after handle creation (after the startup correction) and on every DPI change.
        /// </summary>
        protected virtual void OnDpiScaleChanged()
        {
        }

        protected void SynchronizeDpiAutoScaleDimensions(int dpi)
        {
            SynchronizeDpiAutoScaleDimensions(this, dpi);
        }

        // Rows must fit the 16px node icons too: the designer ItemHeight (20 logical px) is the
        // floor and the font line height may raise it. Font.GetHeight(dpi) is exact for the
        // monitor the window is on; Font.Height uses the DPI captured when the Font was created.
        protected void ScaleTreeViewItemHeight(TreeView treeView)
        {
            var dpi = DpiAwareHelper.GetCurrentDpi(this);
            treeView.ItemHeight = Math.Max((int)Math.Ceiling(treeView.Font.GetHeight(dpi)),
                DpiAwareHelper.ScaleToCurrentDpi(this, TreeViewLogicalItemHeight));
        }

        private void ReplayDpiChange(int windowDpi)
        {
            var layoutDpi = DeviceDpi;
            var suggestedBounds = Bounds;
            replayingDpiChange = true;
            try
            {
                if (WindowState == FormWindowState.Normal)
                {
                    // WinForms sized the window with the frame of the layout DPI, which made the client area
                    // larger than the layout. Restore the layout's client size before scaling it. The Size
                    // property would mark the size for the next autoscale pass, so resize the window directly.
                    var layoutClientSize = Size - GetFrameSize(layoutDpi);
                    var windowFrameSize = GetFrameSize(windowDpi);
                    var windowSize = layoutClientSize + windowFrameSize;
                    NativeMethods.SetWindowPos(Handle, IntPtr.Zero, 0, 0, windowSize.Width, windowSize.Height,
                        NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE);
                    var clientSize = ScaleSize(layoutClientSize, (float)windowDpi / layoutDpi);
                    suggestedBounds = new Rectangle(Location, clientSize + windowFrameSize);
                    if (StartPosition == FormStartPosition.CenterScreen)
                    {
                        // WinForms centered the window with its size at the layout DPI.
                        var workingArea = Screen.FromHandle(Handle).WorkingArea;
                        suggestedBounds.X = Math.Max(workingArea.X, workingArea.X + (workingArea.Width - suggestedBounds.Width) / 2);
                        suggestedBounds.Y = Math.Max(workingArea.Y, workingArea.Y + (workingArea.Height - suggestedBounds.Height) / 2);
                    }
                }

                ScaleLocalFonts(this, windowDpi, layoutDpi);
                var suggestedRect = new NativeMethods.RECT(suggestedBounds);
                NativeMethods.SendMessage(Handle, NativeMethods.WM_DPICHANGED,
                    (IntPtr)((windowDpi << 16) | windowDpi), ref suggestedRect);
            }
            finally
            {
                replayingDpiChange = false;
            }
        }

        private Size GetFrameSize(int dpi)
        {
            var createParams = CreateParams;
            var frame = new NativeMethods.RECT();
            NativeMethods.AdjustWindowRectExForDpi(ref frame, createParams.Style, Menu?.MenuItems.Count > 0,
                createParams.ExStyle, (uint)dpi);
            return new Size(frame.Right - frame.Left, frame.Bottom - frame.Top);
        }

        // On a real move, WM_DPICHANGED_BEFOREPARENT rescales fonts set on child controls. Controls created
        // after the replay start at the window DPI, so the replay scales their fonts. A control whose handle
        // already exists waits in the parking window: WinForms reparents it into this form later and that
        // message scales its font from its DeviceDpi, so the replay only scales the remaining part.
        private static void ScaleLocalFonts(Control parent, int windowDpi, int layoutDpi)
        {
            foreach (Control child in parent.Controls)
            {
                var fontDpi = child.IsHandleCreated ? child.DeviceDpi : windowDpi;
                if (fontDpi != layoutDpi &&
                    TypeDescriptor.GetProperties(child)["Font"]?.ShouldSerializeValue(child) == true)
                {
                    var font = child.Font;
                    child.Font = new Font(font.FontFamily, font.Size * fontDpi / layoutDpi, font.Style, font.Unit,
                        font.GdiCharSet, font.GdiVerticalFont);
                }

                ScaleLocalFonts(child, windowDpi, layoutDpi);
            }
        }

        private static Size ScaleSize(Size size, float factor)
        {
            return size.IsEmpty
                ? size
                : new Size((int)Math.Round(size.Width * factor), (int)Math.Round(size.Height * factor));
        }

        private static void SynchronizeDpiAutoScaleDimensions(Control control, int dpi)
        {
            if (control is ContainerControl containerControl &&
                containerControl.AutoScaleMode == AutoScaleMode.Dpi)
            {
                containerControl.AutoScaleDimensions = new SizeF(dpi, dpi);
            }

            foreach (Control child in control.Controls)
            {
                SynchronizeDpiAutoScaleDimensions(child, dpi);
            }
        }
    }
}
