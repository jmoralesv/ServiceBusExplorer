using System;
using System.ComponentModel;
using System.Windows.Forms;
using ServiceBusExplorer.UIHelpers;

namespace ServiceBusExplorer.Controls
{
    /// <summary>
    /// A ContextMenuStrip that uses the DPI of the monitor where it is shown.
    /// </summary>
    /// <remarks>
    /// Workaround for .NET Framework 4.8. A context menu is a top-level window but not a Form, so WinForms
    /// reads its DPI only when it creates the window handle, and ignores the WM_DPICHANGED message that
    /// Windows sends when the menu is later shown on a monitor with another DPI. The menu would keep the size
    /// it had on the monitor where it was first shown. Before the menu is shown, this class recreates the hidden
    /// window when the menu's DPI differs from the DPI of the monitor under the menu, and WinForms rescales the
    /// menu to that monitor's DPI. It reads the monitor's DPI because the menu's window can report the DPI of
    /// another monitor, both while it is hidden and while the window that shows it spans two monitors. It
    /// recreates the window before showing it because Windows adds the drop shadow when it shows a window, and a
    /// window recreated while the menu is visible is created already visible. .NET 10's
    /// ContextMenuStrip.SetVisibleCore instead recreates the handle after showing the menu, when the menu's DPI
    /// differs from the DPI its window reports, so check whether this class is still needed after a migration
    /// to .NET 10.
    /// </remarks>
    public class DpiAwareContextMenuStrip : ContextMenuStrip
    {
        public DpiAwareContextMenuStrip()
        {
        }

        public DpiAwareContextMenuStrip(IContainer container)
            : base(container)
        {
        }

        // A context menu computes its paddings for 96 DPI when it is constructed, and the designer sets its image
        // size in 96-DPI pixels. WinForms scales both only when the menu's DPI changes, so a menu created at
        // another DPI, on a computer whose only monitor is at 200% for example, had cramped rows and cut check
        // marks. Run the same rescaling for a menu that starts at that DPI.
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            if (DeviceDpi != DpiAwareHelper.LogicalDpi)
            {
                RescaleConstantsForDpi(DpiAwareHelper.LogicalDpi, DeviceDpi);
            }
        }

        protected override void SetVisibleCore(bool visible)
        {
            if (visible && !Visible && IsHandleCreated && DeviceDpi != DpiAwareHelper.GetMonitorDpi(Bounds))
            {
                RecreateHandle();
            }

            base.SetVisibleCore(visible);
        }
    }
}
