using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;

namespace Acestrap.UI.Utility
{
    /// <summary>
    /// Minimal global hotkey helper (watcher process only). Does not inject into Roblox.
    /// </summary>
    public sealed class HotkeyManager : IDisposable
    {
        private const int WM_HOTKEY = 0x0312;
        private const uint MOD_NOREPEAT = 0x4000;
        public const int VkF4 = 0x73;

        private readonly Window _window;
        private readonly int _hotkeyId;
        private HwndSource? _source;
        private bool _registered;

        public event EventHandler? HotkeyPressed;

        public HotkeyManager(Window window, int hotkeyId = 0xACE5)
        {
            _window = window;
            _hotkeyId = hotkeyId;
        }

        public bool TryRegister(uint virtualKey = VkF4)
        {
            try
            {
                var helper = new WindowInteropHelper(_window);
                helper.EnsureHandle();
                _source = HwndSource.FromHwnd(helper.Handle);
                _source?.AddHook(WndProc);

                _registered = RegisterHotKey(helper.Handle, _hotkeyId, MOD_NOREPEAT, virtualKey);
                if (!_registered)
                    App.Logger.WriteLine("HotkeyManager", $"RegisterHotKey failed for VK=0x{virtualKey:X}");
                return _registered;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HotkeyManager::TryRegister", ex);
                return false;
            }
        }

        private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg == WM_HOTKEY && wParam.ToInt32() == _hotkeyId)
            {
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
                handled = true;
            }
            return IntPtr.Zero;
        }

        public void Dispose()
        {
            try
            {
                if (_registered)
                {
                    var helper = new WindowInteropHelper(_window);
                    if (helper.Handle != IntPtr.Zero)
                        UnregisterHotKey(helper.Handle, _hotkeyId);
                    _registered = false;
                }
                _source?.RemoveHook(WndProc);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("HotkeyManager::Dispose", ex);
            }
        }

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool UnregisterHotKey(IntPtr hWnd, int id);
    }
}
