using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.CompilerServices;
using Acestrap.Enums;

namespace Acestrap.Utility
{
    /// <summary>
    /// Native-res capture look with half-res reflection/bloom (game-style deferred SSR).
    /// Base stays sharp at full resolution; glossy SSR is strong and stable at ~4× less cost.
    /// </summary>
    public sealed class GlossyRefractionPipeline : IDisposable
    {
        private readonly object _lock = new();
        private bool _disposed;
        private bool _loggedOnce;

        private byte[]? _src;      // full res BGRA
        private byte[]? _dst;      // full res out
        private byte[]? _half;     // half res copy for SSR
        private byte[]? _refl;     // half res reflection RGB
        private byte[]? _bloom;    // quarter bloom
        private int _w, _h, _hw, _hh, _bw, _bh;

        public GlossyRefractionPipeline()
        {
            App.Logger.WriteLine("GlossyRefractionPipeline", "Hybrid native/half-res SSR engine ready");
        }

        public Bitmap? Process(Bitmap source, RealtimeShaderMode mode, float timeSeconds)
        {
            if (_disposed || source is null || mode == RealtimeShaderMode.Off)
                return null;

            lock (_lock)
            {
                try
                {
                    int w = source.Width, h = source.Height;
                    Ensure(w, h);
                    GetParams(mode, out var p);

                    var data = source.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                    try { CopyIn(data, _src!, w, h); }
                    finally { source.UnlockBits(data); }

                    unsafe
                    {
                        fixed (byte* src = _src)
                        fixed (byte* dst = _dst)
                        fixed (byte* half = _half)
                        fixed (byte* refl = _refl)
                        fixed (byte* bloom = _bloom)
                        {
                            // 1) Half-res source for cheap SSR
                            Downsample2x(src, half, w, h, _hw, _hh);

                            // 2) Build reflection buffer at half res (strong, simple, visible)
                            BuildReflectionHalf(half, refl, _hw, _hh, p);

                            // 3) Tiny bloom from half
                            BuildBloom(half, bloom, _hw, _hh, _bw, _bh, p.BloomThresh, p.Bloom);

                            // 4) Full-res composite: sharp base + upsampled refl + bloom + mild grade
                            CompositeFull(src, dst, refl, bloom, w, h, _hw, _hh, _bw, _bh, p, timeSeconds);
                        }
                    }

                    var result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                    var outData = result.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                    try { CopyOut(_dst!, outData, w, h); }
                    finally { result.UnlockBits(outData); }

                    if (!_loggedOnce)
                    {
                        _loggedOnce = true;
                        App.Logger.WriteLine("GlossyRefractionPipeline",
                            $"First frame {w}x{h} (half SSR {_hw}x{_hh}) mode={mode}");
                    }
                    return result;
                }
                catch (Exception ex)
                {
                    App.Logger.WriteException("GlossyRefractionPipeline::Process", ex);
                    return null;
                }
            }
        }

        private struct Params
        {
            public float Ssr;
            public float FloorBoost;
            public float SurfaceBias;
            public float Bloom;
            public float BloomThresh;
            public float Gloss;
            public float Ao;
            public float Contrast;
            public float Saturation;
            public float Vignette;
            public float Sharpen;
            public float Crush;
            public float Warp;
            public float EdgeCa; // crystal only, tiny
        }

