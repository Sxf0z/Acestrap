using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Enums;
using Acestrap.UI.Elements.ContextMenu;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.Settings
{
    public class ShadersViewModel : NotifyPropertyChangedViewModel
    {
        private readonly GpuDetection.GpuInfo _gpu = GpuDetection.Detect();
        private RealtimeShaderMode _realtimeMode = RealtimeShaderService.CurrentMode;
        private ShaderPreset _colorPreset = FullscreenColorShaders.Current;
        private string _statusText = "Start Roblox, pick Glossy Refraction, then click Start.";
        private static ShaderOverlayWindow? _settingsOverlay;

        public string GpuName => string.IsNullOrWhiteSpace(_gpu.Name) ? "Unknown" : _gpu.Name;

        public string GpuVendorLabel => _gpu.Vendor switch
        {
            GpuVendor.Nvidia => "NVIDIA",
            GpuVendor.Amd => "AMD",
            GpuVendor.Intel => "Intel",
            _ => "Unknown"
        };

        public string SafetySummary =>
            "Glossy refraction is a realtime capture shader (refraction + chromatic + bloom) drawn over Roblox. " +
            "It does not inject DLLs into RobloxPlayerBeta. For true in-process ReShade, Hyperion often blocks it — we do not ship injectors.";

        public IEnumerable<RealtimeShaderMode> RealtimeModes => Enum.GetValues<RealtimeShaderMode>();
        public IEnumerable<ShaderPreset> ColorPresets => Enum.GetValues<ShaderPreset>();

        public RealtimeShaderMode SelectedRealtimeMode
        {
            get => _realtimeMode;
            set { _realtimeMode = value; OnPropertyChanged(nameof(SelectedRealtimeMode)); }
        }

        public ShaderPreset SelectedColorPreset
        {
            get => _colorPreset;
            set { _colorPreset = value; OnPropertyChanged(nameof(SelectedColorPreset)); }
        }

        public string StatusText
        {
            get => _statusText;
            set { _statusText = value; OnPropertyChanged(nameof(StatusText)); }
        }

        public bool EnableF4Overlay
        {
            get => App.Settings.Prop.EnableShaderOverlayHotkey;
            set { App.Settings.Prop.EnableShaderOverlayHotkey = value; OnPropertyChanged(nameof(EnableF4Overlay)); }
        }

        public bool RestoreOnLaunch
        {
            get => App.Settings.Prop.RestoreShaderPresetOnLaunch;
            set { App.Settings.Prop.RestoreShaderPresetOnLaunch = value; OnPropertyChanged(nameof(RestoreOnLaunch)); }
        }

        public ICommand StartRealtimeCommand => new RelayCommand(StartRealtime);
        public ICommand StopRealtimeCommand => new RelayCommand(StopRealtime);
        public ICommand ApplyColorCommand => new RelayCommand(ApplyColor);
        public ICommand ResetColorCommand => new RelayCommand(ResetColor);
        public ICommand OpenOverlayCommand => new RelayCommand(OpenOverlay);

        private void StartRealtime()
        {
            if (SelectedRealtimeMode == RealtimeShaderMode.Off)
                SelectedRealtimeMode = RealtimeShaderMode.GlossyRefraction;

            var hwnd = RobloxWindowFinder.FindRobloxMainWindow();
            if (hwnd == IntPtr.Zero)
            {
                StatusText = "Roblox window not found. Launch Roblox with Acestrap first, then Start.";
                return;
            }

            RealtimeShaderService.SetMode(SelectedRealtimeMode);
            App.Settings.Prop.ActiveRealtimeShaderMode = SelectedRealtimeMode.ToString();
            try { App.Settings.Save(); } catch { /* ignore */ }

            StatusText = $"Running {SelectedRealtimeMode}. You should see glass/refraction/bloom on the Roblox window. Click Stop to disable.";
        }

        private void StopRealtime()
        {
            RealtimeShaderService.Stop();
            SelectedRealtimeMode = RealtimeShaderMode.Off;
            App.Settings.Prop.ActiveRealtimeShaderMode = nameof(RealtimeShaderMode.Off);
            try { App.Settings.Save(); } catch { /* ignore */ }
            StatusText = "Realtime glossy shaders stopped.";
            OnPropertyChanged(nameof(SelectedRealtimeMode));
        }

        private void ApplyColor()
        {
            RealtimeShaderService.Stop();
            bool ok = FullscreenColorShaders.Apply(SelectedColorPreset);
            StatusText = ok
                ? $"Color filter {SelectedColorPreset} applied (whole desktop)."
                : "Color filter failed.";
            App.Settings.Prop.ActiveShaderPreset = SelectedColorPreset.ToString();
            try { App.Settings.Save(); } catch { /* ignore */ }
        }

        private void ResetColor()
        {
            FullscreenColorShaders.Reset();
            SelectedColorPreset = ShaderPreset.Off;
            StatusText = "Color filter cleared.";
            OnPropertyChanged(nameof(SelectedColorPreset));
        }

        private void OpenOverlay()
        {
            _settingsOverlay ??= new ShaderOverlayWindow();
            _settingsOverlay.Show();
            _settingsOverlay.Activate();
        }
    }
}
