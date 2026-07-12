using System.Windows;
using System.Windows.Input;

using CommunityToolkit.Mvvm.Input;

using Acestrap.Enums.FlagPresets;

namespace Acestrap.UI.ViewModels.Settings
{
    public class FastFlagsViewModel : NotifyPropertyChangedViewModel
    {
        private Dictionary<string, object>? _preResetFlags;

        public event EventHandler? RequestPageReloadEvent;
        
        public event EventHandler? OpenFlagEditorEvent;

        private void OpenFastFlagEditor() => OpenFlagEditorEvent?.Invoke(this, EventArgs.Empty);

        public ICommand OpenFastFlagEditorCommand => new RelayCommand(OpenFastFlagEditor);

        // Always available — users can import JSON even when Studio isn't installed.
        // Roblox may ignore non-allowlisted flags; the editor shows an allowlist notice.
        public Visibility CanShowFastFlagEditor => Visibility.Visible;

        public bool UseFastFlagManager
        {
            get => App.Settings.Prop.UseFastFlagManager;
            set => App.Settings.Prop.UseFastFlagManager = value;
        }

        // --- One-click profiles (most-requested Fishstrap-style feature) ---

        public IEnumerable<FlagProfile> FlagProfiles => Enum.GetValues<FlagProfile>();

        private FlagProfile _selectedFlagProfile = FlagProfile.Default;

        public FlagProfile SelectedFlagProfile
        {
            get => _selectedFlagProfile;
            set
            {
                if (_selectedFlagProfile == value)
                    return;

                _selectedFlagProfile = value;
                App.FastFlags.ApplyFlagProfile(value);
                // Refresh bound controls to match applied flags
                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            }
        }

        public IEnumerable<TargetFpsMode> TargetFpsModes => Enum.GetValues<TargetFpsMode>();

        public TargetFpsMode SelectedTargetFpsMode
        {
            get
            {
                string? v = App.FastFlags.GetPreset("Rendering.TargetFps");
                return v switch
                {
                    null or "" => TargetFpsMode.Automatic,
                    "60" => TargetFpsMode.Fps60,
                    "120" => TargetFpsMode.Fps120,
                    "144" => TargetFpsMode.Fps144,
                    "240" => TargetFpsMode.Fps240,
                    "360" => TargetFpsMode.Fps360,
                    "9999" or "10000" or "0" => TargetFpsMode.Unlimited,
                    _ => TargetFpsMode.Automatic
                };
            }
            set
            {
                string? fps = value switch
                {
                    TargetFpsMode.Automatic => null,
                    TargetFpsMode.Fps60 => "60",
                    TargetFpsMode.Fps120 => "120",
                    TargetFpsMode.Fps144 => "144",
                    TargetFpsMode.Fps240 => "240",
                    TargetFpsMode.Fps360 => "360",
                    TargetFpsMode.Unlimited => "9999",
                    _ => null
                };
                App.FastFlags.SetPreset("Rendering.TargetFps", fps);
            }
        }

        public IReadOnlyDictionary<MSAAMode, string?> MSAALevels => FastFlagManager.MSAAModes;

        public MSAAMode SelectedMSAALevel
        {
            get => MSAALevels.FirstOrDefault(x => x.Value == App.FastFlags.GetPreset("Rendering.MSAA")).Key;
            set => App.FastFlags.SetPreset("Rendering.MSAA", MSAALevels[value]);
        }

        public bool FixDisplayScaling
        {
            get => App.FastFlags.GetPreset("Rendering.DisableScaling") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisableScaling", value ? "True" : null);
        }

        public IReadOnlyDictionary<TextureQuality, string?> TextureQualities => FastFlagManager.TextureQualityLevels;

        public TextureQuality SelectedTextureQuality
        {
            get => TextureQualities.Where(x => x.Value == App.FastFlags.GetPreset("Rendering.TextureQuality.Level")).FirstOrDefault().Key;
            set
            {
                if (value == TextureQuality.Default)
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality", null);
                }
                else
                {
                    App.FastFlags.SetPreset("Rendering.TextureQuality.OverrideEnabled", "True");
                    App.FastFlags.SetPreset("Rendering.TextureQuality.Level", TextureQualities[value]);
                }
            }
        }

        // --- Visual Effects panel (low-risk FFlag / ClientAppSettings front-end) ---

