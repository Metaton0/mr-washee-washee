using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>
    /// Karakter görünüşleri (id → model) ve hareket sayıları. Yeni görünüş = yeni model + buraya satır.
    /// <c>MrWashee/Kurulum/Karakterler</c> doldurur.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Characters/Character Set", fileName = "CharacterSet")]
    public sealed class CharacterSet : ScriptableObject
    {
        /// <summary>Bir görünüş.</summary>
        [Serializable]
        public sealed class Look
        {
            [Tooltip("Sabit metin id (ör. retired_uncle). Polis kılık id'leriyle aynı.")]
            public string Id;

            public CharacterVisual Prefab;

            [Tooltip("Sıradan müşteriler bu görünüşü de kullanır.")]
            public bool Everyday;

            [Tooltip("Elinde yiyecek var: otururken yer.")]
            public bool Eats;
        }

        [SerializeField] private List<Look> _looks = new List<Look>();

        [Tooltip("Oyuncuların tişört renkleri (kimlik sırasıyla döner).")]
        [SerializeField] private Color[] _playerTints = { Color.white };

        [Tooltip("Sıradan müşterilerin kıyafet renkleri (müşteri numarasıyla döner). Tip rengi değil: kim olduğu renkten anlaşılmasın.")]
        [SerializeField] private Color[] _everydayTints =
        {
            new Color(0.36f, 0.55f, 0.74f), new Color(0.78f, 0.36f, 0.30f), new Color(0.45f, 0.62f, 0.42f), new Color(0.90f, 0.74f, 0.38f),
            new Color(0.58f, 0.44f, 0.64f), new Color(0.88f, 0.86f, 0.80f), new Color(0.30f, 0.52f, 0.54f), new Color(0.86f, 0.56f, 0.36f)
        };

        [Header("Hareket")]
        [Tooltip("Yürüme klibinin gerçek hızı (m/sn). Ayak kaymasın diye klip hızı buna göre ayarlanır.")]
        [SerializeField, Min(0.1f)] private float _walkClipSpeed = 1.35f;

        [Tooltip("Koşma klibinin gerçek hızı (m/sn).")]
        [SerializeField, Min(0.2f)] private float _runClipSpeed = 4.2f;

        [Tooltip("Hızın yumuşaması (1/sn).")]
        [SerializeField, Min(1f)] private float _speedEase = 10f;

        [Tooltip("Oturma / eğilme geçişinin yumuşaması (1/sn).")]
        [SerializeField, Min(1f)] private float _poseEase = 7f;

        [Tooltip("Yerden kalkınca normale dönüş süresi (sn).")]
        [SerializeField, Min(0.05f)] private float _getUpSeconds = 0.45f;

        [Header("Oturma")]
        [Tooltip("Otururken kalçanın greybox pozuna göre yükselmesi (m).")]
        [SerializeField] private float _seatLift = 0f;

        [Tooltip("Otururken ellerin yeri: yana, yukarı, öne (m).")]
        [SerializeField] private Vector3 _tableHand = new Vector3(0.17f, 0.83f, 0.56f);

        [Tooltip("Ellerin masada gezinmesi (m).")]
        [SerializeField, Min(0f)] private float _tableHandDrift = 0.035f;

        [Header("Yemek")]
        [Tooltip("İki lokma arası (sn) ve lokmanın bu sürenin ne kadarı olduğu (0-1).")]
        [SerializeField, Min(0.5f)] private float _bitePeriod = 3.2f;

        [SerializeField, Range(0.05f, 1f)] private float _biteShare = 0.42f;

        [Tooltip("Ağza giderken bileğin başa göre yeri: yana, yukarı, öne (m).")]
        [SerializeField] private Vector3 _biteHand = new Vector3(0.1f, -0.06f, 0.24f);

        [Tooltip("Çiğnerken başın oynaması (derece) ve hızı.")]
        [SerializeField, Min(0f)] private float _chewDegrees = 2.5f;

        [SerializeField, Min(0f)] private float _chewSpeed = 13f;

        public IReadOnlyList<Look> Looks => _looks;

        public float WalkClipSpeed => _walkClipSpeed;

        public float RunClipSpeed => _runClipSpeed;

        public float SpeedEase => _speedEase;

        public float PoseEase => _poseEase;

        public float GetUpSeconds => _getUpSeconds;

        public float SeatLift => _seatLift;

        public Vector3 TableHand => _tableHand;

        public float TableHandDrift => _tableHandDrift;

        public float BitePeriod => _bitePeriod;

        public float BiteShare => _biteShare;

        public Vector3 BiteHand => _biteHand;

        public float ChewDegrees => _chewDegrees;

        public float ChewSpeed => _chewSpeed;

        /// <summary>Id'nin görünüşü; yoksa <c>null</c>.</summary>
        public Look Find(string id)
        {
            foreach (var look in _looks)
            {
                if (string.Equals(look.Id, id, StringComparison.Ordinal))
                {
                    return look;
                }
            }

            return null;
        }

        /// <summary>Sıradan bir müşterinin görünüşü: numaraya göre sabit, art arda gelenler farklı.</summary>
        public string EverydayLook(int number)
        {
            var count = 0;
            foreach (var look in _looks)
            {
                count += look.Everyday ? 1 : 0;
            }

            if (count == 0)
            {
                return string.Empty;
            }

            var index = (int)((uint)number % (uint)count);
            foreach (var look in _looks)
            {
                if (look.Everyday && index-- == 0)
                {
                    return look.Id;
                }
            }

            return string.Empty;
        }

        public Color PlayerTint(int playerId) => Pick(_playerTints, playerId);

        /// <summary>Sıradan müşterinin kıyafet rengi (müşteri numarasına göre sabit).</summary>
        public Color EverydayTint(int number) => Pick(_everydayTints, number);

        private static Color Pick(Color[] tints, int number) =>
            tints == null || tints.Length == 0 ? Color.white : tints[(int)((uint)number % (uint)tints.Length)];
    }
}