        private static void GetParams(RealtimeShaderMode mode, out Params p)
        {
            // Ssr values are intentionally strong so glossy is obviously visible
            p = mode switch
            {
                RealtimeShaderMode.GlossyRefraction => new Params
                {
                    Ssr = 0.75f, FloorBoost = 1.4f, SurfaceBias = 1.2f,
                    Bloom = 0.4f, BloomThresh = 0.65f, Gloss = 0.9f, Ao = 0.18f,
                    Contrast = 1.05f, Saturation = 1.05f, Vignette = 0.1f,
                    Sharpen = 0.4f, Crush = 0.02f, Warp = 0f, EdgeCa = 0f
                },
                RealtimeShaderMode.CrystalGlass => new Params
                {
                    Ssr = 0.45f, FloorBoost = 0.8f, SurfaceBias = 0.9f,
                    Bloom = 0.25f, BloomThresh = 0.62f, Gloss = 0.7f, Ao = 0.1f,
                    Contrast = 1.04f, Saturation = 1.08f, Vignette = 0.08f,
                    Sharpen = 0.3f, Crush = 0f, Warp = 0.9f, EdgeCa = 0.7f
                },
                RealtimeShaderMode.WetRainy => new Params
                {
                    Ssr = 0.85f, FloorBoost = 1.6f, SurfaceBias = 1.25f,
                    Bloom = 0.35f, BloomThresh = 0.6f, Gloss = 0.85f, Ao = 0.32f,
                    Contrast = 1.08f, Saturation = 0.92f, Vignette = 0.18f,
                    Sharpen = 0.28f, Crush = 0.08f, Warp = 0.5f, EdgeCa = 0f
                },
                RealtimeShaderMode.ChromeBloom => new Params
                {
                    Ssr = 0.35f, FloorBoost = 0.6f, SurfaceBias = 0.85f,
                    Bloom = 0.9f, BloomThresh = 0.5f, Gloss = 1.2f, Ao = 0.08f,
                    Contrast = 1.06f, Saturation = 1.02f, Vignette = 0.08f,
                    Sharpen = 0.35f, Crush = 0f, Warp = 0f, EdgeCa = 0f
                },
                RealtimeShaderMode.CinematicSsr => new Params
                {
                    Ssr = 0.6f, FloorBoost = 1.1f, SurfaceBias = 1.0f,
                    Bloom = 0.3f, BloomThresh = 0.64f, Gloss = 0.75f, Ao = 0.28f,
                    Contrast = 1.1f, Saturation = 0.9f, Vignette = 0.36f,
                    Sharpen = 0.32f, Crush = 0.05f, Warp = 0f, EdgeCa = 0f
                },
                RealtimeShaderMode.SoftRaytrace => new Params
                {
                    Ssr = 0.9f, FloorBoost = 1.3f, SurfaceBias = 1.3f,
                    Bloom = 0.45f, BloomThresh = 0.58f, Gloss = 1.0f, Ao = 0.22f,
                    Contrast = 1.05f, Saturation = 1.04f, Vignette = 0.12f,
                    Sharpen = 0.38f, Crush = 0.02f, Warp = 0f, EdgeCa = 0f
                },
                RealtimeShaderMode.DeepShadows => new Params
                {
                    Ssr = 0.15f, FloorBoost = 0.35f, SurfaceBias = 0.5f,
                    Bloom = 0.1f, BloomThresh = 0.75f, Gloss = 0.3f, Ao = 0.75f,
                    Contrast = 1.14f, Saturation = 0.98f, Vignette = 0.25f,
                    Sharpen = 0.45f, Crush = 0.2f, Warp = 0f, EdgeCa = 0f
                },
                _ => new Params()
            };
        }

        private void Ensure(int w, int h)
        {
            _w = w; _h = h;
            _hw = Math.Max(1, w / 2);
            _hh = Math.Max(1, h / 2);
            _bw = Math.Max(1, _hw / 4);
            _bh = Math.Max(1, _hh / 4);

            int full = w * h * 4;
            int half = _hw * _hh * 4;
            int b = _bw * _bh * 4;

            if (_src is null || _src.Length < full) { _src = new byte[full]; _dst = new byte[full]; }
            if (_half is null || _half.Length < half) { _half = new byte[half]; _refl = new byte[half]; }
            if (_bloom is null || _bloom.Length < b) _bloom = new byte[b];
        }

        private static unsafe void CopyIn(BitmapData data, byte[] buf, int w, int h)
        {
            fixed (byte* d = buf)
            {
                byte* s = (byte*)data.Scan0;
                int ss = data.Stride, ds = w * 4;
                for (int y = 0; y < h; y++)
                    Buffer.MemoryCopy(s + y * ss, d + y * ds, ds, ds);
            }
        }

        private static unsafe void CopyOut(byte[] buf, BitmapData data, int w, int h)
        {
            fixed (byte* s = buf)
            {
                byte* d = (byte*)data.Scan0;
                int ss = w * 4;
                int row = Math.Min(Math.Abs(data.Stride), ss);
                for (int y = 0; y < h; y++)
                    Buffer.MemoryCopy(s + y * ss, d + y * data.Stride, row, row);
            }
        }