        public LightingMode SelectedLightingMode
        {
            get
            {
                if (App.FastFlags.GetPreset("Rendering.Lighting.Voxel") == "True")
                    return LightingMode.Voxel;
                if (App.FastFlags.GetPreset("Rendering.Lighting.ShadowMap") == "True")
                    return LightingMode.ShadowMap;
                if (App.FastFlags.GetPreset("Rendering.Lighting.Future") == "True")
                    return LightingMode.Future;
                return LightingMode.Default;
            }
            set
            {
                // Clear all lighting force flags, then set the chosen one.
                App.FastFlags.SetPreset("Rendering.Lighting.Voxel", null);
                App.FastFlags.SetPreset("Rendering.Lighting.ShadowMap", null);
                App.FastFlags.SetPreset("Rendering.Lighting.Future", null);

                switch (value)
                {
                    case LightingMode.Voxel:
                        App.FastFlags.SetPreset("Rendering.Lighting.Voxel", "True");
                        break;
                    case LightingMode.ShadowMap:
                        App.FastFlags.SetPreset("Rendering.Lighting.ShadowMap", "True");
                        break;
                    case LightingMode.Future:
                        App.FastFlags.SetPreset("Rendering.Lighting.Future", "True");
                        break;
                }
            }
        }

        public IEnumerable<LightingMode> LightingModes => Enum.GetValues<LightingMode>();

        public RenderingMode SelectedRenderingMode
        {
            get
            {
                if (App.FastFlags.GetPreset("Rendering.Mode.Direct3D11") == "True")
                    return RenderingMode.Direct3D11;
                if (App.FastFlags.GetPreset("Rendering.Mode.Vulkan") == "True")
                    return RenderingMode.Vulkan;
                if (App.FastFlags.GetPreset("Rendering.Mode.OpenGL") == "True")
                    return RenderingMode.OpenGL;
                return RenderingMode.Default;
            }
            set
            {
                App.FastFlags.SetPreset("Rendering.Mode.Direct3D11", null);
                App.FastFlags.SetPreset("Rendering.Mode.Vulkan", null);
                App.FastFlags.SetPreset("Rendering.Mode.OpenGL", null);

                switch (value)
                {
                    case RenderingMode.Direct3D11:
                        App.FastFlags.SetPreset("Rendering.Mode.Direct3D11", "True");
                        break;
                    case RenderingMode.Vulkan:
                        App.FastFlags.SetPreset("Rendering.Mode.Vulkan", "True");
                        break;
                    case RenderingMode.OpenGL:
                        App.FastFlags.SetPreset("Rendering.Mode.OpenGL", "True");
                        break;
                }
            }
        }

        public IEnumerable<RenderingMode> RenderingModes => Enum.GetValues<RenderingMode>();

        public bool DisablePostFx
        {
            get => App.FastFlags.GetPreset("Rendering.DisablePostFx") == "True";
            set => App.FastFlags.SetPreset("Rendering.DisablePostFx", value ? "True" : null);
        }

        public string FrmQualityText
        {
            get => App.FastFlags.GetPreset("Rendering.FrmQuality") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    App.FastFlags.SetPreset("Rendering.FrmQuality", null);
                    return;
                }

                if (int.TryParse(value, out int level) && level >= 1 && level <= 21)
                    App.FastFlags.SetPreset("Rendering.FrmQuality", level.ToString());
            }
        }

        public string TargetFpsText
        {
            get => App.FastFlags.GetPreset("Rendering.TargetFps") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    App.FastFlags.SetPreset("Rendering.TargetFps", null);
                    return;
                }

                if (int.TryParse(value, out int fps) && fps >= 0 && fps <= 1000)
                    App.FastFlags.SetPreset("Rendering.TargetFps", fps.ToString());
            }
        }

        public string ShadowIntensityText
        {
            get => App.FastFlags.GetPreset("Rendering.ShadowIntensity") ?? "";
            set
            {
                if (string.IsNullOrWhiteSpace(value))
                {
                    App.FastFlags.SetPreset("Rendering.ShadowIntensity", null);
                    return;
                }

                if (int.TryParse(value, out int intensity) && intensity >= 0 && intensity <= 100)
                    App.FastFlags.SetPreset("Rendering.ShadowIntensity", intensity.ToString());
            }
        }

        public bool ResetConfiguration
        {
            get => _preResetFlags is not null;

            set
            {
                if (value)
                {
                    _preResetFlags = new(App.FastFlags.Prop);
                    App.FastFlags.Prop.Clear();
                }
                else
                {
                    App.FastFlags.Prop = _preResetFlags!;
                    _preResetFlags = null;
                }

                RequestPageReloadEvent?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
