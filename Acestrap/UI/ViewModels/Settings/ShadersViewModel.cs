using System.Windows;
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
        private ShaderPreset _selectedPreset = FullscreenColorShaders.Current;
        private string _statusText = "Choose a preset and click Apply now — your screen colors should change instantly.";
        private static ShaderOverlayWindow? _settingsOverlay;

        public string GpuName => string.IsNullOrWhiteSpace(_gpu.Name) ? "Unknown" : _gpu.Name;

        public string GpuVendorLabel => _gpu.Vendor switch
        {
            GpuVendor.Nvidia => "NVIDIA",
            GpuVendor.Amd => "AMD",
            GpuVendor.Intel => "Intel",
            _ => "Unknown"
        };

        public string DriverVersion => string.IsNullOrWhiteSpace(_gpu.DriverVersion) ? "—" : _gpu.DriverVersion;

        public string VendorGuidance => _gpu.Vendor switch
        {
            GpuVendor.Nvidia =>
                "NVIDIA detected. Live Acestrap filters work on any GPU. Optionally you can also use NVIDIA Overlay filters (Alt+Z) for extra effects — those also stay outside the Roblox process.",
            GpuVendor.Amd =>
                "AMD detected. Live Acestrap filters work here. AMD Adrenalin sharpening is an optional extra at the driver level.",
            GpuVendor.Intel =>
                "Intel detected. Live Acestrap filters work here. Arc Control display options are optional extras.",
            _ => "GPU vendor unclear; live filters still try to apply via Windows Magnification."
        };

        public string SafetySummary =>
            "Acestrap live shaders use the Windows Magnification color matrix (same family of tech as system color filters). " +
            "They do NOT inject into Roblox and do NOT rename RobloxPlayerBeta. " +
            "You should see a clear color change when you click Apply.";

        public IEnumerable<ShaderPreset> Presets => Enum.GetValues<ShaderPreset>();

        public ShaderPreset SelectedPreset
        {
            get => _selectedPreset;
            set
            {
                _selectedPreset = value;
                OnPropertyChanged(nameof(SelectedPreset));
            }
        }

        public string StatusText
        {
            get => _statusText;
            set
            {
                _statusText = value;
                OnPropertyChanged(nameof(StatusText));
            }
        }

        public bool EnableF4Overlay
        {
            get => App.Settings.Prop.EnableShaderOverlayHotkey;
            set
            {
                App.Settings.Prop.EnableShaderOverlayHotkey = value;
                OnPropertyChanged(nameof(EnableF4Overlay));
            }
        }

        public bool RestoreOnLaunch
        {
            get => App.Settings.Prop.RestoreShaderPresetOnLaunch;
            set
            {
                App.Settings.Prop.RestoreShaderPresetOnLaunch = value;
                OnPropertyChanged(nameof(RestoreOnLaunch));
            }
        }

        public ICommand ApplyPresetCommand => new RelayCommand(Apply);
        public ICommand ResetPresetCommand => new RelayCommand(Reset);
        public ICommand OpenOverlayCommand => new RelayCommand(OpenOverlay);

        private void Apply()
        {
            bool ok = FullscreenColorShaders.Apply(SelectedPreset);
            StatusText = ok
                ? (SelectedPreset == ShaderPreset.Off
                    ? "Off — normal colors restored."
                    : $"Applied {SelectedPreset}. Look at the desktop behind this window — it should look different.")
                : "Apply failed. Windows Magnification API could not set the effect.";

            if (ok)
            {
                App.Settings.Prop.ActiveShaderPreset = SelectedPreset.ToString();
                try { App.Settings.Save(); } catch { /* ignore */ }
            }
        }

        private void Reset()
        {
            SelectedPreset = ShaderPreset.Off;
            FullscreenColorShaders.Reset();
            StatusText = "Off — normal colors restored.";
            App.Settings.Prop.ActiveShaderPreset = nameof(ShaderPreset.Off);
            try { App.Settings.Save(); } catch { /* ignore */ }
            OnPropertyChanged(nameof(SelectedPreset));
        }

        private void OpenOverlay()
        {
            _settingsOverlay ??= new ShaderOverlayWindow();
            _settingsOverlay.Show();
            _settingsOverlay.Activate();
        }
    }
}
