using Acestrap.Enums.FlagPresets;

namespace Acestrap
{
    public class FastFlagManager : JsonManager<Dictionary<string, object>>
    {
        private Dictionary<string, object> OriginalProp = new();

        public override string ClassName => nameof(FastFlagManager);

        public override string LOG_IDENT_CLASS => ClassName;

        public override string FileName => "ClientAppSettings.json";

        public override string FileLocation => Path.Combine(Paths.Modifications, "ClientSettings", FileName);

        public bool Changed => !OriginalProp.SequenceEqual(Prop);

        public static IReadOnlyDictionary<string, string> PresetFlags = new Dictionary<string, string>
        {
            { "Rendering.ManualFullscreen", "FFlagHandleAltEnterFullscreenManually" },
            { "Rendering.DisableScaling", "DFFlagDisableDPIScale" },
            { "Rendering.MSAA", "FIntDebugForceMSAASamples" },

            { "Rendering.TextureQuality.OverrideEnabled", "DFFlagTextureQualityOverrideEnabled" },
            { "Rendering.TextureQuality.Level", "DFIntTextureQualityOverride" },

            // Visual Effects panel (low-risk ClientAppSettings / FFlag surface)
            { "Rendering.FrmQuality", "DFIntDebugFRMQualityLevelOverride" },
            { "Rendering.TargetFps", "DFIntTaskSchedulerTargetFps" },
            { "Rendering.DisablePostFx", "FFlagDisablePostFx" },
            { "Rendering.ShadowIntensity", "FIntRenderShadowIntensity" },

            // Lighting technology (mutually exclusive force flags — cleared when Automatic)
            { "Rendering.Lighting.Voxel", "DFFlagDebugRenderForceTechnologyVoxel" },
            { "Rendering.Lighting.ShadowMap", "FFlagDebugForceFutureIsBrightPhase2" },
            { "Rendering.Lighting.Future", "FFlagDebugForceFutureIsBrightPhase3" },

            // Graphics API preference (mutually exclusive)
            { "Rendering.Mode.Direct3D11", "FFlagDebugGraphicsPreferD3D11" },
            { "Rendering.Mode.Vulkan", "FFlagDebugGraphicsPreferVulkan" },
            { "Rendering.Mode.OpenGL", "FFlagDebugGraphicsPreferOpenGL" },
        };

        public static IReadOnlyDictionary<MSAAMode, string?> MSAAModes => new Dictionary<MSAAMode, string?>
        {
            { MSAAMode.Default, null },
            { MSAAMode.x1, "1" },
            { MSAAMode.x2, "2" },
            { MSAAMode.x4, "4" }
        };

        public static IReadOnlyDictionary<TextureQuality, string?> TextureQualityLevels => new Dictionary<TextureQuality, string?>
        {
            { TextureQuality.Default, null },
            { TextureQuality.Level0, "0" },
            { TextureQuality.Level1, "1" },
            { TextureQuality.Level2, "2" },
            { TextureQuality.Level3, "3" },
        };

        /// <summary>
        /// Human-readable descriptions for common preset flags (shown in Visual Effects / editor hints).
        /// </summary>
        public static IReadOnlyDictionary<string, string> FlagDescriptions { get; } = new Dictionary<string, string>
        {
            { "FFlagHandleAltEnterFullscreenManually", "Controls Alt+Enter exclusive fullscreen handling." },
            { "DFFlagDisableDPIScale", "Disables DPI scaling so Roblox renders at native resolution." },
            { "FIntDebugForceMSAASamples", "Forces MSAA sample count (1/2/4)." },
            { "DFFlagTextureQualityOverrideEnabled", "Enables texture quality override." },
            { "DFIntTextureQualityOverride", "Texture quality level when override is enabled (0–3)." },
            { "DFIntDebugFRMQualityLevelOverride", "Overrides FRM (graphics quality) level (1–21 typical)." },
            { "DFIntTaskSchedulerTargetFps", "Soft FPS target for the client task scheduler." },
            { "FFlagDisablePostFx", "Disables post-processing effects when True." },
            { "FIntRenderShadowIntensity", "Shadow intensity multiplier (0 disables)." },
            { "DFFlagDebugRenderForceTechnologyVoxel", "Force Voxel lighting technology." },
            { "FFlagDebugForceFutureIsBrightPhase2", "Force ShadowMap-style lighting phase." },
            { "FFlagDebugForceFutureIsBrightPhase3", "Force Future lighting technology." },
            { "FFlagDebugGraphicsPreferD3D11", "Prefer Direct3D 11 renderer." },
            { "FFlagDebugGraphicsPreferVulkan", "Prefer Vulkan renderer." },
            { "FFlagDebugGraphicsPreferOpenGL", "Prefer OpenGL renderer." },
        };

        // all fflags are stored as strings
        // to delete a flag, set the value as null
        public void SetValue(string key, object? value)
        {
            const string LOG_IDENT = "FastFlagManager::SetValue";

            if (value is null)
            {
                if (Prop.ContainsKey(key))
                    App.Logger.WriteLine(LOG_IDENT, $"Deletion of '{key}' is pending");

                Prop.Remove(key);
            }
            else
            {
                if (Prop.ContainsKey(key))
                {
                    if (key == Prop[key].ToString())
                        return;

                    App.Logger.WriteLine(LOG_IDENT, $"Changing of '{key}' from '{Prop[key]}' to '{value}' is pending");
                }
                else
                {
                    App.Logger.WriteLine(LOG_IDENT, $"Setting of '{key}' to '{value}' is pending");
                }

                Prop[key] = value.ToString()!;
            }
        }

