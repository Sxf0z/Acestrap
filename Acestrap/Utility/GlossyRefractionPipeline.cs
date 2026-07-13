using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using Acestrap.Enums;
using SkiaSharp;

namespace Acestrap.Utility
{
    /// <summary>
    /// Multi-pass post-process: refraction distortion, chromatic aberration, gloss/bloom.
    /// Runs outside Roblox (capture → process → overlay). Not a Hyperion inject.
    /// </summary>
    public sealed class GlossyRefractionPipeline : IDisposable
    {
        private readonly object _lock = new();
        private SKRuntimeEffect? _refractEffect;
        private bool _disposed;

        private const string RefractSksl = @"
uniform shader image;
uniform float2 resolution;
uniform float time;
uniform float strength;
uniform float chroma;
uniform float gloss;

half4 main(float2 coord) {
  float2 uv = coord / resolution;
  float n1 = sin(uv.y * 48.0 + time * 1.7) * cos(uv.x * 36.0 - time * 1.1);
  float n2 = sin(uv.x * 60.0 - time * 0.9) * cos(uv.y * 42.0 + time * 1.3);
  float2 n = float2(n1, n2);
  float2 distort = n * strength;

  float2 c = uv - 0.5;
  float edge = smoothstep(0.15, 0.72, length(c));
  distort *= (0.35 + edge * 1.4);

  float2 uvR = uv + distort * (1.0 + chroma);
  float2 uvG = uv + distort;
  float2 uvB = uv + distort * (1.0 - chroma);

  half3 col;
  col.r = image.eval(uvR * resolution).r;
  col.g = image.eval(uvG * resolution).g;
  col.b = image.eval(uvB * resolution).b;

  float lum = dot(col, half3(0.2126, 0.7152, 0.0722));
  float spec = pow(clamp(lum, 0.0, 1.0), 6.0) * gloss;
  col += half3(spec * 0.95, spec * 1.0, spec * 1.15);

  col = (col - 0.5) * (1.0 + gloss * 0.15) + 0.5;

  return half4(clamp(col, 0.0, 1.0), 1.0);
}
";

        public GlossyRefractionPipeline()
        {
            try
            {
                _refractEffect = SKRuntimeEffect.Create(RefractSksl, out string errors);
                if (_refractEffect is null)
                    App.Logger.WriteLine("GlossyRefractionPipeline", $"SkSL compile failed: {errors}");
                else
                    App.Logger.WriteLine("GlossyRefractionPipeline", "SkSL refraction shader compiled OK");
            }
            catch (Exception ex)
            {
                App.Logger.WriteException("GlossyRefractionPipeline::ctor", ex);
            }
        }

        public Bitmap? Process(Bitmap source, RealtimeShaderMode mode, float timeSeconds)
        {
            if (_disposed || source is null || mode == RealtimeShaderMode.Off)
                return null;

            lock (_lock)
            {
                try
                {
                    using var skSrc = ToSKBitmap(source);
                    using var img = SKImage.FromBitmap(skSrc);
                    using var shaderImg = img.ToShader(SKShaderTileMode.Clamp, SKShaderTileMode.Clamp);

                    GetParams(mode, out float strength, out float chroma, out float gloss, out float bloom);

                    SKImage refracted;
                    if (_refractEffect is not null)
                    {
                        var uniforms = new SKRuntimeEffectUniforms(_refractEffect)
                        {
                            ["resolution"] = new[] { (float)skSrc.Width, (float)skSrc.Height },
                            ["time"] = timeSeconds,
                            ["strength"] = strength,
                            ["chroma"] = chroma,
                            ["gloss"] = gloss
                        };
                        var children = new SKRuntimeEffectChildren(_refractEffect)
                        {
                            ["image"] = shaderImg
                        };
                        using var runtimeShader = _refractEffect.ToShader(false, uniforms, children);
                        using var paint = new SKPaint { Shader = runtimeShader, IsAntialias = true };
                        using var surface = SKSurface.Create(new SKImageInfo(skSrc.Width, skSrc.Height, SKColorType.Bgra8888, SKAlphaType.Premul));
                        surface.Canvas.Clear(SKColors.Black);
                        surface.Canvas.DrawRect(SKRect.Create(skSrc.Width, skSrc.Height), paint);
                        refracted = surface.Snapshot();
                    }
                    else
                    {
                        // Fallback CPU refraction if SkSL fails
                        refracted = FallbackRefract(skSrc, strength, chroma, gloss, timeSeconds);
                    }

                    using (refracted)
                    {
                        if (bloom > 0.01f)
                        {
                            using var bloomed = ApplyBloom(refracted, bloom);
                            return ToBitmap(bloomed);
                        }
                        return ToBitmap(refracted);
                    }
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GlossyRefractionPipeline::Process", ex);
                    return null;
                }
            }
        }

        private static SKImage FallbackRefract(SKBitmap skSrc, float strength, float chroma, float gloss, float time)
        {
            int w = skSrc.Width, h = skSrc.Height;
            using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;
            // Simple wavy draw as last resort
            using var paint = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.High };
            float amp = strength * w;
            for (int y = 0; y < h; y += 2)
            {
                float ox = (float)(Math.Sin(y * 0.08 + time * 2.0) * amp);
                canvas.DrawBitmap(skSrc, new SKRect(ox, y, ox + w, y + 2), new SKRect(0, y, w, y + 2), paint);
            }
            // Specular boost via color filter
            using var boost = new SKPaint
            {
                ColorFilter = SKColorFilter.CreateColorMatrix(new float[]
                {
                    1 + gloss * 0.1f, 0, 0, 0, gloss * 8,
                    0, 1 + gloss * 0.1f, 0, 0, gloss * 8,
                    0, 0, 1 + gloss * 0.15f, 0, gloss * 10,
                    0, 0, 0, 1, 0
                }),
                BlendMode = SKBlendMode.SrcATop
            };
            using var snap = surface.Snapshot();
            canvas.Clear();
            canvas.DrawImage(snap, 0, 0, boost);
            return surface.Snapshot();
        }