        private static unsafe void Downsample2x(byte* src, byte* half, int w, int h, int hw, int hh)
        {
            Parallel.For(0, hh, y =>
            {
                int sy = Math.Min(h - 1, y * 2);
                int sy2 = Math.Min(h - 1, sy + 1);
                for (int x = 0; x < hw; x++)
                {
                    int sx = Math.Min(w - 1, x * 2);
                    int sx2 = Math.Min(w - 1, sx + 1);
                    byte* a = src + (sy * w + sx) * 4;
                    byte* b = src + (sy * w + sx2) * 4;
                    byte* c = src + (sy2 * w + sx) * 4;
                    byte* d = src + (sy2 * w + sx2) * 4;
                    byte* o = half + (y * hw + x) * 4;
                    o[0] = (byte)((a[0] + b[0] + c[0] + d[0]) >> 2);
                    o[1] = (byte)((a[1] + b[1] + c[1] + d[1]) >> 2);
                    o[2] = (byte)((a[2] + b[2] + c[2] + d[2]) >> 2);
                    o[3] = 255;
                }
            });
        }

        /// <summary>
        /// Half-res reflection: strong floor mirror + upward env march on smooth/bright pixels.
        /// Written as premultiplied-style RGB in 0..255 with strength baked into channels via alpha in A.
        /// </summary>
        private static unsafe void BuildReflectionHalf(byte* half, byte* refl, int hw, int hh, Params p)
        {
            if (p.Ssr < 0.05f)
            {
                // zero
                Parallel.For(0, hh, y =>
                {
                    for (int x = 0; x < hw; x++)
                    {
                        byte* o = refl + (y * hw + x) * 4;
                        o[0] = o[1] = o[2] = 0; o[3] = 0;
                    }
                });
                return;
            }

            float invH = 1f / Math.Max(1, hh - 1);
            int steps = 5;
            float stepY = Math.Max(1.2f, hh * 0.02f);

            Parallel.For(0, hh, y =>
            {
                float uvY = y * invH;
                // Floor mask: bottom 70% ramps up hard — makes glossy floors pop
                float floor = Math.Clamp((uvY - 0.28f) / 0.55f, 0f, 1f);
                floor = floor * floor * (3f - 2f * floor); // smoothstep

                for (int x = 0; x < hw; x++)
                {
                    byte* c = half + (y * hw + x) * 4;
                    float b = c[0] * (1f / 255f), g = c[1] * (1f / 255f), r = c[2] * (1f / 255f);
                    float lum = 0.0722f * b + 0.7152f * g + 0.2126f * r;

                    // Edge / smoothness at half res
                    float lL = LumAt(half, hw, hh, x - 2, y);
                    float lR = LumAt(half, hw, hh, x + 2, y);
                    float lU = LumAt(half, hw, hh, x, y - 2);
                    float lD = LumAt(half, hw, hh, x, y + 2);
                    float edge = MathF.Abs(lR - lL) + MathF.Abs(lD - lU);
                    float smooth = Math.Clamp(1f - edge * 4.5f, 0f, 1f);
                    float bright = Math.Clamp((lum - 0.18f) * 2.4f, 0f, 1f);

                    // Surface that should look glossy
                    float surface = Math.Clamp(smooth * (0.25f + bright * 0.95f) * p.SurfaceBias, 0f, 1f);
                    float amount = p.Ssr * surface * (0.35f + floor * 0.9f * p.FloorBoost);
                    amount = Math.Clamp(amount, 0f, 0.92f);

                    byte* o = refl + (y * hw + x) * 4;
                    if (amount < 0.04f)
                    {
                        o[0] = o[1] = o[2] = 0; o[3] = 0;
                        continue;
                    }

                    // --- Floor mirror (most visible glossy cue) ---
                    int my = hh - 1 - y;
                    // Bias mirror slightly so it reads as wet ground
                    my = Math.Clamp(my + (int)((0.5f - uvY) * hh * 0.05f), 0, hh - 1);
                    byte* m = half + (my * hw + Math.Clamp(x, 0, hw - 1)) * 4;
                    float mr = m[2] * (1f / 255f), mg = m[1] * (1f / 255f), mb = m[0] * (1f / 255f);

                    // --- Upward environment march (sky/walls into surface) ---
                    float er = 0, eg = 0, eb = 0, ew = 0;
                    for (int i = 1; i <= steps; i++)
                    {
                        float t = i / (float)steps;
                        int sy = Math.Clamp(y - (int)(i * stepY), 0, hh - 1);
                        // slight lateral from gradient
                        int sx = Math.Clamp(x + (int)((lR - lL) * 12f * i), 0, hw - 1);
                        byte* s = half + (sy * hw + sx) * 4;
                        float wt = (1f - t);
                        wt *= wt;
                        eb += s[0] * (1f / 255f) * wt;
                        eg += s[1] * (1f / 255f) * wt;
                        er += s[2] * (1f / 255f) * wt;
                        ew += wt;
                    }
                    if (ew > 1e-4f) { er /= ew; eg /= ew; eb /= ew; }

                    // Combine mirror + env; floors prefer mirror
                    float mirrorW = Math.Clamp(0.35f + floor * 0.55f, 0.3f, 0.9f);
                    float rr = mr * mirrorW + er * (1f - mirrorW);
                    float rg = mg * mirrorW + eg * (1f - mirrorW);
                    float rb = mb * mirrorW + eb * (1f - mirrorW);

                    // Slight darken so reflection sits "in" the surface
                    rr *= 0.92f; rg *= 0.92f; rb *= 0.95f;

                    o[0] = (byte)(Math.Clamp(rb, 0f, 1f) * 255f);
                    o[1] = (byte)(Math.Clamp(rg, 0f, 1f) * 255f);
                    o[2] = (byte)(Math.Clamp(rr, 0f, 1f) * 255f);
                    o[3] = (byte)(Math.Clamp(amount, 0f, 1f) * 255f); // strength
                }
            });
        }

