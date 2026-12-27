using System;
using System.Collections.Generic;
using System.Globalization;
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

            [Tooltip("Duruşu ve arada yaptığı küçük hareket (#191).")]
            public Manner Manner;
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

        [Tooltip("Otururken kalça ekleminin yerden en az yüksekliği (m). Kısa bacaklı kişi mindere gömülmez, ayağı sallanır.")]
        [SerializeField, Min(0f)] private float _seatedHip = 0.5f;

        [Tooltip("Yerde otururken ayakların yeri: yana açılma ve öne uzanma (m).")]
        [SerializeField] private Vector2 _floorFeet = new Vector2(0.04f, 0.42f);

        [Tooltip("Otururken bir şey yapmıyorken duruş (masa yüksekliği 0,78 m).")]
        [SerializeField] private SeatActing _restActing = new SeatActing
        {
            Left = new HandPose(new Vector3(-0.15f, 0.82f, 0.33f), new Vector3(0.4f, -0.1f, 0.9f), Vector3.down, 0.2f),
            Right = new HandPose(new Vector3(0.15f, 0.82f, 0.33f), new Vector3(-0.4f, -0.1f, 0.9f), Vector3.down, 0.2f),
            Lean = 9f
        };

        [Tooltip("Masadaki hareketlerin yumuşaması (1/sn).")]
        [SerializeField, Min(1f)] private float _actingEase = 9f;

        [Tooltip("Ayakta el hareketine giriş / çıkış hızı (1/sn).")]
        [SerializeField, Min(0.5f)] private float _gestureEase = 3.5f;

        [Tooltip("Nefes: gövdenin oynaması (derece) ve hızı.")]
        [SerializeField, Min(0f)] private float _breathDegrees = 1.2f;

        [SerializeField, Min(0f)] private float _breathSpeed = 1.7f;

        [Tooltip("Başın en çok dönmesi: yana, yukarı/aşağı (derece).")]
        [SerializeField] private Vector2 _gazeLimit = new Vector2(65f, 20f);

        [SerializeField, Min(0.5f)] private float _gazeEase = 5f;

        [Tooltip("Ellerin masada gezinmesi (m).")]
        [SerializeField, Min(0f)] private float _tableHandDrift = 0.006f;

        [Header("Eller bir şeyde (taşıma, yumruk, dokunma)")]
        [Tooltip("Ellerin taşınan şeye gitme / ayrılma hızı ve onu izleme yumuşaması (1/sn).")]
        [SerializeField, Min(0.5f)] private float _handlingEase = 7f;

        [SerializeField, Min(1f)] private float _handlingFollow = 20f;

        [Tooltip("Yumruk / itme ve dokunma hareketinin süresi (sn).")]
        [SerializeField, Min(0.05f)] private float _strikeSeconds = 0.3f;

        [SerializeField, Min(0.05f)] private float _touchSeconds = 0.45f;

        [Tooltip("Kolun yetmediği yere en çok uzaması (oran, 1 = uzamaz): taşırken, vururken, dokunurken.")]
        [SerializeField, Min(1f)] private float _armStretch = 1.5f;

        [Tooltip("Uzayan kol da yetmeyince gövdenin vurulana / dokunulana en çok ne kadar atılacağı (m).")]
        [SerializeField, Min(0f)] private float _strikeLunge = 1.3f;

        [SerializeField, Min(0f)] private float _touchLunge = 0.3f;

        [Tooltip("İterken ellerin arası (m).")]
        [SerializeField, Min(0f)] private float _pushSpread = 0.24f;

        [Tooltip("Yumruk kurarken: vuracak sağ el ve koruyan sol el (bilek, kendi omzuna göre); sol yumrukta aynalanır. Gövdenin eğilmesi (derece, eksi = geriye).")]
        [SerializeField] private HandPose _cockedFist = new HandPose(new Vector3(0.09f, -0.09f, 0.02f), new Vector3(-0.15f, 0.35f, 0.9f), new Vector3(-1f, 0f, 0f), 1f);

        [SerializeField] private HandPose _guardFist = new HandPose(new Vector3(0.05f, 0.02f, 0.24f), new Vector3(0.1f, 0.85f, 0.35f), new Vector3(1f, 0f, -0.2f), 1f);

        [SerializeField] private float _windUpLean = -7f;

        [Header("Eğilme (oyuncu)")]
        [Tooltip("Eğilince kalçanın inmesi (m) ve öne eğilme (derece).")]
        [SerializeField, Min(0f)] private float _crouchDrop = 0.42f;

        [SerializeField] private float _crouchLean = 28f;

        [Header("Yere serilme (oyuncu; NPC ragdoll olur)")]
        [Tooltip("Sırtüstü düşme süresi (sn) ve yatarken kalçanın zeminden yüksekliği (m).")]
        [SerializeField, Min(0.05f)] private float _fallSeconds = 0.25f;

        [SerializeField, Min(0f)] private float _lieHeight = 0.13f;

        [Tooltip("Yatarken kolların yana açılması (derece) ve bir ayağın kalçaya çekilmesi (m).")]
        [SerializeField] private float _lieArms = 50f;

        [SerializeField, Min(0f)] private float _lieKnee = 0.28f;

        [Header("Yemek")]
        [Tooltip("İki lokma arası (sn) ve lokmanın bu sürenin ne kadarı olduğu (0-1).")]
        [SerializeField, Min(0.5f)] private float _bitePeriod = 3.2f;

        [SerializeField, Range(0.05f, 1f)] private float _biteShare = 0.42f;

        [Tooltip("Eldeki yiyeceğin (börek) yarıçapı, boyu ve elin alt ucundan yüksekliği (m).")]
        [SerializeField] private GlassShape _food = new GlassShape(0.027f, 0.15f, 0.042f);

        [Tooltip("Yiyeceğin yatması (derece): iki lokma arası ve ağızda.")]
        [SerializeField] private Vector2 _foodTilt = new Vector2(24f, 74f);

        [Tooltip("Yiyeceğin iki lokma arası, boştaki sol bileğe göre yeri (m).")]
        [SerializeField] private Vector3 _foodRest = new Vector3(0.05f, 0.05f, 0.05f);

        [Tooltip("Bir börek kaç lokma ve son lokmadan önce kalan pay.")]
        [SerializeField, Min(1)] private int _bitesPerFood = 4;

        [SerializeField, Range(0.1f, 1f)] private float _foodLeft = 0.62f;

        [Tooltip("Çiğnerken başın oynaması (derece) ve hızı.")]
        [SerializeField, Min(0f)] private float _chewDegrees = 2.5f;

        [SerializeField, Min(0f)] private float _chewSpeed = 13f;

        [Header("Yaşam (#191)")]
        [SerializeField] private LifeTimes _life = LifeTimes.Default;

        [Tooltip("Çenenin en çok açılması (derece): konuşurken, çiğnerken, ısırırken / içerken.")]
        [SerializeField] private Vector3 _jawDegrees = new Vector3(11f, 6f, 15f);

        public IReadOnlyList<Look> Looks => _looks;

        public LifeTimes Life => _life;

        public Vector3 JawDegrees => _jawDegrees;

        public float WalkClipSpeed => _walkClipSpeed;

        public float RunClipSpeed => _runClipSpeed;

        public float SpeedEase => _speedEase;

        public float PoseEase => _poseEase;

        public float GetUpSeconds => _getUpSeconds;

        public float SeatLift => _seatLift;
        public float SeatedHip => _seatedHip;

        public Vector2 FloorFeet => _floorFeet;

        public SeatActing RestActing => _restActing;

        public float ActingEase => _actingEase;

        public float GestureEase => _gestureEase;

        public float BreathDegrees => _breathDegrees;

        public float BreathSpeed => _breathSpeed;

        public Vector2 GazeLimit => _gazeLimit;

        public float GazeEase => _gazeEase;

        public float TableHandDrift => _tableHandDrift;

        public float HandlingEase => _handlingEase;

        public float HandlingFollow => _handlingFollow;

        public float StrikeSeconds => _strikeSeconds;

        public float TouchSeconds => _touchSeconds;

        public float ArmStretch => _armStretch;

        public float StrikeLunge => _strikeLunge;

        public float TouchLunge => _touchLunge;

        public float PushSpread => _pushSpread;

        public HandPose CockedFist => _cockedFist;

        public HandPose GuardFist => _guardFist;

        public float WindUpLean => _windUpLean;

        public float CrouchDrop => _crouchDrop;

        public float CrouchLean => _crouchLean;

        public float FallSeconds => _fallSeconds;

        public float LieHeight => _lieHeight;

        public float LieArms => _lieArms;

        public float LieKnee => _lieKnee;

        public float BitePeriod => _bitePeriod;

        public float BiteShare => _biteShare;

        public GlassShape Food => _food;

        public Vector2 FoodTilt => _foodTilt;

        public Vector3 FoodRest => _foodRest;

        public int BitesPerFood => _bitesPerFood;

        public float FoodLeft => _foodLeft;

        public float ChewDegrees => _chewDegrees;

        public float ChewSpeed => _chewSpeed;

        /// <summary>Anahtarda görünüş id'si ile renk çeşidini ayıran işaret (<c>student#2</c>).</summary>
        private const char VariantMark = '#';

        /// <summary>Her görünüşün renk çeşidi sayısı (saç, ten, giysi): 0 asıl hali. Modelde az varsa başa döner.</summary>
        public const int Variants = 3;

        /// <summary>
        /// Görünüş anahtarı: id + renk çeşidi. Tek metin olduğu için ağa ayrıca bir şey eklenmez. 0. çeşit yalın id'dir.
        /// </summary>
        public static string Key(string id, int number)
        {
            var variant = (int)((uint)number % Variants);
            return variant == 0 || string.IsNullOrEmpty(id) ? id : id + VariantMark + variant.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>Anahtarın renk çeşidi; işaret yoksa ya da bozuksa 0.</summary>
        public static int VariantOf(string key)
        {
            var mark = key != null ? key.IndexOf(VariantMark) : -1;
            return mark >= 0 && int.TryParse(key.Substring(mark + 1), NumberStyles.None, CultureInfo.InvariantCulture, out var variant) ? variant : 0;
        }

        /// <summary>Anahtarın görünüş id'si (çeşitsiz).</summary>
        public static string IdOf(string key)
        {
            var mark = key != null ? key.IndexOf(VariantMark) : -1;
            return mark >= 0 ? key.Substring(0, mark) : key;
        }

        /// <summary>Id'nin (ya da anahtarın) görünüşü; yoksa <c>null</c>.</summary>
        public Look Find(string key)
        {
            var id = IdOf(key);
            foreach (var look in _looks)
            {
                if (string.Equals(look.Id, id, StringComparison.Ordinal))
                {
                    return look;
                }
            }

            return null;
        }

        /// <summary>
        /// Sıradan bir müşterinin görünüş anahtarı: numaraya göre sabit. Herkes bir kez çıkmadan kimse tekrar etmez;
        /// tekrar edince başka renkte gelir. Sıra her turda ve her oyunda (<paramref name="salt"/>) karışıktır.
        /// </summary>
        public string EverydayLook(int number, int salt = 0)
        {
            var people = new List<string>();
            foreach (var look in _looks)
            {
                if (look.Everyday)
                {
                    people.Add(look.Id);
                }
            }

            if (people.Count == 0)
            {
                return string.Empty;
            }

            var round = (int)((uint)number / (uint)people.Count);
            var index = (int)((uint)number % (uint)people.Count);
            var order = Shuffled(people.Count, round, salt);
            if (people.Count > 2 && round > 0 && order[0] == Shuffled(people.Count, round - 1, salt)[people.Count - 1])
            {
                // Turun son gelen kişisi hemen yeniden gelmesin.
                (order[0], order[1]) = (order[1], order[0]);
            }

            return Key(people[order[index]], round + order[index]);
        }

        private static int[] Shuffled(int count, int round, int salt)
        {
            var order = new int[count];
            for (var i = 0; i < count; i++)
            {
                order[i] = i;
            }

            var random = new System.Random(unchecked((salt * 397) ^ (round * 7919)));
            for (var i = count - 1; i > 0; i--)
            {
                var j = random.Next(i + 1);
                (order[i], order[j]) = (order[j], order[i]);
            }

            return order;
        }

        public Color PlayerTint(int playerId) => Pick(_playerTints, playerId);

        /// <summary>Sıradan müşterinin kıyafet rengi (müşteri numarasına göre sabit).</summary>
        public Color EverydayTint(int number) => Pick(_everydayTints, number);

        private static Color Pick(Color[] tints, int number) =>
            tints == null || tints.Length == 0 ? Color.white : tints[(int)((uint)number % (uint)tints.Length)];
    }
}
