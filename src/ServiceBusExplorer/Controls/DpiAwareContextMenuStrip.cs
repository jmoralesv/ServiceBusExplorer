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
    /// it had on the monitor where it was first shown. When the menu becomes visible with a DPI that differs
    /// from its window's DPI, this class recreates the handle, and WinForms rescales the menu to the window's
    /// DPI. The check runs after the menu is shown because a hidden menu's window can report the DPI of
    /// another monitor. .NET 10's ContextMenuStrip.SetVisibleCore does the same, so replace this class with
    /// ContextMenuStrip if the app is migrated to .NET 10.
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

        protected override void SetVisibleCore(bool visible)
        {
            base.SetVisibleCore(visible);
            if (visible && IsHandleCreated && DeviceDpi != DpiAwareHelper.GetCurrentDpi(this))
            {
                RecreateHandle();
            }
        }
    }
}