        private static void GetParams(RealtimeShaderMode mode, out float strength, out float chroma, out float gloss, out float bloom)
        {
            switch (mode)
            {
                case RealtimeShaderMode.GlossyRefraction:
                    strength = 0.018f; chroma = 0.35f; gloss = 1.35f; bloom = 0.45f; break;
                case RealtimeShaderMode.CrystalGlass:
                    strength = 0.028f; chroma = 0.55f; gloss = 1.1f; bloom = 0.35f; break;
                case RealtimeShaderMode.WetRainy:
                    strength = 0.022f; chroma = 0.25f; gloss = 0.9f; bloom = 0.55f; break;
                case RealtimeShaderMode.ChromeBloom:
                    strength = 0.010f; chroma = 0.15f; gloss = 1.7f; bloom = 0.75f; break;
                case RealtimeShaderMode.CinematicSsr:
                    strength = 0.014f; chroma = 0.20f; gloss = 1.25f; bloom = 0.50f; break;
                default:
                    strength = 0f; chroma = 0f; gloss = 0f; bloom = 0f; break;
            }
        }

        private static SKImage ApplyBloom(SKImage src, float intensity)
        {
            int w = src.Width, h = src.Height;
            using var surface = SKSurface.Create(new SKImageInfo(w, h, SKColorType.Bgra8888, SKAlphaType.Premul));
            var canvas = surface.Canvas;
            canvas.Clear();
            canvas.DrawImage(src, 0, 0);

            int bw = Math.Max(1, w / 3);
            int bh = Math.Max(1, h / 3);
            using var brightSurf = SKSurface.Create(new SKImageInfo(bw, bh, SKColorType.Bgra8888, SKAlphaType.Premul));
            brightSurf.Canvas.Clear();
            brightSurf.Canvas.Save();
            brightSurf.Canvas.Scale(bw / (float)w, bh / (float)h);
            using (var p = new SKPaint { IsAntialias = true, FilterQuality = SKFilterQuality.Low })
                brightSurf.Canvas.DrawImage(src, 0, 0, p);
            brightSurf.Canvas.Restore();

            using var brightImg = brightSurf.Snapshot();
            using var blurPaint = new SKPaint
            {
                IsAntialias = true,
                ImageFilter = SKImageFilter.CreateBlur(6f, 6f),
                Color = new SKColor(255, 255, 255, (byte)Math.Clamp((int)(intensity * 160), 0, 255)),
                BlendMode = SKBlendMode.Plus
            };
            canvas.Save();
            canvas.Scale(w / (float)bw, h / (float)bh);
            canvas.DrawImage(brightImg, 0, 0, blurPaint);
            canvas.Restore();

            using var sheen = new SKPaint
            {
                Shader = SKShader.CreateLinearGradient(
                    new SKPoint(0, 0),
                    new SKPoint(w, h * 0.4f),
                    new[] { new SKColor(255, 255, 255, (byte)Math.Clamp((int)(40 * intensity), 0, 255)), new SKColor(255, 255, 255, 0) },
                    null,
                    SKShaderTileMode.Clamp),
                BlendMode = SKBlendMode.SoftLight
            };
            canvas.DrawRect(0, 0, w, h, sheen);

            return surface.Snapshot();
        }

        private static SKBitmap ToSKBitmap(Bitmap bmp)
        {
            var info = new SKImageInfo(bmp.Width, bmp.Height, SKColorType.Bgra8888, SKAlphaType.Premul);
            var sk = new SKBitmap(info);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            try
            {
                for (int y = 0; y < bmp.Height; y++)
                {
                    IntPtr src = data.Scan0 + y * data.Stride;
                    IntPtr dst = sk.GetPixels() + y * sk.RowBytes;
                    int row = Math.Min(Math.Abs(data.Stride), sk.RowBytes);
                    unsafe
                    {
                        Buffer.MemoryCopy((void*)src, (void*)dst, row, row);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return sk;
        }

        private static Bitmap ToBitmap(SKImage image)
        {
            using var skBmp = SKBitmap.FromImage(image)
                ?? throw new InvalidOperationException("SKBitmap.FromImage failed");

            var bmp = new Bitmap(skBmp.Width, skBmp.Height, PixelFormat.Format32bppArgb);
            var data = bmp.LockBits(new Rectangle(0, 0, bmp.Width, bmp.Height), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            try
            {
                IntPtr src = skBmp.GetPixels();
                for (int y = 0; y < bmp.Height; y++)
                {
                    IntPtr s = src + y * skBmp.RowBytes;
                    IntPtr d = data.Scan0 + y * data.Stride;
                    int row = Math.Min(skBmp.RowBytes, Math.Abs(data.Stride));
                    unsafe
                    {
                        Buffer.MemoryCopy((void*)s, (void*)d, row, row);
                    }
                }
            }
            finally
            {
                bmp.UnlockBits(data);
            }
            return bmp;
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            _refractEffect?.Dispose();
            _refractEffect = null;
        }
    }
}
