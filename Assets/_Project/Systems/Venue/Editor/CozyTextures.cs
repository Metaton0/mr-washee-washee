using UnityEngine;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Cozy dekor için kodla üretilen, kenarları birbirine uyan (döşenebilir) desenler (#145). Dış görsel yok; aynı girdi
    /// her zaman aynı pikselleri verir.
    /// </summary>
    public static class CozyTextures
    {
        /// <summary>Deseni <paramref name="size"/> x <paramref name="size"/> piksel üretir.</summary>
        public static Color32[] Generate(KitPattern pattern, Color a, Color b, int count, int size)
        {
            var pixels = new Color32[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var u = (x + 0.5f) / size;
                    var v = (y + 0.5f) / size;
                    pixels[y * size + x] = Sample(pattern, a, b, Mathf.Max(1, count), u, v);
                }
            }

            return pixels;
        }

        public static Color Sample(KitPattern pattern, Color a, Color b, int count, float u, float v)
        {
            switch (pattern)
            {
                case KitPattern.Checker:
                    {
                        // karolar arasında ince derz, karo içinde çok hafif leke
                        var cu = u * count;
                        var cv = v * count;
                        var odd = ((Mathf.FloorToInt(cu) + Mathf.FloorToInt(cv)) & 1) == 1;
                        var c = odd ? b : a;
                        c = Shade(c, 1f + 0.05f * (Noise(u, v, count * 4, 3) - 0.5f));
                        return Grout(c, cu, cv, 0.025f, 0.86f);
                    }
                case KitPattern.Tiles:
                    {
                        var cu = u * count;
                        var cv = v * count;
                        var c = Shade(a, 1f + 0.06f * (Noise(Mathf.Floor(cu) / count, Mathf.Floor(cv) / count, count, 11) - 0.5f));
                        var fu = Frac(cu);
                        var fv = Frac(cv);
                        var edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
                        return edge < 0.04f ? b : c;
                    }
                case KitPattern.Plaster:
                    {
                        var n = 0.6f * Noise(u, v, 4, 5) + 0.4f * Noise(u, v, 16, 7);
                        return Color.Lerp(a, b, Mathf.SmoothStep(0.25f, 0.85f, n));
                    }
                case KitPattern.Wood:
                    {
                        // damar: v boyunca uzun, u boyunca bantlar; tahtalar arası koyu çizgi
                        var warp = 0.35f * Noise(u, v, 3, 13);
                        var g = Mathf.Abs(Mathf.Sin((u * count * 4f + warp * 3f) * Mathf.PI));
                        var c = Color.Lerp(a, b, 0.25f + 0.55f * g * g + 0.2f * (Noise(u, v, 32, 17) - 0.5f));
                        var plank = Frac(u * count);
                        return plank < 0.02f ? Shade(b, 0.75f) : c;
                    }
                case KitPattern.Fabric:
                    {
                        var tu = Mathf.Sin(u * count * Mathf.PI * 2f);
                        var tv = Mathf.Sin(v * count * Mathf.PI * 2f);
                        var w = 0.5f + 0.25f * tu * tv;
                        return Shade(Color.Lerp(a, b, w), 1f + 0.06f * (Noise(u, v, 24, 19) - 0.5f));
                    }
                case KitPattern.Stripes:
                    return Frac(u * count) < 0.5f ? a : b;
                case KitPattern.Noise:
                    return Color.Lerp(a, b, 0.55f * Noise(u, v, count, 23) + 0.45f * Noise(u, v, count * 4, 29));
                case KitPattern.Carpet:
                    {
                        // halı: baklava deseni, içinde küçük altın nokta
                        var cu = Frac(u * count) - 0.5f;
                        var cv = Frac(v * count) - 0.5f;
                        var d = Mathf.Abs(cu) + Mathf.Abs(cv);
                        var c = d < 0.42f ? a : b;
                        if (d < 0.08f)
                        {
                            c = new Color(0.78f, 0.60f, 0.30f);
                        }

                        return Shade(c, 1f + 0.08f * (Noise(u, v, 64, 31) - 0.5f));
                    }
                case KitPattern.Wallpaper:
                    {
                        // dikey şerit + şerit arasında küçük madalyon
                        var su = Frac(u * count);
                        var c = su < 0.12f || su > 0.88f ? b : a;
                        var mu = su - 0.5f;
                        var mv = Frac(v * count * 2f) - 0.5f;
                        if (mu * mu * 4f + mv * mv * 2f < 0.04f)
                        {
                            c = Color.Lerp(a, new Color(0.78f, 0.55f, 0.30f), 0.55f);
                        }

                        return Shade(c, 1f + 0.05f * (Noise(u, v, 16, 37) - 0.5f));
                    }
                default:
                    return a;
            }
        }

        /// <summary>
        /// Desenin kabartma yüksekliği (0 çukur, 1 yüzey): derz ve tahta arası çukur, damar/iplik/sıva hafif dalgalı.
        /// Normal ve pürüzlülük haritası bundan türetilir.
        /// </summary>
        public static float Height(KitPattern pattern, int count, float u, float v)
        {
            switch (pattern)
            {
                case KitPattern.Checker:
                    return GroutHeight(u * count, v * count, 0.025f) * (0.97f + 0.03f * Noise(u, v, count * 4, 3));
                case KitPattern.Tiles:
                    return GroutHeight(u * count, v * count, 0.04f) * (0.96f + 0.04f * Noise(u, v, count * 2, 11));
                case KitPattern.Plaster:
                    // Hafif sıva: belirgin ama alçı gibi pütürlü değil.
                    return 0.8f + 0.06f * Noise(u, v, 8, 5) + 0.06f * Noise(u, v, 32, 7) + 0.03f * Noise(u, v, 64, 41);
                case KitPattern.Wood:
                    {
                        var warp = 0.35f * Noise(u, v, 3, 13);
                        var g = Mathf.Abs(Mathf.Sin((u * count * 4f + warp * 3f) * Mathf.PI));
                        var gap = Frac(u * count) < 0.02f ? 0f : 1f;
                        return gap * (0.85f + 0.1f * g + 0.05f * Noise(u, v, 32, 17));
                    }
                case KitPattern.Fabric:
                    {
                        var tu = Mathf.Sin(u * count * Mathf.PI * 2f);
                        var tv = Mathf.Sin(v * count * Mathf.PI * 2f);
                        return 0.5f + 0.25f * tu * tv + 0.1f * Noise(u, v, 24, 19);
                    }
                case KitPattern.Carpet:
                    return 0.6f + 0.4f * Noise(u, v, 64, 31);
                case KitPattern.Wallpaper:
                    {
                        var su = Frac(u * count);
                        return (su < 0.12f || su > 0.88f ? 0.9f : 1f) * (0.95f + 0.05f * Noise(u, v, 32, 37));
                    }
                case KitPattern.Noise:
                    return 0.6f * Noise(u, v, 16, 23) + 0.4f * Noise(u, v, 64, 29);
                default:
                    return 1f;
            }
        }

        /// <summary>
        /// Yükseklikten teğet uzayı normal haritası (döşenebilir) ve URP Lit maske haritası (R metallik 0, A parlaklık):
        /// çukurlar (derz, ek yeri) <paramref name="groutSmoothness"/> kadar mat.
        /// </summary>
        public static void GenerateMaps(KitPattern pattern, int count, int size, float strength, float groutSmoothness,
            out Color32[] normal, out Color32[] mask)
        {
            count = Mathf.Max(1, count);
            var h = new float[size * size];
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    h[y * size + x] = Height(pattern, count, (x + 0.5f) / size, (y + 0.5f) / size);
                }
            }

            normal = new Color32[size * size];
            mask = new Color32[size * size];
            var k = strength * size / 512f;
            for (var y = 0; y < size; y++)
            {
                for (var x = 0; x < size; x++)
                {
                    var dx = h[y * size + (x + 1) % size] - h[y * size + (x + size - 1) % size];
                    var dy = h[((y + 1) % size) * size + x] - h[((y + size - 1) % size) * size + x];
                    var n = new Vector3(-dx * k, -dy * k, 1f).normalized;
                    normal[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    var hv = Mathf.Clamp01(h[y * size + x]);
                    var gloss = Mathf.Lerp(groutSmoothness, 1f, Mathf.SmoothStep(0.2f, 0.8f, hv));
                    mask[y * size + x] = new Color(0f, 0f, 0f, gloss);
                }
            }
        }

        private static float GroutHeight(float cu, float cv, float width)
        {
            var fu = Frac(cu);
            var fv = Frac(cv);
            var edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(edge / width));
        }

        private static Color Grout(Color c, float cu, float cv, float width, float dark)
        {
            var fu = Frac(cu);
            var fv = Frac(cv);
            var edge = Mathf.Min(Mathf.Min(fu, 1f - fu), Mathf.Min(fv, 1f - fv));
            return edge < width ? Shade(c, dark) : c;
        }

        private static Color Shade(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, 1f);

        private static float Frac(float x) => x - Mathf.Floor(x);

        /// <summary>Periyodik değer gürültüsü: u, v'de [0,1) ve <paramref name="period"/> hücrede kendini tekrarlar.</summary>
        public static float Noise(float u, float v, int period, int seed)
        {
            var x = u * period;
            var y = v * period;
            var x0 = Mathf.FloorToInt(x);
            var y0 = Mathf.FloorToInt(y);
            var fx = x - x0;
            var fy = y - y0;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            var a = Hash(x0, y0, period, seed);
            var b = Hash(x0 + 1, y0, period, seed);
            var c = Hash(x0, y0 + 1, period, seed);
            var d = Hash(x0 + 1, y0 + 1, period, seed);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        private static float Hash(int x, int y, int period, int seed)
        {
            x = ((x % period) + period) % period;
            y = ((y % period) + period) % period;
            unchecked
            {
                var h = (uint)(x * 374761393 + y * 668265263 + seed * 2147483647);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFF) / 65535f;
            }
        }
    }
}
