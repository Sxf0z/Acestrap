using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Acestrap.Utility
{
    /// <summary>
    /// Fast window capture for the shader pipeline. Prefers a single StretchBlt into the target size.
    /// </summary>
    public static class WindowCapture
    {
        private const uint PW_CLIENTONLY = 0x00000001;
        private const uint PW_RENDERFULLCONTENT = 0x00000002;
        private const int SRCCOPY = 0x00CC0020;
        private const int HALFTONE = 4;

        public static Bitmap? Capture(IntPtr hWnd, int maxWidth = 960, bool screenFallback = true)
        {
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
                return null;
            if (!GetWindowRect(hWnd, out RECT rc))
                return null;

            int width = Math.Max(1, rc.Right - rc.Left);
            int height = Math.Max(1, rc.Bottom - rc.Top);
            GetTargetSize(width, height, maxWidth, out int cw, out int ch);

            try
            {
                // Fast path: screen StretchBlt straight to scaled buffer
                if (screenFallback)
                {
                    var screen = CaptureScreenRect(rc.Left, rc.Top, width, height, maxWidth);
                    if (screen is not null && !IsMostlyBlack(screen))
                        return screen;
                    screen?.Dispose();
                }

                // PrintWindow at full size then scale (slower fallback)
                using var full = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                if (!TryPrintWindow(hWnd, full, PW_RENDERFULLCONTENT))
                    TryPrintWindow(hWnd, full, PW_CLIENTONLY | PW_RENDERFULLCONTENT);

                if (IsMostlyBlack(full))
                    return null;

                if (cw == width && ch == height)
                    return (Bitmap)full.Clone();

                var scaled = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.Low;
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

        /// <summary>
        /// StretchBlt screen rect directly into maxWidth buffer (one GPU/GDI scale — fast).
        /// </summary>
        public static Bitmap? CaptureScreenRect(int left, int top, int width, int height, int maxWidth = 960)
        {
            width = Math.Max(1, width);
            height = Math.Max(1, height);
            GetTargetSize(width, height, maxWidth, out int cw, out int ch);

            try
            {
                var bmp = new Bitmap(cw, ch, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    IntPtr hdcDst = g.GetHdc();
                    IntPtr hdcSrc = GetDC(IntPtr.Zero);
                    try
                    {
                        SetStretchBltMode(hdcDst, HALFTONE);
                        StretchBlt(hdcDst, 0, 0, cw, ch, hdcSrc, left, top, width, height, SRCCOPY);
                    }
                    finally
                    {
                        ReleaseDC(IntPtr.Zero, hdcSrc);
                        g.ReleaseHdc(hdcDst);
                    }
                }
                return bmp;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("WindowCapture::CaptureScreenRect", ex);
                return null;
            }
        }

        private static void GetTargetSize(int width, int height, int maxWidth, out int cw, out int ch)
        {
            // maxWidth <= 0 → native resolution (no downscale)
            if (maxWidth <= 0 || width <= maxWidth)
            {
                cw = width;
                ch = height;
                return;
            }
            float scale = maxWidth / (float)width;
            cw = Math.Max(1, maxWidth);
            ch = Math.Max(1, (int)(height * scale));
        }

        private static bool TryPrintWindow(IntPtr hWnd, Bitmap target, uint flags = PW_RENDERFULLCONTENT)
        {
            using var g = Graphics.FromImage(target);
            IntPtr hdc = g.GetHdc();
            try { return PrintWindow(hWnd, hdc, flags); }
            finally { g.ReleaseHdc(hdc); }
        }

        public static bool IsMostlyBlack(Bitmap bmp, float threshold = 0.04f)
        {
            try
            {
                int w = bmp.Width, h = bmp.Height;
                int stepX = Math.Max(1, w / 32);
                int stepY = Math.Max(1, h / 32);
                long sum = 0;
                int count = 0;
                var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                try
                {
                    unsafe
                    {
                        byte* basePtr = (byte*)data.Scan0;
                        for (int y = 0; y < h; y += stepY)
                        {
                            byte* row = basePtr + y * data.Stride;
                            for (int x = 0; x < w; x += stepX)
                            {
                                byte* p = row + x * 4;
                                sum += p[0] + p[1] + p[2];
                                count++;
                            }
                        }
                    }
                }
                finally { bmp.UnlockBits(data); }

                if (count == 0) return true;
                return sum / (double)(count * 3 * 255) < threshold;
            }
            catch { return false; }
        }

        [DllImport("user32.dll")] private static extern bool PrintWindow(IntPtr hwnd, IntPtr hdcBlt, uint nFlags);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern IntPtr GetDC(IntPtr hWnd);
        [DllImport("user32.dll")] private static extern int ReleaseDC(IntPtr hWnd, IntPtr hDC);
        [DllImport("gdi32.dll")] private static extern bool StretchBlt(IntPtr hdcDest, int xDest, int yDest, int wDest, int hDest, IntPtr hdcSrc, int xSrc, int ySrc, int wSrc, int hSrc, int rop);
        [DllImport("gdi32.dll")] private static extern int SetStretchBltMode(IntPtr hdc, int mode);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }
    }
}
