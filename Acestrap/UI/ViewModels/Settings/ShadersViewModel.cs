using System.Windows;
using System.Windows.Input;
using CommunityToolkit.Mvvm.Input;
using Acestrap.Enums;
using Acestrap.Utility;

namespace Acestrap.UI.ViewModels.Settings
{
    public class ShadersViewModel : NotifyPropertyChangedViewModel
    {
        private readonly GpuDetection.GpuInfo _gpu = GpuDetection.Detect();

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
                "NVIDIA (recommended path for live filters):\n" +
                "• Use the NVIDIA Overlay / Freestyle (driver post-processing). In-game filters often use Alt+Z then Filters / Alt+F3 — not F4.\n" +
                "• This runs in the NVIDIA driver stack, not by injecting into RobloxPlayerBeta.\n" +
                "• Classic “Bloxshade” renamed the Roblox exe to spoof games for Ansel; Roblox blocked that approach — Acestrap will not do it.",

            GpuVendor.Amd =>
                "AMD:\n" +
                "• Use AMD Software: Adrenalin Edition → Gaming → Graphics for Radeon Image Sharpening, Anti-Lag, etc.\n" +
                "• These are driver-level and do not inject into the Roblox process.\n" +
                "• ReShade-style F4 menus require process injection, which Hyperion blocks and Acestrap will not install.",

            GpuVendor.Intel =>
                "Intel:\n" +
                "• Use Intel Arc Control / Graphics Command Center for sharpening and display options.\n" +
                "• Live ReShade overlays generally need injection and are unreliable under Hyperion.\n" +
                "• Prefer Acestrap Visual Effects (Engine Settings) for client-config visuals.",

            _ =>
                "Could not identify your GPU vendor. Driver overlays (NVIDIA Freestyle / AMD Adrenalin / Intel Arc Control) are the safe live-filter options. Acestrap will not inject ReShade into Roblox."
        };

        public string SafetySummary =>
            "Acestrap does NOT inject ReShade/RoShade DLLs into Roblox and does NOT rename RobloxPlayerBeta " +
            "(Bloxshade-style spoof). Those approaches either break on Hyperion updates or look like client modification.\n\n" +
            "What we do provide:\n" +
            "• Safe Visual Effects via ClientAppSettings / FastFlags (Engine Settings tab)\n" +
            "• Optional F4 overlay while Roblox runs — toggles Acestrap settings for the next launch (not a live GPU inject)\n" +
            "• Vendor-specific guidance for driver filters that apply outside the Roblox process\n\n" +
            "No third-party tool can guarantee zero ban risk. Driver overlays are the least invasive; injectors are not supported here.";

        public bool EnableF4Overlay
        {
            get => App.Settings.Prop.EnableShaderOverlayHotkey;
            set
            {
                App.Settings.Prop.EnableShaderOverlayHotkey = value;
                OnPropertyChanged(nameof(EnableF4Overlay));
            }
        }

        public ICommand OpenEngineSettingsCommand => new RelayCommand(() =>
        {
            // Navigation is page-local; open guidance via message — user switches tab manually
            Frontend.ShowMessageBox(
                "Open the Engine Settings tab to adjust lighting, MSAA, textures, post-FX, and FPS unlock. Those use ClientAppSettings only.",
                MessageBoxImage.Information);
        });

        public ICommand OpenNvidiaGuideCommand => new RelayCommand(() =>
            Utilities.ShellExecute("https://www.nvidia.com/en-us/geforce/geforce-experience/games/"));

        public ICommand OpenAmdGuideCommand => new RelayCommand(() =>
            Utilities.ShellExecute("https://www.amd.com/en/products/software/adrenalin.html"));

        public ICommand OpenIntelGuideCommand => new RelayCommand(() =>
            Utilities.ShellExecute("https://www.intel.com/content/www/us/en/products/docs/arc-discrete-graphics/software/arc-control.html"));

        public Visibility NvidiaButtonVisibility => _gpu.Vendor == GpuVendor.Nvidia ? Visibility.Visible : Visibility.Collapsed;
        public Visibility AmdButtonVisibility => _gpu.Vendor == GpuVendor.Amd ? Visibility.Visible : Visibility.Collapsed;
        public Visibility IntelButtonVisibility => _gpu.Vendor == GpuVendor.Intel ? Visibility.Visible : Visibility.Collapsed;
    }
}
