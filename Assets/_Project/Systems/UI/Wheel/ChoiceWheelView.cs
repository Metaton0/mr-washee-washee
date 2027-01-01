using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.UI
{
    /// <summary>Çarkta görünen tek seçenek.</summary>
    public readonly struct WheelOption
    {
        public WheelOption(string key, string text, bool enabled = true)
        {
            Key = key ?? string.Empty;
            Text = text ?? string.Empty;
            Enabled = enabled;
        }

        /// <summary>Tuşun adı; boşsa tuş gösterilmez.</summary>
        public string Key { get; }

        public string Text { get; }

        public bool Enabled { get; }
    }

    /// <summary>
    /// NPC'nin arkasında duran kırmızı siyah ahşap rulet çarkı (docs/21): cepler seçenek, top seçili cepte, altın halka kalan süre.
    /// Yalnızca bu oyuncunun ekranında yaşar, çarpışması ve gölgesi yoktur; ortası açıktır, arkadakiler görünür.
    /// </summary>
    public sealed class ChoiceWheelView : MonoBehaviour
    {
        private sealed class Slot
        {
            public Transform Body;
            public MeshRenderer Plate;
            public MeshRenderer Frame;
            public TextMeshPro Text;
            public GameObject Badge;
            public TextMeshPro Key;
            public float Angle;
            public float Out;
        }

        private readonly Slot[] _slots = new Slot[WheelLayout.Capacity];
        private ChoiceWheelConfig _config;
        private Transform _pockets;
        private Transform _ball;
        private Mesh _ring;
        private int[] _ringTriangles;
        private int _ringShown = -1;
        private Mesh[] _meshes;
        private Transform _npc;
        private Vector3 _npcAt;
        private float _height;
        private int _count;
        private int _selected = -1;
        private float _ballAngle;
        private float _spinFrom;
        private float _size;
        private bool _open;

        /// <summary>Kapanması da bitti; yeniden kullanılabilir.</summary>
        public bool IsIdle => !_open && _size <= 0f;

        public static ChoiceWheelView Create(ChoiceWheelConfig config)
        {
            var view = new GameObject("ChoiceWheel").AddComponent<ChoiceWheelView>();
            view.Build(config);
            view.gameObject.SetActive(false);
            return view;
        }

        /// <summary>Çarkı kişinin arkasında açar; cepler döner, top seçili cebe oturur.</summary>
        public void Open(Transform npc, bool seated)
        {
            _npc = npc;
            _height = seated ? _config.SeatedHeight : _config.StandingHeight;
            _open = true;
            _size = 0f;
            _selected = -1;
            Spin();
            gameObject.SetActive(true);
        }

        /// <summary>Yeni tur: süre baştan başladı.</summary>
        public void Spin() => _spinFrom = Time.time;

        public void Close() => _open = false;

        /// <summary>Seçenekleri yazar.</summary>
        /// <param name="selected">Topun duracağı cep; -1 ise top yoktur.</param>
        public void SetOptions(WheelOption[] options, int count, int selected)
        {
            count = Mathf.Min(count, WheelLayout.Capacity);
            var fresh = count != _count || _selected < 0;
            _count = count;
            for (var i = 0; i < _slots.Length; i++)
            {
                var slot = _slots[i];
                slot.Body.gameObject.SetActive(i < count);
                slot.Text.gameObject.SetActive(i < count);
                slot.Badge.SetActive(i < count && options[i].Key.Length > 0);
                if (i >= count)
                {
                    continue;
                }

                slot.Angle = WheelLayout.AngleOf(i, count);
                slot.Body.localRotation = Quaternion.Euler(0f, 0f, slot.Angle);
                slot.Text.transform.localRotation = Quaternion.Euler(0f, 0f, WheelLayout.TextTilt(slot.Angle, _config.TextTilt));
                slot.Text.text = options[i].Text;
                slot.Text.color = options[i].Enabled ? _config.TextColor : _config.TextDisabled;
                slot.Plate.sharedMaterial = i % 2 == 0 ? _config.Red : _config.Black;
                slot.Frame.sharedMaterial = i == selected ? _config.Gold : _config.Dark;
                slot.Key.text = options[i].Key;
            }

            _selected = selected;
            _ball.gameObject.SetActive(selected >= 0);
            if (fresh && selected >= 0)
            {
                _ballAngle = _slots[selected].Angle;
            }
        }

        /// <summary>Kalan süre (1 → 0). Süresi olmayan seçenekte halka dolu kalır.</summary>
        public void SetTimeLeft(float left)
        {
            var shown = WheelLayout.RingSegments(left, WheelParts.RingSteps);
            if (shown == _ringShown)
            {
                return;
            }

            // Dilimler tepeden saat yönünün tersine dizili; baştan çizilen kısım kalan süredir, halka saat yönünde boşalır.
            _ringShown = shown;
            _ring.SetTriangles(_ringTriangles, 0, _ringTriangles.Length / WheelParts.RingSteps * shown, 0, false);
        }

        /// <summary>Her karede, kamera yerini aldıktan sonra.</summary>
        public void Tick(Camera eye)
        {
            var step = Time.deltaTime / (_open ? _config.OpenSeconds : _config.CloseSeconds);
            _size = Mathf.MoveTowards(_size, _open ? 1f : 0f, step);
            if (!_open && _size <= 0f)
            {
                _npc = null;
                gameObject.SetActive(false);
                return;
            }

            // Kişi o sırada yok olduysa çark son yerinde kapanır.
            _npcAt = _npc != null ? _npc.position : _npcAt;
            var centre = _npcAt + (Vector3.up * _height);
            var way = centre - eye.transform.position;
            var distance = way.magnitude;
            way.y = 0f;
            way = way.sqrMagnitude > 0.0001f ? way.normalized : eye.transform.forward;
            transform.SetPositionAndRotation(centre + (way * _config.Behind), Quaternion.LookRotation(way));
            transform.localScale = Vector3.one * Mathf.Max(0.001f, (_open ? WheelLayout.Pop(_size) : _size) * _config.ScaleAt(distance));

            var spin = WheelLayout.SpinLeft((Time.time - _spinFrom) / _config.SpinSeconds) * _config.SpinDegrees;
            _pockets.localRotation = Quaternion.Euler(0f, 0f, spin);
            var blend = 1f - Mathf.Exp(-_config.SelectSpeed * Time.deltaTime);
            for (var i = 0; i < _count; i++)
            {
                _slots[i].Out = Mathf.Lerp(_slots[i].Out, i == _selected ? 1f : 0f, blend);
                Place(_slots[i]);
            }

            if (_selected >= 0 && _selected < _count)
            {
                _ballAngle = WheelLayout.RollTowards(_ballAngle, _slots[_selected].Angle, _config.BallSpeed * Time.deltaTime);
                _ball.localPosition = At(_ballAngle - spin, WheelParts.BallTrack.x, WheelParts.BallTrack.y + (_slots[_selected].Out * _config.SelectedOut));
            }
        }

        private void Place(Slot slot)
        {
            var push = slot.Out * _config.SelectedOut;
            slot.Body.localPosition = At(slot.Angle, push, push);
            slot.Text.transform.localPosition = At(slot.Angle, WheelParts.TextRadius + push, WheelParts.TextHeight + push);
            slot.Badge.transform.localPosition = At(slot.Angle + WheelParts.HalfWidth - 3f, WheelParts.BadgeRadius + push, WheelParts.BadgeHeight + push);
        }

        /// <summary>Açı ve yarıçaptaki nokta; yükseklik oyuncuya doğrudur (-Z).</summary>
        private static Vector3 At(float angle, float radius, float height)
        {
            var a = angle * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(a) * radius, Mathf.Sin(a) * radius, -height);
        }

        private void Build(ChoiceWheelConfig config)
        {
            _config = config;
            var body = ToMesh(WheelParts.Base(), "WheelBase");
            var option = ToMesh(WheelParts.Option(), "WheelOption");
            var frame = ToMesh(WheelParts.Frame(), "WheelFrame");
            var badge = ToMesh(WheelParts.Badge(), "WheelBadge");
            _ring = ToMesh(WheelParts.Ring(), "WheelRing");
            _ringTriangles = _ring.triangles;
            _meshes = new[] { body, option, frame, badge, _ring };

            _pockets = MakePart("Pockets", transform, body, config.Red, config.Black, config.Wood, config.Dark, config.Gold).transform;
            MakePart("Time", transform, _ring, config.Gold);
            for (var i = 0; i < _slots.Length; i++)
            {
                var root = new GameObject("Option" + (i + 1)).transform;
                root.SetParent(transform, false);
                var disc = MakePart("Key" + (i + 1), transform, badge, config.Dark);
                var key = MakeText("Text", disc.transform, config.KeySize, new Vector2(0.08f, 0.08f));
                key.transform.localPosition = Vector3.back * 0.023f;
                _slots[i] = new Slot
                {
                    Body = root,
                    Plate = MakePart("Plate", root, option, config.Red),
                    Frame = MakePart("Frame", root, frame, config.Dark),
                    Text = MakeText("Text" + (i + 1), transform, config.TextSize, new Vector2(0.36f, 0.22f)),
                    Badge = disc.gameObject,
                    Key = key
                };
            }

            var ball = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            ball.name = "Ball";
            var solid = ball.GetComponent<Collider>();
            solid.enabled = false; // Silinene kadar da bakış ışınını kesmesin.
            Destroy(solid);
            _ball = ball.transform;
            _ball.SetParent(transform, false);
            _ball.localScale = Vector3.one * (WheelParts.BallRadius * 2f);
            Dress(ball.GetComponent<MeshRenderer>(), config.Ball);
        }

        private TextMeshPro MakeText(string name, Transform parent, float size, Vector2 area)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var text = go.AddComponent<TextMeshPro>();
            text.font = _config.Font;
            text.fontStyle = FontStyles.Bold;
            text.enableAutoSizing = true; // Uzun çeviri cebe sığana kadar küçülür.
            text.fontSizeMax = size;
            text.fontSizeMin = size * 0.5f;
            text.alignment = TextAlignmentOptions.Center;
            text.lineSpacing = -20f;
            text.color = _config.TextColor;
            text.rectTransform.sizeDelta = area;
            return text;
        }

        private static MeshRenderer MakePart(string name, Transform parent, Mesh mesh, params Material[] materials)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            Dress(renderer, materials);
            return renderer;
        }

        private static void Dress(MeshRenderer renderer, params Material[] materials)
        {
            renderer.sharedMaterials = materials;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        private static Mesh ToMesh(WheelShape shape, string name)
        {
            var mesh = new Mesh { name = name, subMeshCount = shape.Triangles.Count };
            mesh.SetVertices(shape.Vertices);
            mesh.SetNormals(shape.Normals);
            mesh.SetUVs(0, shape.Vertices.ConvertAll(v => new Vector2(v.x, v.y) * 2f));
            for (var i = 0; i < shape.Triangles.Count; i++)
            {
                mesh.SetTriangles(shape.Triangles[i], i);
            }

            mesh.RecalculateBounds();
            return mesh;
        }

        private void OnDestroy()
        {
            foreach (var mesh in _meshes ?? new Mesh[0])
            {
                Destroy(mesh);
            }
        }
    }
}