        private static unsafe void BuildBloom(byte* half, byte* bloom, int hw, int hh, int bw, int bh, float thresh, float strength)
        {
            if (strength < 0.05f)
            {
                for (int i = 0; i < bw * bh * 4; i++) bloom[i] = 0;
                return;
            }

            for (int y = 0; y < bh; y++)
            {
                int sy = Math.Min(hh - 1, y * hh / bh);
                for (int x = 0; x < bw; x++)
                {
                    int sx = Math.Min(hw - 1, x * hw / bw);
                    byte* p = half + (sy * hw + sx) * 4;
                    float b = p[0] / 255f, g = p[1] / 255f, r = p[2] / 255f;
                    float lum = 0.0722f * b + 0.7152f * g + 0.2126f * r;
                    float m = Math.Max(0f, lum - thresh) / Math.Max(0.001f, 1f - thresh);
                    m = Math.Clamp(m * 1.5f, 0f, 1f) * strength;
                    byte* d = bloom + (y * bw + x) * 4;
                    d[0] = (byte)(b * m * 255f);
                    d[1] = (byte)(g * m * 255f);
                    d[2] = (byte)(r * m * 255f);
                    d[3] = 255;
                }
            }
            // cheap blur
            BoxBlur(bloom, bw, bh, 2);
        }

