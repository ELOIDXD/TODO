
using System;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace TODO
{
    internal static class WindowChromeTheme
    {
        private const int DWMWA_USE_IMMERSIVE_DARK_MODE = 20;
        private const int DWMWA_BORDER_COLOR = 34;
        private const int DWMWA_CAPTION_COLOR = 35;
        private const int DWMWA_TEXT_COLOR = 36;

        private const int DWMWA_COLOR_DEFAULT =
            unchecked((int)0xFFFFFFFF);

        [DllImport("dwmapi.dll", PreserveSig = true)]
        private static extern int DwmSetWindowAttribute(
            IntPtr hwnd,
            int attribute,
            ref int attributeValue,
            int attributeSize);

        public static void Apply(
            Form form,
            ThemePalette palette)
        {
            if (!OperatingSystem.IsWindows() ||
                form.IsDisposed ||
                !form.IsHandleCreated)
            {
                return;
            }

            bool isDark =
                ReferenceEquals(palette, ThemePalette.Dark);

            // Request dark or light title-bar mode.
            TrySetAttribute(
                form.Handle,
                DWMWA_USE_IMMERSIVE_DARK_MODE,
                isDark ? 1 : 0);

            // Custom caption colors require Windows 11 build 22000+.
            if (!OperatingSystem.IsWindowsVersionAtLeast(
                10, 0, 22000))
            {
                return;
            }

            if (isDark)
            {
                TrySetAttribute(
                    form.Handle,
                    DWMWA_CAPTION_COLOR,
                    ToColorRef(palette.WindowBackground));

                TrySetAttribute(
                    form.Handle,
                    DWMWA_TEXT_COLOR,
                    ToColorRef(palette.Text));

                TrySetAttribute(
                    form.Handle,
                    DWMWA_BORDER_COLOR,
                    ToColorRef(palette.Border));
            }
            else
            {
                // Restore Windows' default light title-bar colors.
                TrySetAttribute(
                    form.Handle,
                    DWMWA_CAPTION_COLOR,
                    DWMWA_COLOR_DEFAULT);

                TrySetAttribute(
                    form.Handle,
                    DWMWA_TEXT_COLOR,
                    DWMWA_COLOR_DEFAULT);

                TrySetAttribute(
                    form.Handle,
                    DWMWA_BORDER_COLOR,
                    DWMWA_COLOR_DEFAULT);
            }
        }

        private static int ToColorRef(Color color)
        {
            // Windows COLORREF uses 0x00BBGGRR.
            return color.R |
                   (color.G << 8) |
                   (color.B << 16);
        }

        private static void TrySetAttribute(
            IntPtr handle,
            int attribute,
            int value)
        {
            try
            {
                DwmSetWindowAttribute(
                    handle,
                    attribute,
                    ref value,
                    sizeof(int));
            }
            catch (DllNotFoundException)
            {
                // Keep the application functional without DWM.
            }
            catch (EntryPointNotFoundException)
            {
                // Unsupported Windows environment.
            }
        }
    }
}
