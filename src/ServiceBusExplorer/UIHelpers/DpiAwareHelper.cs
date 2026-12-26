using System;
using System.ComponentModel;
using System.Drawing;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;

namespace ServiceBusExplorer.UIHelpers
{
    internal static class DpiAwareHelper
    {
        private static readonly int systemDpi = GetSystemDpi();
        private static readonly Size logicalCheckMarkSize = new Size(16, 16);
        private static readonly FieldInfo[] menuCheckMarkImageFields = new[] { "checkedImage", "indeterminateCheckedImage" }
            .Select(name => typeof(ToolStripMenuItem).GetField(name, BindingFlags.NonPublic | BindingFlags.Static))
            .Where(field => field != null)
            .ToArray();

        internal static int SystemDpi => systemDpi;

        internal static int GetCurrentDpi(Control control)
        {
            return control.IsHandleCreated ? (int)NativeMethods.GetDpiForWindow(control.Handle) : systemDpi;
        }

        internal static int ScaleToCurrentDpi(Control control, int logicalValue)
        {
            return (int)Math.Round(logicalValue * GetCurrentDpi(control) / 96.0);
        }

        internal static int ScaleBetweenDpi(int value, int sourceDpi, int targetDpi)
        {
            return sourceDpi > 0
                ? (int)Math.Round(value * (double)targetDpi / sourceDpi)
                : value;
        }

        internal static float ScaleFontSizeForCurrentDpi(Control control, float logicalSizeInPoints)
        {
            return logicalSizeInPoints * GetCurrentDpi(control) / systemDpi;
        }

        internal static void ScaleBitmapToCurrentDpi(Control control, ref Bitmap bitmap)
        {
            var factor = GetCurrentDpi(control) / 96.0;
            if (factor == 1.0)
            {
                return;
            }
            var scaled = new Bitmap(bitmap,
                (int)Math.Round(bitmap.Width * factor),
                (int)Math.Round(bitmap.Height * factor));
            bitmap.Dispose();
            bitmap = scaled;
        }

        /// <summary>
        /// Keeps the menu check marks of the control, its children and their context menus at the DPI of the
        /// dropdown that shows them.
        /// </summary>
        /// <remarks>
        /// Workaround for .NET Framework 4.8. ToolStripMenuItem caches its check mark images in private static
        /// fields: it creates them once, at the DPI of the first menu item that needs them (normally the system
        /// DPI), and never recreates them when a menu item's DPI changes. A dropdown on a monitor with another
        /// DPI sizes its rows from the cached image and draws the image unscaled, so on a lower-DPI monitor the
        /// rows are too tall and the check mark is cut off, and on a higher-DPI monitor the check mark is too
        /// small. Clearing the cache before a dropdown opens makes WinForms recreate the images at the
        /// dropdown's DPI. .NET 10 clears this cache itself whenever a menu item's DPI changes, so remove this
        /// workaround and its callers if the app is migrated to .NET 10.
        /// </remarks>
        internal static void AttachMenuCheckMarkScaling(Control control)
        {
            if (control is ToolStrip toolStrip)
            {
                AttachToToolStrip(toolStrip);
            }

            if (control.ContextMenuStrip != null)
            {
                AttachToToolStrip(control.ContextMenuStrip);
            }

            foreach (Control child in control.Controls)
            {
                AttachMenuCheckMarkScaling(child);
            }
        }

        private static void AttachToToolStrip(ToolStrip toolStrip)
        {
            if (toolStrip is ToolStripDropDown dropDown)
            {
                dropDown.Opening -= ScaleMenuCheckMarks;
                dropDown.Opening += ScaleMenuCheckMarks;
            }

            AttachToSubmenus(toolStrip);
        }

        private static void AttachToSubmenus(ToolStrip toolStrip)
        {
            foreach (var item in toolStrip.Items.OfType<ToolStripDropDownItem>().Where(item => item.HasDropDown))
            {
                AttachToToolStrip(item.DropDown);
            }
        }

        private static void ScaleMenuCheckMarks(object sender, CancelEventArgs e)
        {
            var dropDown = (ToolStripDropDown)sender;
            // Submenus can be added after the form is created.
            AttachToSubmenus(dropDown);
            var checkMarkSize = dropDown.LogicalToDeviceUnits(logicalCheckMarkSize);
            var cleared = false;
            foreach (var field in menuCheckMarkImageFields)
            {
                if (field.GetValue(null) is Image image && image.Size != checkMarkSize)
                {
                    field.SetValue(null, null);
                    image.Dispose();
                    cleared = true;
                }
            }

            if (cleared)
            {
                dropDown.PerformLayout();
            }
        }

        private static int GetSystemDpi()
        {
            using (var probe = new Control())
            {
                return probe.DeviceDpi;
            }
        }
    }
}