        private static unsafe void BoxBlur(byte* buf, int w, int h, int radius)
        {
            byte[] tmp = new byte[w * h * 4];
            fixed (byte* t = tmp)
            {
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int rs = 0, gs = 0, bs = 0, c = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int xx = Math.Clamp(x + k, 0, w - 1);
                        byte* p = buf + (y * w + xx) * 4;
                        bs += p[0]; gs += p[1]; rs += p[2]; c++;
                    }
                    byte* d = t + (y * w + x) * 4;
                    d[0] = (byte)(bs / c); d[1] = (byte)(gs / c); d[2] = (byte)(rs / c); d[3] = 255;
                }
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int rs = 0, gs = 0, bs = 0, c = 0;
                    for (int k = -radius; k <= radius; k++)
                    {
                        int yy = Math.Clamp(y + k, 0, h - 1);
                        byte* p = t + (yy * w + x) * 4;
                        bs += p[0]; gs += p[1]; rs += p[2]; c++;
                    }
                    byte* d = buf + (y * w + x) * 4;
                    d[0] = (byte)(bs / c); d[1] = (byte)(gs / c); d[2] = (byte)(rs / c); d[3] = 255;
                }
            }
        }

        private static unsafe void CompositeFull(
            byte* src, byte* dst, byte* refl, byte* bloom,
            int w, int h, int hw, int hh, int bw, int bh,
            Params p, float time)
        {
            float invW = 1f / Math.Max(1, w - 1);
            float invH = 1f / Math.Max(1, h - 1);

            Parallel.For(0, h, y =>
            {
                float uvY = y * invH;
                float warp = p.Warp > 0.01f
                    ? (float)Math.Sin(time * 2f + y * 0.06f) * p.Warp
                    : 0f;

                for (int x = 0; x < w; x++)
                {
                    float uvX = x * invW;
                    int sx = x;
                    if (warp != 0f)
                        sx = Math.Clamp(x + (int)(warp * MathF.Sin(uvX * 12f + time)), 0, w - 1);

                    byte* s = src + (y * w + sx) * 4;
                    float b = s[0] / 255f, g = s[1] / 255f, r = s[2] / 255f;
                    float r0 = r, g0 = g, b0 = b;
                    float lum = 0.2126f * r + 0.7152f * g + 0.0722f * b;

                    // Bilinear sample reflection from half-res (smooth, not glitchy)
                    float hxf = (x + 0.5f) * hw / w - 0.5f;
                    float hyf = (y + 0.5f) * hh / h - 0.5f;
                    SampleBgraBilinear(refl, hw, hh, hxf, hyf, out float rb, out float rg, out float rr, out float ra);
                    // ra is amount 0..1
                    if (ra > 0.02f)
                    {
                        // Soft-light-ish: keep base color, blend reflection in
                        float mix = ra;
                        // Extra pop on bright base (wet highlight regions)
                        mix = Math.Clamp(mix * (0.85f + lum * 0.4f), 0f, 0.88f);
                        r = r * (1f - mix) + rr * mix;
                        g = g * (1f - mix) + rg * mix;
                        b = b * (1f - mix) + rb * mix;
                    }

                    // Specular (neutral white)
                    if (p.Gloss > 0.01f)
                    {
                        float spec = MathF.Pow(Math.Clamp(lum, 0f, 1f), 7f) * p.Gloss * 0.3f;
                        r = Math.Clamp(r + spec, 0f, 1f);
                        g = Math.Clamp(g + spec, 0f, 1f);
                        b = Math.Clamp(b + spec, 0f, 1f);
                    }

                    // Light AO
                    if (p.Ao > 0.01f)
                    {
                        float lL = LumByte(src, w, h, x - 3, y);
                        float lR = LumByte(src, w, h, x + 3, y);
                        float lU = LumByte(src, w, h, x, y - 3);
                        float lD = LumByte(src, w, h, x, y + 3);
                        float lN = (lL + lR + lU + lD) * 0.25f;
                        float cavity = Math.Clamp((lN - lum) * 3f, 0f, 1f);
                        float amb = 1f - cavity * p.Ao * 0.65f;
                        amb *= 1f - Math.Clamp((0.2f - lum) * p.Crush * 2f, 0f, p.Crush);
                        r *= amb; g *= amb; b *= amb;
                    }

                    // Bloom upsample
                    if (p.Bloom > 0.05f)
                    {
                        float bxf = (x + 0.5f) * bw / w - 0.5f;
                        float byf = (y + 0.5f) * bh / h - 0.5f;
                        SampleBgraBilinear(bloom, bw, bh, bxf, byf, out float bb, out float bg, out float br, out _);
                        r = 1f - (1f - r) * (1f - br);
                        g = 1f - (1f - g) * (1f - bg);
                        b = 1f - (1f - b) * (1f - bb);
                    }

                    // Tiny edge CA (crystal only)
                    if (p.EdgeCa > 0.05f)
                    {
                        float dx = Math.Abs(uvX - 0.5f) * 2f;
                        float dy = Math.Abs(uvY - 0.5f) * 2f;
                        float frame = Math.Clamp((Math.Max(dx, dy) - 0.6f) * 2.5f, 0f, 1f);
                        if (frame > 0.05f)
                        {
                            float off = p.EdgeCa * frame * 1.2f;
                            int xl = Math.Clamp(sx - (int)off, 0, w - 1);
                            int xr = Math.Clamp(sx + (int)off, 0, w - 1);
                            byte* sl = src + (y * w + xl) * 4;
                            byte* sr = src + (y * w + xr) * 4;
                            float m = frame * 0.25f;
                            b = b * (1f - m) + sl[0] / 255f * m;
                            r = r * (1f - m) + sr[2] / 255f * m;
                        }
                    }

                    // Mild grade
                    float con = p.Contrast;
                    r = (r - 0.5f) * con + 0.5f;
                    g = (g - 0.5f) * con + 0.5f;
                    b = (b - 0.5f) * con + 0.5f;
                    float l2 = 0.2126f * r + 0.7152f * g + 0.0722f * b;
                    float sat = p.Saturation;
                    r = l2 + (r - l2) * sat;
                    g = l2 + (g - l2) * sat;
                    b = l2 + (b - l2) * sat;

                    // Unsharp from original
                    if (p.Sharpen > 0.01f)
                    {
                        float lBase = 0.2126f * r0 + 0.7152f * g0 + 0.0722f * b0;
                        float lN = (LumByte(src, w, h, x - 1, y) + LumByte(src, w, h, x + 1, y)
                                  + LumByte(src, w, h, x, y - 1) + LumByte(src, w, h, x, y + 1)) * 0.25f;
                        float detail = (lBase - lN) * p.Sharpen * 0.7f;
                        r = Math.Clamp(r + detail, 0f, 1f);
                        g = Math.Clamp(g + detail, 0f, 1f);
                        b = Math.Clamp(b + detail, 0f, 1f);
                    }

                    if (p.Vignette > 0.01f)
                    {
                        float dx = (uvX - 0.5f) * 2f, dy = (uvY - 0.5f) * 2f;
                        float vig = 1f - Math.Clamp((dx * dx + dy * dy) * p.Vignette * 0.7f, 0f, 0.5f);
                        if (p.Vignette > 0.3f)
                        {
                            float bar = Math.Clamp(Math.Abs(dy) - 0.8f, 0f, 1f) * 5f;
                            vig *= 1f - Math.Clamp(bar, 0f, 0.75f);
                        }
                        r *= vig; g *= vig; b *= vig;
                    }

                    byte* o = dst + (y * w + x) * 4;
                    o[0] = (byte)(Math.Clamp(b, 0f, 1f) * 255f + 0.5f);
                    o[1] = (byte)(Math.Clamp(g, 0f, 1f) * 255f + 0.5f);
                    o[2] = (byte)(Math.Clamp(r, 0f, 1f) * 255f + 0.5f);
                    o[3] = 255;
                }
            });
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe float LumAt(byte* img, int w, int h, int x, int y)
        {
            x = Math.Clamp(x, 0, w - 1);
            y = Math.Clamp(y, 0, h - 1);
            byte* p = img + (y * w + x) * 4;
            return (0.0722f * p[0] + 0.7152f * p[1] + 0.2126f * p[2]) * (1f / 255f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe float LumByte(byte* img, int w, int h, int x, int y)
        {
            x = Math.Clamp(x, 0, w - 1);
            y = Math.Clamp(y, 0, h - 1);
            byte* p = img + (y * w + x) * 4;
            return (0.0722f * p[0] + 0.7152f * p[1] + 0.2126f * p[2]) * (1f / 255f);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static unsafe void SampleBgraBilinear(
            byte* img, int w, int h, float fx, float fy,
            out float b, out float g, out float r, out float a)
        {
            fx = Math.Clamp(fx, 0f, w - 1.001f);
            fy = Math.Clamp(fy, 0f, h - 1.001f);
            int x0 = (int)fx, y0 = (int)fy;
            int x1 = Math.Min(x0 + 1, w - 1);
            int y1 = Math.Min(y0 + 1, h - 1);
            float tx = fx - x0, ty = fy - y0;
            byte* p00 = img + (y0 * w + x0) * 4;
            byte* p10 = img + (y0 * w + x1) * 4;
            byte* p01 = img + (y1 * w + x0) * 4;
            byte* p11 = img + (y1 * w + x1) * 4;
            float w00 = (1 - tx) * (1 - ty), w10 = tx * (1 - ty), w01 = (1 - tx) * ty, w11 = tx * ty;
            float inv = 1f / 255f;
            b = (p00[0] * w00 + p10[0] * w10 + p01[0] * w01 + p11[0] * w11) * inv;
            g = (p00[1] * w00 + p10[1] * w10 + p01[1] * w01 + p11[1] * w11) * inv;
            r = (p00[2] * w00 + p10[2] * w10 + p01[2] * w01 + p11[2] * w11) * inv;
            a = (p00[3] * w00 + p10[3] * w10 + p01[3] * w01 + p11[3] * w11) * inv;
        }

        public void Dispose()
        {
            _disposed = true;
            _src = _dst = _half = _refl = _bloom = null;
        }
    }
}
