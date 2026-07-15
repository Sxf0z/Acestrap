using System.Drawing;
using System.Runtime.InteropServices;
using System.Threading;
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
    /// Native-resolution overlay. Capture+process on worker; present on UI thread.
    /// Uses double-buffer swap without blocking worker on present.
    /// </summary>
    public partial class RealtimeShaderHostWindow : Window
    {
        private readonly GlossyRefractionPipeline _pipeline = new();
        private readonly System.Diagnostics.Stopwatch _clock = System.Diagnostics.Stopwatch.StartNew();
        private IntPtr _robloxHwnd = IntPtr.Zero;
        private volatile RealtimeShaderMode _mode = RealtimeShaderMode.Off;
        private volatile bool _running;
        private WriteableBitmap? _wb;

        private Thread? _worker;
        private CancellationTokenSource? _cts;
        private Bitmap? _pendingFrame;
        private readonly object _frameLock = new();
        private readonly DispatcherTimer _presentTimer;

        private int _okFrames;
        private int _failFrames;
        private long _lastMs;

        public RealtimeShaderHostWindow()
        {
            InitializeComponent();
            RenderOptions.SetBitmapScalingMode(this, BitmapScalingMode.NearestNeighbor);
            SourceInitialized += (_, _) => ConfigureWindowStyles();
            _presentTimer = new DispatcherTimer(DispatcherPriority.Render)
            {
                Interval = TimeSpan.FromMilliseconds(8)
            };
            _presentTimer.Tick += PresentTimer_Tick;
            Closed += (_, _) =>
            {
                StopWorker();
                _pipeline.Dispose();
                lock (_frameLock)
                {
                    _pendingFrame?.Dispose();
                    _pendingFrame = null;
                }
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
            _okFrames = 0;
            _failFrames = 0;
            Show();
            StartWorker();
            _presentTimer.Start();
            App.Logger.WriteLine("RealtimeShaderHost", $"Started {mode} (native capture, half-res SSR)");
        }

        public void Stop()
        {
            _running = false;
            _mode = RealtimeShaderMode.Off;
            StopWorker();
            _presentTimer.Stop();
            Visibility = Visibility.Hidden;
            OutputImage.Source = null;
            _wb = null;
            lock (_frameLock)
            {
                _pendingFrame?.Dispose();
                _pendingFrame = null;
            }
        }

        public void SetMode(RealtimeShaderMode mode)
        {
            if (mode == RealtimeShaderMode.Off)
                Stop();
            else if (_running && _worker is { IsAlive: true })
            {
                _mode = mode;
                App.Logger.WriteLine("RealtimeShaderHost", $"Mode → {mode}");
            }
            else
                Start(mode);
        }

        private void StartWorker()
        {
            StopWorker();
            _cts = new CancellationTokenSource();
            var token = _cts.Token;
            _worker = new Thread(() => WorkerLoop(token))
            {
                IsBackground = true,
                Name = "AcestrapShaderWorker",
                Priority = ThreadPriority.Highest
            };
            _worker.Start();
        }

        private void StopWorker()
        {
            try
            {
                _cts?.Cancel();
                _worker?.Join(800);
            }
            catch { /* ignore */ }
            _cts?.Dispose();
            _cts = null;
            _worker = null;
        }

        private void WorkerLoop(CancellationToken token)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();
            while (!token.IsCancellationRequested && _running && _mode != RealtimeShaderMode.Off)
            {
                long t0 = sw.ElapsedMilliseconds;
                try { Tick(); }
                catch (Exception ex) { App.Logger.WriteException("RealtimeShaderHost::Worker", ex); }

                _lastMs = sw.ElapsedMilliseconds - t0;
                // Run as fast as possible with a tiny yield so we don't melt one core at 100% spin
                if (_lastMs < 8)
                {
                    try { Thread.Sleep(1); } catch { /* ignore */ }
                }
            }
        }

        private void Tick()
        {
            if (_robloxHwnd == IntPtr.Zero || !IsWindow(_robloxHwnd))
            {
                _robloxHwnd = RobloxWindowFinder.FindRobloxMainWindow();
                if (_robloxHwnd == IntPtr.Zero)
                    return;
            }

            if (!RobloxWindowFinder.TryGetBounds(_robloxHwnd, out var rc) || rc.Width < 64 || rc.Height < 64)
                return;

            // Native resolution (no downscale)
            int maxW = Math.Max(rc.Width, 1);

            Bitmap? capture = WindowCapture.CaptureScreenRect(rc.Left, rc.Top, rc.Width, rc.Height, maxW);
            if (capture is null || WindowCapture.IsMostlyBlack(capture))
            {
                capture?.Dispose();
                capture = WindowCapture.Capture(_robloxHwnd, maxW, screenFallback: false);
            }

            if (capture is null || WindowCapture.IsMostlyBlack(capture))
            {
                capture?.Dispose();
                if (Interlocked.Increment(ref _failFrames) % 90 == 1)
                    App.Logger.WriteLine("RealtimeShaderHost", "Capture failed — use borderless windowed");
                return;
            }

            float t = (float)_clock.Elapsed.TotalSeconds;
            var mode = _mode;
            Bitmap? processed;
            try { processed = _pipeline.Process(capture, mode, t); }
            finally { capture.Dispose(); }

            if (processed is null)
                return;

            lock (_frameLock)
            {
                _pendingFrame?.Dispose();
                _pendingFrame = processed;
            }

            int n = Interlocked.Increment(ref _okFrames);
            if (n == 1 || n % 120 == 0)
                App.Logger.WriteLine("RealtimeShaderHost",
                    $"frame {processed.Width}x{processed.Height} process={_lastMs}ms mode={mode}");
        }

        private void PresentTimer_Tick(object? sender, EventArgs e)
        {
            if (!_running || _mode == RealtimeShaderMode.Off)
                return;

            try
            {
                if (_robloxHwnd == IntPtr.Zero || !IsWindow(_robloxHwnd))
                    _robloxHwnd = RobloxWindowFinder.FindRobloxMainWindow();

                if (_robloxHwnd != IntPtr.Zero && RobloxWindowFinder.TryGetBounds(_robloxHwnd, out var rc)
                    && rc.Width >= 64 && rc.Height >= 64)
                {
                    // Only move when changed enough to avoid layout thrash
                    if (Math.Abs(Left - rc.Left) > 0.5 || Math.Abs(Top - rc.Top) > 0.5
                        || Math.Abs(Width - rc.Width) > 0.5 || Math.Abs(Height - rc.Height) > 0.5)
                    {
                        Left = rc.Left;
                        Top = rc.Top;
                        Width = rc.Width;
                        Height = rc.Height;
                    }
                }

                Bitmap? frame;
                lock (_frameLock)
                {
                    frame = _pendingFrame;
                    _pendingFrame = null;
                }
                if (frame is null)
                    return;

                using (frame)
                {
                    Present(frame);
                    if (Visibility != Visibility.Visible)
                        Visibility = Visibility.Visible;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("RealtimeShaderHost::Present", ex);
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
                    RenderOptions.SetBitmapScalingMode(OutputImage, BitmapScalingMode.NearestNeighbor);
                }

                _wb.Lock();
                unsafe
                {
                    byte* src = (byte*)data.Scan0;
                    byte* dst = (byte*)_wb.BackBuffer;
                    if (data.Stride == _wb.BackBufferStride && data.Stride > 0)
                    {
                        long size = (long)_wb.BackBufferStride * bmp.Height;
                        Buffer.MemoryCopy(src, dst, size, size);
                    }
                    else
                    {
                        int row = Math.Min(Math.Abs(data.Stride), _wb.BackBufferStride);
                        for (int y = 0; y < bmp.Height; y++)
                            Buffer.MemoryCopy(src + y * data.Stride, dst + y * _wb.BackBufferStride, row, row);
                    }
                }
                _wb.AddDirtyRect(rect);
                _wb.Unlock();
            }
            finally
            {
                bmp.UnlockBits(data);
            }
        }

        private void ConfigureWindowStyles()
        {
            var helper = new WindowInteropHelper(this);
            helper.EnsureHandle();
            IntPtr hwnd = helper.Handle;
            int ex = GetWindowLong(hwnd, GWL_EXSTYLE);
            ex |= WS_EX_TRANSPARENT | WS_EX_LAYERED | WS_EX_TOOLWINDOW | WS_EX_NOACTIVATE | WS_EX_TOPMOST;
            SetWindowLong(hwnd, GWL_EXSTYLE, ex);
            SetWindowPos(hwnd, HWND_TOPMOST, 0, 0, 0, 0, SWP_NOMOVE | SWP_NOSIZE | SWP_NOACTIVATE);

            if (SetWindowDisplayAffinity(hwnd, WDA_EXCLUDEFROMCAPTURE))
                App.Logger.WriteLine("RealtimeShaderHost", "Overlay excluded from capture");
            else
                App.Logger.WriteLine("RealtimeShaderHost",
                    $"WDA_EXCLUDEFROMCAPTURE failed ({Marshal.GetLastWin32Error()})");
        }

        private const int GWL_EXSTYLE = -20;
        private const int WS_EX_TRANSPARENT = 0x00000020;
        private const int WS_EX_LAYERED = 0x00080000;
        private const int WS_EX_TOOLWINDOW = 0x00000080;
        private const int WS_EX_NOACTIVATE = 0x08000000;
        private const int WS_EX_TOPMOST = 0x00000008;
        private const uint WDA_EXCLUDEFROMCAPTURE = 0x00000011;
        private static readonly IntPtr HWND_TOPMOST = new(-1);
        private const uint SWP_NOMOVE = 0x0002;
        private const uint SWP_NOSIZE = 0x0001;
        private const uint SWP_NOACTIVATE = 0x0010;

        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr hWnd, int nIndex);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr hWnd, int nIndex, int dwNewLong);
        [DllImport("user32.dll")] private static extern bool IsWindow(IntPtr hWnd);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowDisplayAffinity(IntPtr hWnd, uint dwAffinity);
        [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    }
}
