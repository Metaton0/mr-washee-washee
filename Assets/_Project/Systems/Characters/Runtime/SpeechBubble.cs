using System.Collections.Generic;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Characters
{
    /// <summary>
    /// Konuşma metninin arkasındaki yuvarlak köşeli balon (#159). Metnin boyuna göre kendini kurar, metin boşken görünmez.
    /// Yalnızca görünüş: metni sahibi (müşteri, yaşlı adam, çete, tezgah) yazar.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public sealed class SpeechBubble : MonoBehaviour
    {
        private const int CornerSteps = 6;

        [SerializeField] private Material _material;
        [SerializeField] private Color _textColor = new Color(0.16f, 0.12f, 0.10f);
        [SerializeField] private Vector2 _padding = new Vector2(0.12f, 0.08f);
        [SerializeField, Min(0f)] private float _corner = 0.09f;
        [SerializeField, Min(0f)] private float _tail = 0.11f;
        [SerializeField, Min(0f)] private float _depth = 0.012f;

        [Tooltip("Bu uzaklıktan (m) yakında balon küçülür ki ekranı kapatmasın.")]
        [SerializeField, Min(0.1f)] private float _fullSizeDistance = 4f;
        [SerializeField, Range(0.05f, 1f)] private float _minScale = 0.22f;

        [Tooltip("Balon küçülünce bu kadar (m, tam küçülmede) iner: altı başın hemen üstünde kalır, üstü ekrandan taşmaz (#191).")]
        [SerializeField, Min(0f)] private float _dropWhenSmall = 0.4f;

        [Tooltip("Yeni söz çıkınca balonun açılma süresi (sn).")]
        [SerializeField, Min(0f)] private float _popSeconds = 0.22f;

        [Tooltip("Balonun altı, bu kadar satırlık ortalanmış metnin altında sabit durur; uzun söz yukarı uzar, yüzü kapatmaz.")]
        [SerializeField, Min(1f)] private float _anchorLines = 2f;

        private Vector3 _baseScale;
        private Vector3 _restPosition;
        private Vector3 _placedAt = Vector3.positiveInfinity;
        private float _changedAt;
        private Camera _camera;
        private TMP_Text _text;
        private MeshRenderer _renderer;
        private Mesh _mesh;
        private string _shown;

        /// <summary>Çalışırken eklenen metinlere (müşteri) balon takar.</summary>
        public static SpeechBubble Attach(TMP_Text text, Material material)
        {
            if (text == null || material == null)
            {
                return null;
            }

            if (!text.TryGetComponent<SpeechBubble>(out var bubble))
            {
                bubble = text.gameObject.AddComponent<SpeechBubble>();
            }

            bubble._material = material;
            return bubble;
        }

        /// <summary>Bir kişinin başının üstüne kapalı bir söz kurar (metin + balon).</summary>
        public static TMP_Text Create(Transform person, float height, float size, TMP_FontAsset font, Material material)
        {
            var go = new GameObject("Speech");
            go.transform.SetParent(person, false);
            go.transform.localPosition = Vector3.up * height;
            var text = go.AddComponent<TextMeshPro>();
            if (font != null)
            {
                text.font = font;
            }

            text.fontSize = size;
            text.alignment = TextAlignmentOptions.Center;
            text.rectTransform.sizeDelta = new Vector2(2.4f, 1f);
            Attach(text, material);
            go.SetActive(false);
            return text;
        }

        /// <summary>Şu an görünen söz; balon kapalıysa boş.</summary>
        public string Shown => isActiveAndEnabled ? _shown : null;

        /// <summary>Son sözün ne kadardır göründüğü (sn); balon kapalıysa sonsuz.</summary>
        public float SecondsShown => isActiveAndEnabled && !string.IsNullOrEmpty(_shown) ? Time.time - _changedAt : float.PositiveInfinity;

        /// <summary>Açılırken hafif taşıp yerine oturan ölçek (0 → 1).</summary>
        public static float Pop(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            return 1f + 2.4f * t * t * t + 1.4f * t * t;
        }

        /// <summary>Yakından bakınca balonun ekrandaki boyu sabit kalsın diye ölçek.</summary>
        public static float ScaleAt(float distance, float fullSizeDistance, float minScale) =>
            Mathf.Clamp(distance / Mathf.Max(0.1f, fullSizeDistance), minScale, 1f);

        /// <summary>Küçülen balonun ne kadar ineceği (m).</summary>
        public static float Drop(float scale, float dropWhenSmall) => (1f - Mathf.Clamp01(scale)) * dropWhenSmall;

        /// <summary>Balonun köşe noktaları (saat yönünün tersine), altta ortada kuyruk.</summary>
        public static List<Vector2> Outline(Vector2 half, float corner, float tail)
        {
            var points = new List<Vector2>();
            corner = Mathf.Min(corner, Mathf.Min(half.x, half.y));
            for (var c = 0; c < 4; c++)
            {
                var center = new Vector2(c == 0 || c == 3 ? half.x - corner : corner - half.x, c < 2 ? half.y - corner : corner - half.y);
                for (var i = 0; i <= CornerSteps; i++)
                {
                    var a = (c + i / (float)CornerSteps) * Mathf.PI * 0.5f;
                    points.Add(center + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * corner);
                }

                if (c == 2 && tail > 0f)
                {
                    var w = Mathf.Min(tail * 0.6f, half.x - corner);
                    points.Add(new Vector2(-w, -half.y));
                    points.Add(new Vector2(0f, -half.y - tail));
                    points.Add(new Vector2(w, -half.y));
                }
            }

            return points;
        }

        private void Awake() => _baseScale = transform.localScale;

        private void OnEnable() => _changedAt = Time.time;

        private void LateUpdate()
        {
            var pop = _popSeconds > 0f ? Mathf.Max(0.01f, Pop((Time.time - _changedAt) / _popSeconds)) : 1f;
            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                // Sahibi balonu taşıdıysa yeni yeri esas alınır.
                if (transform.localPosition != _placedAt)
                {
                    _restPosition = transform.localPosition;
                }

                var rest = transform.parent != null ? transform.parent.TransformPoint(_restPosition) : _restPosition;
                var scale = ScaleAt(Vector3.Distance(_camera.transform.position, rest), _fullSizeDistance, _minScale);
                transform.localScale = _baseScale * pop * GameSettings.Current.SubtitleScale * scale;
                transform.position = rest + Vector3.down * Drop(scale, _dropWhenSmall);
                _placedAt = transform.localPosition;
            }

            _text = _text != null ? _text : GetComponent<TMP_Text>();
            if (_shown == _text.text)
            {
                return;
            }

            _shown = _text.text;
            _changedAt = Time.time;
            Rebuild();
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        /// <summary>Metnin alt kenarını <paramref name="anchorLines"/> satırlık yükseklikte sabitler; fazla satır yukarı eklenir.</summary>
        public static void GrowUpwards(TMP_Text text, float anchorLines)
        {
            if (text.textInfo.lineCount == 0)
            {
                return;
            }

            text.overflowMode = TextOverflowModes.Overflow;
            text.verticalAlignment = VerticalAlignmentOptions.Bottom;
            text.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, text.textInfo.lineInfo[0].lineHeight * anchorLines);
            text.ForceMeshUpdate();
        }

        private void Rebuild()
        {
            var visible = !string.IsNullOrEmpty(_shown) && _material != null;
            if (_renderer == null)
            {
                if (!visible)
                {
                    return;
                }

                var go = new GameObject("Balloon");
                go.transform.SetParent(transform, false);
                _mesh = new Mesh { name = "SpeechBubble" };
                go.AddComponent<MeshFilter>().sharedMesh = _mesh;
                _renderer = go.AddComponent<MeshRenderer>();
                _renderer.sharedMaterial = _material;
                _renderer.shadowCastingMode = ShadowCastingMode.Off;
                _renderer.receiveShadows = false;
            }

            _renderer.enabled = visible;
            if (!visible)
            {
                return;
            }

            _text.color = _textColor;
            _text.ForceMeshUpdate();
            GrowUpwards(_text, _anchorLines);
            var bounds = _text.textBounds;
            var outline = Outline((Vector2)bounds.extents + _padding, _corner, _tail);
            var vertices = new Vector3[outline.Count + 1];
            var triangles = new int[outline.Count * 3];
            vertices[0] = new Vector3(bounds.center.x, bounds.center.y, _depth);
            for (var i = 0; i < outline.Count; i++)
            {
                vertices[i + 1] = new Vector3(bounds.center.x + outline[i].x, bounds.center.y + outline[i].y, _depth);
                triangles[i * 3] = 0;
                triangles[i * 3 + 1] = (i + 1) % outline.Count + 1;
                triangles[i * 3 + 2] = i + 1;
            }

            _mesh.Clear();
            _mesh.vertices = vertices;
            _mesh.triangles = triangles;
            _mesh.RecalculateNormals();
            _mesh.RecalculateBounds();
        }
    }
}
