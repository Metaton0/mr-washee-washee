using System;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Sivil polisin ele veren işaretleri (docs/11 "İşaretler"). <see cref="CustomerAgent"/> ekler, işaret listesini ve
    /// "tezgah altına bakıyor" durumunu host'tan (<c>SyncVar</c>) verir; her makine kendi oynatır. Burada telsizin kısa
    /// cızırtısı (yakındaki oyuncu duyar) ve öne eğilme var; torba, katlı çamaşır ve botları <see cref="CustomerHands"/>
    /// taşır. Perdeye bakış ve replikler host'ta (<c>CustomerDirector</c>) döndürme ve konuşma balonuyla yapılır.
    /// </summary>
    public sealed class CopSigns : MonoBehaviour
    {
        public const string PoliceBoots = "police_boots";
        public const string EmptyBag = "empty_bag";
        public const string CleanLaundry = "clean_laundry";
        public const string RadioStatic = "radio_static";
        public const string CurtainGlance = "curtain_glance";
        public const string CounterPeek = "counter_peek";
        public const string TooManyQuestions = "too_many_questions";
        public const string UnknownPrice = "unknown_price";

        [Tooltip("Telsiz cızırtısını duyma mesafesi (m) ve iki cızırtı arası (sn).")]
        [SerializeField, Min(0f)] private float _radioHearDistance = 4f;

        [SerializeField] private Vector2 _radioInterval = new Vector2(6f, 11f);

        [SerializeField, Min(0.05f)] private float _radioSeconds = 0.45f;

        [Tooltip("Tezgah altına bakarken öne eğilme (derece) ve iniş (m).")]
        [SerializeField] private float _peekPitch = 30f;

        [SerializeField, Min(0f)] private float _peekDrop = 0.3f;

        private static AudioClip _staticClip;

        private AudioSource _radio;
        private Transform _pelvis;
        private Vector3 _pelvisPos;
        private Quaternion _pelvisRot;
        private float _nextStatic;
        private bool _peeking;
        private Camera _camera;

        public string Signs { get; private set; } = string.Empty;

        public static bool Has(string csv, string signId) =>
            !string.IsNullOrEmpty(csv) && Array.IndexOf(csv.Split(','), signId) >= 0;

        private void Awake()
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == "Pelvis")
                {
                    _pelvis = t;
                    _pelvisPos = t.localPosition;
                    _pelvisRot = t.localRotation;
                    break;
                }
            }
        }

        /// <summary>İşaret listesi (virgülle ayrılmış id'ler). Boş = sıradan müşteri.</summary>
        public void SetSigns(string csv)
        {
            csv = csv ?? string.Empty;
            if (csv == Signs)
            {
                return;
            }

            Signs = csv;
            if (Has(csv, RadioStatic))
            {
                _radio = gameObject.GetComponent<AudioSource>();
                if (_radio == null)
                {
                    _radio = gameObject.AddComponent<AudioSource>();
                }

                _radio.playOnAwake = false;
                _radio.spatialBlend = 1f;
                _radio.minDistance = 1f;
                _radio.maxDistance = _radioHearDistance * 2f;
                _radio.volume = 0.5f;
                _radio.clip = StaticClip(_radioSeconds);
                _nextStatic = Time.time + UnityEngine.Random.Range(_radioInterval.x, _radioInterval.y);
            }
        }

        /// <summary>Tezgah altını kollamak: öne eğilir.</summary>
        public void SetPeeking(bool peeking)
        {
            if (_peeking == peeking || _pelvis == null)
            {
                return;
            }

            _peeking = peeking;
            _pelvis.localPosition = peeking ? _pelvisPos + Vector3.down * _peekDrop : _pelvisPos;
            _pelvis.localRotation = peeking ? _pelvisRot * Quaternion.Euler(_peekPitch, 0f, 0f) : _pelvisRot;
        }

        private void Update()
        {
            if (_radio == null || _radio.clip == null || !Has(Signs, RadioStatic) || Time.time < _nextStatic)
            {
                return;
            }

            _nextStatic = Time.time + UnityEngine.Random.Range(_radioInterval.x, _radioInterval.y);
            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null && Vector3.Distance(_camera.transform.position, transform.position) <= _radioHearDistance)
            {
                _radio.Play();
            }
        }

        /// <summary>Kısa telsiz cızırtısı: kodla üretilen gürültü (dış ses dosyası yok).</summary>
        private static AudioClip StaticClip(float seconds)
        {
            if (_staticClip != null)
            {
                return _staticClip;
            }

            const int rate = 22050;
            var count = Mathf.Max(1, Mathf.RoundToInt(seconds * rate));
            var data = new float[count];
            var random = new System.Random(4);
            for (var i = 0; i < count; i++)
            {
                var fade = Mathf.Min(1f, Mathf.Min(i, count - i) / (rate * 0.03f));
                var crackle = random.NextDouble() < 0.02 ? 1f : 0.35f;
                data[i] = (float)(random.NextDouble() * 2.0 - 1.0) * crackle * fade;
            }

            _staticClip = AudioClip.Create("RadioStatic", count, 1, rate, false);
            _staticClip.SetData(data, 0);
            return _staticClip;
        }
    }
}
