using System.Runtime.InteropServices;
using Acestrap.Enums;

namespace Acestrap.Utility
{
    /// <summary>
    /// Applies real, visible fullscreen post-processing using the Windows Magnification API
    /// (<c>MagSetFullscreenColorEffect</c>). This runs at the compositor level — not inside
    /// RobloxPlayerBeta — so it does not inject DLLs and is not a Hyperion bypass.
    /// Effects are immediately visible on the whole desktop (including Roblox).
    /// </summary>
    public static class FullscreenColorShaders
    {
        private static bool _initialized;
        private static ShaderPreset _current = ShaderPreset.Off;

        public static ShaderPreset Current => _current;
        public static bool IsActive => _initialized && _current != ShaderPreset.Off;

        public static bool EnsureInitialized()
        {
            if (_initialized)
                return true;

            try
            {
                if (!MagInitialize())
                {
                    App.Logger.WriteLine("FullscreenColorShaders", $"MagInitialize failed: {Marshal.GetLastWin32Error()}");
                    return false;
                }
                _initialized = true;
                return true;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("FullscreenColorShaders::EnsureInitialized", ex);
                return false;
            }
        }

        public static bool Apply(ShaderPreset preset)
        {
            if (!EnsureInitialized())
                return false;

            try
            {
                var effect = BuildEffect(preset);
                if (!MagSetFullscreenColorEffect(ref effect))
                {
                    App.Logger.WriteLine("FullscreenColorShaders", $"MagSetFullscreenColorEffect failed: {Marshal.GetLastWin32Error()}");
                    return false;
                }

                _current = preset;
                App.Logger.WriteLine("FullscreenColorShaders", $"Applied preset {preset}");
                return true;
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("FullscreenColorShaders::Apply", ex);
                return false;
            }
        }

        public static void Reset()
        {
            try
            {
                if (_initialized)
                {
                    var identity = BuildEffect(ShaderPreset.Off);
                    MagSetFullscreenColorEffect(ref identity);
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("FullscreenColorShaders::Reset", ex);
            }
            finally
            {
                _current = ShaderPreset.Off;
            }
        }

        public static void Shutdown()
        {
            try
            {
                Reset();
                if (_initialized)
                {
                    MagUninitialize();
                    _initialized = false;
                }
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("FullscreenColorShaders::Shutdown", ex);
                _initialized = false;
            }
        }

        private static float[] Identity() => new float[]
        {
            1, 0, 0, 0, 0,
            0, 1, 0, 0, 0,
            0, 0, 1, 0, 0,
            0, 0, 0, 1, 0,
            0, 0, 0, 0, 1
        };

        private static float[] Saturation(float s)
        {
            // Standard luminance-based saturation matrix
            float r = 0.2126f, g = 0.7152f, b = 0.0722f;
            float sr = (1 - s) * r;
            float sg = (1 - s) * g;
            float sb = (1 - s) * b;
            return new float[]
            {
                sr + s, sg,     sb,     0, 0,
                sr,     sg + s, sb,     0, 0,
                sr,     sg,     sb + s, 0, 0,
                0,      0,      0,      1, 0,
                0,      0,      0,      0, 1
            };
        }

        private static float[] Contrast(float c)
        {
            float t = (1 - c) / 2f;
            return new float[]
            {
                c, 0, 0, 0, t,
                0, c, 0, 0, t,
                0, 0, c, 0, t,
                0, 0, 0, 1, 0,
                0, 0, 0, 0, 1
            };
        }

        private static float[] Brightness(float amount)
        {
            return new float[]
            {
                1, 0, 0, 0, amount,
                0, 1, 0, 0, amount,
                0, 0, 1, 0, amount,
                0, 0, 0, 1, 0,
                0, 0, 0, 0, 1
            };
        }

        private static float[] Tint(float r, float g, float b)
        {
            return new float[]
            {
                r, 0, 0, 0, 0,
                0, g, 0, 0, 0,
                0, 0, b, 0, 0,
                0, 0, 0, 1, 0,
                0, 0, 0, 0, 1
            };
        }

        private static float[] Multiply(float[] a, float[] b)
        {
            // 5x5 matrix multiply (a * b)
            float[] r = new float[25];
            for (int row = 0; row < 5; row++)
            {
                for (int col = 0; col < 5; col++)
                {
                    float sum = 0;
                    for (int k = 0; k < 5; k++)
                        sum += a[row * 5 + k] * b[k * 5 + col];
                    r[row * 5 + col] = sum;
                }
            }
            return r;
        }

        // Native MAGCOLOREFFECT is float transform[5][5] — use fixed buffer for reliable marshaling.
        [StructLayout(LayoutKind.Sequential)]
        private unsafe struct MAGCOLOREFFECT
        {
            public fixed float transform[25];
        }

        private static unsafe MAGCOLOREFFECT BuildEffect(ShaderPreset preset)
        {
            float[] m = preset switch
            {
                ShaderPreset.Off => Identity(),
                ShaderPreset.Vibrant => Saturation(1.55f),
                ShaderPreset.Cinematic => Multiply(
                    Contrast(1.18f),
                    Multiply(Saturation(0.92f), Tint(0.96f, 0.98f, 1.06f))),
                ShaderPreset.Cool => Multiply(Saturation(1.15f), Tint(0.90f, 0.97f, 1.18f)),
                ShaderPreset.Warm => Multiply(Saturation(1.20f), Tint(1.18f, 1.02f, 0.88f)),
                ShaderPreset.HighContrast => Multiply(Contrast(1.45f), Saturation(1.10f)),
                ShaderPreset.SoftGlow => Multiply(Brightness(0.08f), Multiply(Contrast(0.95f), Saturation(1.08f))),
                ShaderPreset.Clarity => Multiply(Contrast(1.22f), Saturation(1.12f)),
                _ => Identity()
            };

            var effect = new MAGCOLOREFFECT();
            for (int i = 0; i < 25; i++)
                effect.transform[i] = m[i];
            return effect;
        }

        [DllImport("Magnification.dll", CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MagInitialize();

        [DllImport("Magnification.dll", CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MagUninitialize();

        [DllImport("Magnification.dll", CallingConvention = CallingConvention.StdCall)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool MagSetFullscreenColorEffect(ref MAGCOLOREFFECT pEffect);
    }
}
