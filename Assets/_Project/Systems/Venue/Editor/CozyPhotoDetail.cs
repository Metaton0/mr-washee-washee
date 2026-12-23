using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Gerçek yüzey fotoğrafının (Poly Haven, CC0) dokusunu kodla üretilen desene işler: renk ve desen bizden (Cozy), damar,
    /// iplik, pütür fotoğraftan. Kaynak jpg'ler <c>Art/Kit/PolyHaven~</c> klasöründedir; Unity onları içe aktarmaz, build'e girmez.
    /// </summary>
    public static class CozyPhotoDetail
    {
        public const string SourceFolder = "Assets/_Project/Systems/Venue/Art/Kit/PolyHaven~";

        public static string SourcePath(string photo, string map) => $"{SourceFolder}/{photo}_{map}.jpg";

        /// <summary>Kaynak fotoğrafları yükler; ad boşsa ya da dosya yoksa null (desen olduğu gibi kalır).</summary>
        public static Maps Load(string photo)
        {
            if (string.IsNullOrEmpty(photo))
            {
                return null;
            }

            if (Cache.TryGetValue(photo, out var maps))
            {
                return maps;
            }

            if (!File.Exists(SourcePath(photo, "Diffuse")))
            {
                Debug.LogWarning($"[CozyPhotoDetail] Fotoğraf yok: {SourcePath(photo, "Diffuse")}");
                return null;
            }

            maps = new Maps(Read(SourcePath(photo, "Diffuse"), out var size), Read(SourcePath(photo, "nor_gl"), out _),
                Read(SourcePath(photo, "Rough"), out _), size);
            Cache[photo] = maps;
            return maps;
        }

        /// <summary>Kurulum bitince bellek boşalsın (her fotoğraf yaklaşık 12 MB).</summary>
        public static void ClearCache() => Cache.Clear();

        private static readonly Dictionary<string, Maps> Cache = new();

        private static Color32[] Read(string path, out int size)
        {
            var tex = new Texture2D(2, 2, TextureFormat.RGBA32, false);
            tex.LoadImage(File.ReadAllBytes(path));
            size = tex.width;
            var pixels = tex.GetPixels32();
            Object.DestroyImmediate(tex);
            return pixels;
        }

        /// <summary>Bir fotoğrafın parlaklık (ortalaması 1), normal ve parlak/mat (ortalaması 1) haritaları.</summary>
        public sealed class Maps
        {
            private readonly float[] _light;
            private readonly Vector2[] _slope;
            private readonly float[] _gloss;
            private readonly int _width;
            private readonly int _height;

            public Maps(Color32[] diffuse, Color32[] normal, Color32[] rough, int width)
            {
                // Fotoğraf kare olmayabilir (ör. 1024x985).
                _width = width;
                _height = diffuse.Length / width;
                _light = new float[diffuse.Length];
                _slope = new Vector2[diffuse.Length];
                _gloss = new float[diffuse.Length];
                double light = 0, gloss = 0;
                for (var i = 0; i < diffuse.Length; i++)
                {
                    _light[i] = (0.3f * diffuse[i].r + 0.59f * diffuse[i].g + 0.11f * diffuse[i].b) / 255f;
                    _slope[i] = new Vector2(normal[i].r / 127.5f - 1f, normal[i].g / 127.5f - 1f);
                    _gloss[i] = 1f - rough[i].r / 255f;
                    light += _light[i];
                    gloss += _gloss[i];
                }

                var lightMean = Mathf.Max(1e-3f, (float)(light / diffuse.Length));
                var glossMean = Mathf.Max(1e-3f, (float)(gloss / diffuse.Length));
                for (var i = 0; i < diffuse.Length; i++)
                {
                    _light[i] /= lightMean;
                    _gloss[i] /= glossMean;
                }
            }

            /// <summary>Renge fotoğrafın açık/koyu dokusunu çarpar; ortalama renk korunur.</summary>
            public void ApplyColor(Color32[] pixels, int size, CozyKitConfig.PhotoDetail detail)
            {
                for (var i = 0; i < pixels.Length; i++)
                {
                    var k = Mathf.Lerp(1f, _light[Index(i, size, detail)], detail.Strength);
                    pixels[i] = new Color32(Scale(pixels[i].r, k), Scale(pixels[i].g, k), Scale(pixels[i].b, k), pixels[i].a);
                }
            }

            /// <summary>Kabartmayı desenin normaline ekler, parlaklığı desenin maskesiyle çarpar.</summary>
            public void ApplyMaps(Color32[] normal, Color32[] mask, int size, CozyKitConfig.PhotoDetail detail)
            {
                for (var i = 0; i < normal.Length; i++)
                {
                    var j = Index(i, size, detail);
                    var s = detail.Rotate ? new Vector2(-_slope[j].y, _slope[j].x) : _slope[j];
                    var n = new Vector3(normal[i].r / 127.5f - 1f + s.x * detail.Relief, normal[i].g / 127.5f - 1f + s.y * detail.Relief,
                        Mathf.Max(0.05f, normal[i].b / 127.5f - 1f)).normalized;
                    normal[i] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                    mask[i].a = Scale(mask[i].a, Mathf.Lerp(1f, _gloss[j], detail.Strength));
                }
            }

            private int Index(int i, int size, CozyKitConfig.PhotoDetail detail)
            {
                var u = Mathf.Repeat((i % size + 0.5f) / size * detail.Repeat, 1f);
                var v = Mathf.Repeat((i / size + 0.5f) / size * detail.Repeat, 1f);
                // Fotoğrafı saat yönünün tersine 90 derece çevirir (yatay damar dikey olur).
                var (pu, pv) = detail.Rotate ? (v, 1f - u) : (u, v);
                var x = Mathf.Clamp((int)(pu * _width), 0, _width - 1);
                var y = Mathf.Clamp((int)(pv * _height), 0, _height - 1);
                return y * _width + x;
            }

            private static byte Scale(byte value, float k) => (byte)Mathf.Clamp(Mathf.RoundToInt(value * k), 0, 255);
        }
    }
}
