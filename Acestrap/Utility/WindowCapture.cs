using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Acestrap.Utility
{
    /// <summary>
    /// Captures a top-level window's pixels for external post-processing.
    /// </summary>
    public static class WindowCapture
    {
        private const uint PW_RENDERFULLCONTENT = 0x00000002;

        public static Bitmap? Capture(IntPtr hWnd, int maxWidth = 1600)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
                return null;

            if (!GetWindowRect(hWnd, out RECT rc))
                return null;

            int width = Math.Max(1, rc.Right - rc.Left);
            int height = Math.Max(1, rc.Bottom - rc.Top);

            // Downscale for performance while keeping aspect
            float scale = 1f;
            if (width > maxWidth)
                scale = maxWidth / (float)width;

            int cw = Math.Max(1, (int)(width * scale));
            int ch = Math.Max(1, (int)(height * scale));

            try
            {
                using var full = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(full))
                {
                    IntPtr hdc = g.GetHdc();
                    try
                    {
                        // Prefer PrintWindow with full content (DWM)
                        if (!PrintWindow(hWnd, hdc, PW_RENDERFULLCONTENT))
                        {
                            // Fallback: BitBlt from screen
                            IntPtr screen = GetDC(IntPtr.Zero);
                            try
                            {
                                BitBlt(hdc, 0, 0, width, height, screen, rc.Left, rc.Top, 0x00CC0020 /*SRCCOPY*/);
                            }
                            finally
                            {
                                ReleaseDC(IntPtr.Zero, screen);
                            }
                        }
                    }
                    finally
                    {
                        g.ReleaseHdc(hdc);
                    }
                }

                if (scale >= 0.999f)
                    return (Bitmap)full.Clone();

                var scaled = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Bilinear;
                    g.DrawImage(full, 0, 0, cw, ch);
                }
                return scaled;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("WindowCapture::Capture", ex);
                return null;
            }
        }

        [DllImport("user32.dll")]
        private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern IntPtr GetDC(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);

        [DllImport("gdi32.dll")]
        private static extern bool BitBlt(IntPtr hdcDest, int x, int y, int w, int h, IntPtr hdcSrc, int sx, int sy, int rop);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left, Top, Right, Bottom;
        }
    }
}
