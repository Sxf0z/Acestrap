using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Acestrap.Enums;
using Acestrap.Utility;

namespace Acestrap.UI.Elements.ContextMenu
{
    /// <summary>
    /// Click-through overlay that captures Roblox, runs glossy refraction shaders, and displays the result.
    /// </summary>
    public partial class RealtimeShaderHostWindow : Window
    {
        private readonly GlossyRefractionPipeline _pipeline = new();
        private readonly DispatcherTimer _timer;
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private IntPtr _robloxHwnd = IntPtr.Zero;
        private RealtimeShaderMode _mode = RealtimeShaderMode.Off;
        private bool _running;
        private WriteableBitmap? _wb;

        public RealtimeShaderHostWindow()
        {
            InitializeComponent();
            SourceInitialized += (_, _) => MakeClickThrough();
            _timer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(33) // ~30 FPS overlay
            };
            _timer.Tick += Timer_Tick;
            Closed += (_, _) =>
            {
                _timer.Stop();
                _pipeline.Dispose();
            };
        }

        public void Start(RealtimeShaderMode mode)
        {
            _mode = mode;
            if (mode == RealtimeShaderMode.Off)
            {
                Stop();
                return;
            }

            _robloxHwnd = RobloxWindowFinder.FindRobloxMainWindow();
            if (_robloxHwnd == IntPtr.Zero)
            {
                App.Logger.WriteLine("RealtimeShaderHost", "Roblox window not found");
                Visibility = Visibility.Hidden;
                return;
            }

            _running = true;
            Show();
            _timer.Start();
            App.Logger.WriteLine("RealtimeShaderHost", $"Started mode {mode}");
        }

        public void Stop()
        {
            _running = false;
            _mode = RealtimeShaderMode.Off;
            _timer.Stop();
            Visibility = Visibility.Hidden;
            OutputImage.Source = null;
            _wb = null;
        }

        public void SetMode(RealtimeShaderMode mode)
        {
            if (mode == RealtimeShaderMode.Off)
                Stop();
            else
                Start(mode);
        }

        private void Timer_Tick(object? sender, EventArgs e)
        {
            if (!_running || _mode == RealtimeShaderMode.Off)
                return;

            try
            {
                if (_robloxHwnd == IntPtr.Zero || !IsWindow(_robloxHwnd))
                {
                    _robloxHwnd = RobloxWindowFinder.FindRobloxMainWindow();
                    if (_robloxHwnd == IntPtr.Zero)
                    {
                        Visibility = Visibility.Hidden;
                        return;
                    }
                }

                if (!RobloxWindowFinder.TryGetBounds(_robloxHwnd, out var rc) || rc.Width < 64 || rc.Height < 64)
                {
                    Visibility = Visibility.Hidden;
                    return;
                }

                // Position overlay exactly over Roblox
                Left = rc.Left;
                Top = rc.Top;
                Width = rc.Width;
                Height = rc.Height;
                Visibility = Visibility.Visible;

                using var capture = WindowCapture.Capture(_robloxHwnd, maxWidth: 1280);
                if (capture is null)
                    return;

                float t = (float)_clock.Elapsed.TotalSeconds;
                using var processed = _pipeline.Process(capture, _mode, t);
                if (processed is null)
                    return;

                Present(processed);
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("RealtimeShaderHost::Tick", ex);
            }
        }

        private void Present(Bitmap bmp)
        {
            var rect = new Int32Rect(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(
                new System.Drawing.Rectangle(0, 0, bmp.Width, bmp.Height),
                System.Drawing.Imaging.ImageLockMode.ReadOnly,
                System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            try
            {
                if (_wb is null || _wb.PixelWidth != bmp.Width || _wb.PixelHeight != bmp.Height)
                {
                    _wb = new WriteableBitmap(bmp.Width, bmp.Height, 96, 96, PixelFormats.Bgra32, null);
                    OutputImage.Source = _wb;
                }

                _wb.Lock();
                int size = data.Stride * bmp.Height;
                unsafe
                {
                    Buffer.MemoryCopy((void*)data.Scan0, (void*)_wb.BackBuffer, size, size);
                }
                _wb.AddDirtyRect(rect);
                _wb.Unlock();
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private void MakeClickThrough()
        {
            var helper = new WindowInteropHelper(this);
            helper.EnsureHandle();
            IntPtr hwnd = helper.Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            ex |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE;
            SetWindowLong(hwnd, GWL_EXSTYLE, ex);
        }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hWnd, int nIndex);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);

        [DllImport("user32.dll")]
        private static extern bool IsWindow(IntPtr hWnd);
    }
}