        // this returns null if the fflag doesn't exist
        public string? GetValue(string key)
        {
            // check if we have an updated change for it pushed first
            if (Prop.TryGetValue(key, out object? value) && value is not null)
                return value.ToString();

            return null;
        }

        public void SetPreset(string prefix, object? value)
        {
            foreach (var pair in PresetFlags.Where(x => x.Key.StartsWith(prefix)))
                SetValue(pair.Value, value);
        }

        public void SetPresetEnum(string prefix, string target, object? value)
        {
            foreach (var pair in PresetFlags.Where(x => x.Key.StartsWith(prefix)))
            {
                if (pair.Key.StartsWith($"{prefix}.{target}"))
                    SetValue(pair.Value, value);
                else
                    SetValue(pair.Value, null);
            }
        }

        public string? GetPreset(string name)
        {
            if (!PresetFlags.ContainsKey(name))
            {
                App.Logger.WriteLine("FastFlagManager::GetPreset", $"Could not find preset {name}");
                Debug.Assert(false, $"Could not find preset {name}");
                return null;
            }

            return GetValue(PresetFlags[name]);
        }

        public T GetPresetEnum<T>(IReadOnlyDictionary<T, string> mapping, string prefix, string value) where T : Enum
        {
            foreach (var pair in mapping)
            {
                if (pair.Value == "None")
                    continue;

                if (GetPreset($"{prefix}.{pair.Value}") == value)
                    return pair.Key;
            }

            return mapping.First().Key;
        }

        public override void Save()
        {
            // convert all flag values to strings before saving

            foreach (var pair in Prop)
                Prop[pair.Key] = pair.Value.ToString()!;

            base.Save();

            // clone the dictionary
            OriginalProp = new(Prop);
        }

        public override bool Load(bool alertFailure = true)
        {
            bool result = base.Load(alertFailure);

            // clone the dictionary
            OriginalProp = new(Prop);

            if (GetPreset("Rendering.ManualFullscreen") != "False")
                SetPreset("Rendering.ManualFullscreen", "False");

            return result;
        }

        /// <summary>
        /// Applies a community-style FastFlag profile. Clears prior preset keys first so
        /// profiles don't stack. Roblox may ignore flags outside its allowlist.
        /// </summary>
        public void ApplyFlagProfile(FlagProfile profile)
        {
            // Clear all known preset-managed flags (keep unrelated user custom flags).
            foreach (var flagName in PresetFlags.Values.Distinct())
            {
                if (flagName == "FFlagHandleAltEnterFullscreenManually")
                    continue; // always forced False on load
                SetValue(flagName, null);
            }

            SetPreset("Rendering.ManualFullscreen", "False");

            switch (profile)
            {
                case FlagProfile.Default:
                    break;

                case FlagProfile.Performance:
                    // Max frames / minimal effects — top user request
                    SetValue(PresetFlags["Rendering.TargetFps"], "240");
                    SetValue(PresetFlags["Rendering.FrmQuality"], "1");
                    SetValue(PresetFlags["Rendering.MSAA"], "1");
                    SetValue(PresetFlags["Rendering.TextureQuality.OverrideEnabled"], "True");
                    SetValue(PresetFlags["Rendering.TextureQuality.Level"], "0");
                    SetValue(PresetFlags["Rendering.DisablePostFx"], "True");
                    SetValue(PresetFlags["Rendering.ShadowIntensity"], "0");
                    SetValue(PresetFlags["Rendering.Lighting.Voxel"], "True");
                    SetValue(PresetFlags["Rendering.DisableScaling"], "True");
                    break;

                case FlagProfile.Balanced:
                    SetValue(PresetFlags["Rendering.TargetFps"], "120");
                    SetValue(PresetFlags["Rendering.FrmQuality"], "8");
                    SetValue(PresetFlags["Rendering.MSAA"], "2");
                    SetValue(PresetFlags["Rendering.TextureQuality.OverrideEnabled"], "True");
                    SetValue(PresetFlags["Rendering.TextureQuality.Level"], "2");
                    SetValue(PresetFlags["Rendering.DisablePostFx"], null);
                    SetValue(PresetFlags["Rendering.ShadowIntensity"], "50");
                    SetValue(PresetFlags["Rendering.DisableScaling"], "True");
                    break;

                case FlagProfile.Quality:
                    SetValue(PresetFlags["Rendering.TargetFps"], "60");
                    SetValue(PresetFlags["Rendering.FrmQuality"], "21");
                    SetValue(PresetFlags["Rendering.MSAA"], "4");
                    SetValue(PresetFlags["Rendering.TextureQuality.OverrideEnabled"], "True");
                    SetValue(PresetFlags["Rendering.TextureQuality.Level"], "3");
                    SetValue(PresetFlags["Rendering.DisablePostFx"], null);
                    SetValue(PresetFlags["Rendering.ShadowIntensity"], null);
                    SetValue(PresetFlags["Rendering.Lighting.Future"], "True");
                    SetValue(PresetFlags["Rendering.DisableScaling"], "True");
                    break;
            }
        }
    }
}
