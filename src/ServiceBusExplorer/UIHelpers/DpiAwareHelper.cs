using System;
using System.Drawing;
using System.Windows.Forms;

namespace ServiceBusExplorer.UIHelpers
{
    internal static class DpiAwareHelper
    {
        private static readonly int systemDpi = GetSystemDpi();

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

        private static int GetSystemDpi()
        {
            using (var probe = new Control())
            {
                return probe.DeviceDpi;
            }
        }
    }
}
