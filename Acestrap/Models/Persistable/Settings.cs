using System.Collections.ObjectModel;

namespace Acestrap.Models.Persistable
{
    public class Settings
    {
        // acestrap configuration
        public BootstrapperStyle BootstrapperStyle { get; set; } = BootstrapperStyle.FluentDialog;
        public BootstrapperIcon BootstrapperIcon { get; set; } = BootstrapperIcon.IconAcestrap;
        public string BootstrapperTitle { get; set; } = App.ProjectName;
        public string BootstrapperIconCustomLocation { get; set; } = "";
        public Theme Theme { get; set; } = Theme.Default;
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool DeveloperMode { get; set; } = false;
        // Disabled until Acestrap has its own release host (see REBRAND_NOTES.md).
        public bool CheckForUpdates { get; set; } = false;
        public bool ConfirmLaunches { get; set; } = false;
        public string Locale { get; set; } = "nil";
        public bool UseFastFlagManager { get; set; } = true;
        public bool WPFSoftwareRender { get; set; } = false;
        // Do not send metrics to upstream Bloxstrap services.
        public bool EnableAnalytics { get; set; } = false;
        public bool BackgroundUpdatesEnabled { get; set; } = false;
        public bool DebugDisableVersionPackageCleanup { get; set; } = false;
        public string? SelectedCustomTheme { get; set; } = null;
        public WebEnvironment WebEnvironment { get; set; } = WebEnvironment.Production;

        // integration configuration
        public bool EnableActivityTracking { get; set; } = true;
        public bool UseDiscordRichPresence { get; set; } = true;
        public bool HideRPCButtons { get; set; } = true;
        public bool ShowAccountOnRichPresence { get; set; } = false;
        public bool ShowServerDetails { get; set; } = false;
        public ObservableCollection<CustomIntegration> CustomIntegrations { get; set; } = new();

        // mod preset configuration
        public bool UseDisableAppPatch { get; set; } = false;

        /// <summary>
        /// When true, the watcher process registers F4 for Acestrap's visual overlay
        /// (not ReShade injection into Roblox).
        /// </summary>
        public bool EnableShaderOverlayHotkey { get; set; } = true;

        /// <summary>Last applied live fullscreen color preset name.</summary>
        public string ActiveShaderPreset { get; set; } = "Off";

        /// <summary>Last realtime glossy shader mode.</summary>
        public string ActiveRealtimeShaderMode { get; set; } = "Off";

        /// <summary>Re-apply last realtime glossy shader when the Roblox watcher starts.</summary>
        public bool RestoreShaderPresetOnLaunch { get; set; } = true;
    }
}
