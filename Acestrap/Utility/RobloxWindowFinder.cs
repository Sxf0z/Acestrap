using System.Runtime.InteropServices;
using System.Text;

namespace Acestrap.Utility
{
    public static class RobloxWindowFinder
    {
        public static IntPtr FindRobloxMainWindow()
        {
            IntPtr found = IntPtr.Zero;

            EnumWindows((hWnd, _) =>
            {
                if (!IsWindowVisible(hWnd))
                    return true;

                GetWindowThreadProcessId(hWnd, out uint pid);
                if (pid == 0)
                    return true;

                try
                {
                    using var proc = Process.GetProcessById((int)pid);
                    string name = proc.ProcessName;
                    if (!name.Equals("RobloxPlayerBeta", StringComparison.OrdinalIgnoreCase)
                        && !name.Equals("Roblox", StringComparison.OrdinalIgnoreCase))
                        return true;
                }
                catch
                {
                    return true;
                }

                // Prefer the large client window (not tool windows)
                if (!GetWindowRect(hWnd, out RECT rc))
                    return true;

                int w = rc.Right - rc.Left;
                int h = rc.Bottom - rc.Top;
                if (w < 200 || h < 200)
                    return true;

                var sb = new StringBuilder(256);
                GetClassName(hWnd, sb, sb.Capacity);
                // Roblox uses WINDOWSCLIENT class among others
                found = hWnd;
                return false; // stop on first good match
            }, IntPtr.Zero);

            return found;
        }

        public static bool TryGetBounds(IntPtr hWnd, out RECT rect)
        {
            rect = default;
            if (hWnd == IntPtr.Zero || !IsWindow(hWnd))
                return false;
            return GetWindowRect(hWnd, out rect);
        }

        public delegate bool EnumWindowsProc(IntPtr hWnd, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool EnumWindows(EnumWindowsProc lpEnumFunc, IntPtr lParam);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint lpdwProcessId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern int GetClassName(IntPtr hWnd, StringBuilder lpClassName, int nMaxCount);

        [DllImport("user32.dll")]
        private static extern bool GetWindowRect(IntPtr hWnd, out RECT lpRect);

        [StructLayout(LayoutKind.Sequential)]
        public struct RECT
        {
            public int Left, Top, Right, Bottom;
            public int Width => Right - Left;
            public int Height => Bottom - Top;
        }
    }
}
