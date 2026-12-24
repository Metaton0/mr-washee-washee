using System;
using MrWashee.Characters;
using TMPro;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Canlı sokağın bütün sayıları (#191). Görünüş ayarıdır: oyunun dengesine (para, şüphe) girmez.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Street Life Config", fileName = "StreetLifeConfig")]
    public sealed class StreetLifeConfig : ScriptableObject
    {
        [Serializable]
        public sealed class LightLook
        {
            [Tooltip("Farın parlaklığı.")]
            [ColorUsage(false, true)] public Color head = new Color(1.0f, 0.92f, 0.74f) * 0.9f;

            [Tooltip("Stop lambası: seyir ve fren.")]
            [ColorUsage(false, true)] public Color tail = new Color(0.55f, 0.03f, 0.02f) * 0.35f;
            [ColorUsage(false, true)] public Color brake = new Color(1.0f, 0.06f, 0.03f) * 2.6f;

            [Tooltip("Yanmayan trafik ışığının kalan parlaklığı (oran).")]
            [Range(0f, 1f)] public float signalOff = 0.03f;
        }

        [SerializeField] private TrafficTuning _traffic = new TrafficTuning();
        [SerializeField] private PedestrianTuning _pedestrians = new PedestrianTuning();
        [SerializeField] private CarKind[] _cars = new CarKind[0];

        [Tooltip("Araç listesiyle aynı sırada; kurulum scripti bağlar.")]
        [SerializeField] private StreetVehicle[] _vehicles = new StreetVehicle[0];
        [SerializeField] private StreetPedestrian _pedestrian;
        [SerializeField] private LightLook _lights = new LightLook();

        [Tooltip("Yayaların görünüşleri (CharacterSet id'leri).")]
        [SerializeField] private string[] _looks = { "retired_uncle", "student", "housewife", "suit_clerk", "tracksuit_youth", "neighbour",
            "aunt", "mechanic", "jogger", "rocker", "office_woman", "hipster", "tourist", "curly_woman" };

        [Tooltip("Telefona bakan sağ el; bilek başa göre (m).")]
        [SerializeField] private HandPose _phoneHand = new HandPose(new Vector3(0.08f, -0.36f, 0.27f), new Vector3(-0.35f, 0.75f, 0.55f), new Vector3(-0.1f, 0.6f, -0.8f), 0.5f);

        [Tooltip("Telefona bakarken başın eğilmesi (derece).")]
        [SerializeField, Range(0f, 45f)] private float _phoneNod = 20f;

        [Tooltip("Telefonun bileğe göre yeri: x yan, y avuç, z parmak yönü (m).")]
        [SerializeField] private Vector3 _phoneOffset = new Vector3(0f, 0.028f, 0.09f);

        [Tooltip("Bankta otururken dizde duran sağ el (kişiye göre, m).")]
        [SerializeField] private HandPose _lapHand = new HandPose(new Vector3(0.13f, 0.64f, 0.27f), new Vector3(-0.25f, -0.1f, 0.95f), new Vector3(0f, -1f, -0.05f), 0.25f);

        [Tooltip("Sohbet edenlerin el hareketleri.")]
        [SerializeField] private TalkMoves _talk = new TalkMoves();

        [Header("Selamlaşma (öneri, #191)")]
        [Tooltip("E ile selam verilen yayanın cümleleri (Dialogue tablosu).")]
        [SerializeField] private string[] _greetings = Array.Empty<string>();

        [Tooltip("Durup konuşma süresi (sn).")]
        [SerializeField, Min(0.5f)] private float _greetSeconds = 3.5f;

        [Tooltip("Nişangâh yayaya bu kadar (m) yakınsa tutar.")]
        [SerializeField, Range(0.1f, 0.8f)] private float _aimRadius = 0.32f;
        [SerializeField] private TMP_FontAsset _speechFont;
        [SerializeField] private Material _speechBubble;
        [SerializeField, Min(0.5f)] private float _speechHeight = 2.25f;
        [SerializeField, Min(0f)] private float _speechAboveHead = 0.7f;
        [SerializeField, Min(0.5f)] private float _speechSize = 2.2f;

        [Tooltip("Hızlanma ve frende gövdenin öne-arkaya yatması (derece, m/sn² başına) ve sınırı.")]
        [SerializeField, Range(0f, 2f)] private float _bodyPitch = 0.55f;
        [SerializeField, Range(0f, 6f)] private float _maxBodyPitch = 1.8f;

        [Tooltip("Başlangıçta sokağın dolması için ileri sarılan süre (sn).")]
        [SerializeField, Min(0f)] private float _warmSeconds = 40f;

        [Tooltip("Bir karede en çok ilerlenen süre (sn); takılan karede araç zıplamaz.")]
        [SerializeField, Range(0.02f, 0.2f)] private float _maxStep = 0.1f;

        [Tooltip("Sahnedeki insanların (oyuncu, NPC) yeniden arandığı süre (sn).")]
        [SerializeField, Min(0.1f)] private float _scanSeconds = 0.5f;

        [Tooltip("İnsanın yoldaki yarıçapı (m).")]
        [SerializeField, Min(0.1f)] private float _personRadius = 0.32f;

        [Tooltip("Kamera kapıdan bu kadar içerideyken (z, m) sokak uyur ve gizlenir.")]
        [SerializeField, Min(1f)] private float _sleepDepth = 15f;

        [Tooltip("Yerde yatan birini görünce yayaların yeniden irkilme arası (sn).")]
        [SerializeField, Min(1f)] private float _downAlarmSeconds = 7f;

        [Tooltip("Motor sesi: dururken ve seyirde perde, ses.")]
        [SerializeField] private Vector2 _enginePitch = new Vector2(0.75f, 1.35f);
        [SerializeField] private Vector2 _engineVolume = new Vector2(0.12f, 0.3f);

        public TrafficTuning Traffic => _traffic;
        public PedestrianTuning Pedestrians => _pedestrians;
        public CarKind[] Cars => _cars;
        public StreetVehicle[] Vehicles => _vehicles;
        public StreetPedestrian Pedestrian => _pedestrian;
        public LightLook Lights => _lights;
        public string[] Looks => _looks;
        public HandPose PhoneHand => _phoneHand;
        public float PhoneNod => _phoneNod;
        public Vector3 PhoneOffset => _phoneOffset;
        public HandPose LapHand => _lapHand;
        public TalkMoves Talk => _talk;
        public string[] Greetings => _greetings;
        public float GreetSeconds => _greetSeconds;
        public float AimRadius => _aimRadius;
        public TMP_FontAsset SpeechFont => _speechFont;
        public Material SpeechBubble => _speechBubble;
        /// <summary>Balon başın en çok bu kadar üstünde: oturanda aşağı iner.</summary>
        public float SpeechAboveHead => _speechAboveHead;

        public float SpeechHeight => _speechHeight;
        public float SpeechSize => _speechSize;
        public float BodyPitch => _bodyPitch;
        public float MaxBodyPitch => _maxBodyPitch;
        public float WarmSeconds => _warmSeconds;
        public float MaxStep => _maxStep;
        public float ScanSeconds => _scanSeconds;
        public float PersonRadius => _personRadius;
        public float SleepDepth => _sleepDepth;
        public float DownAlarmSeconds => _downAlarmSeconds;
        public Vector2 EnginePitch => _enginePitch;
        public Vector2 EngineVolume => _engineVolume;

        /// <summary>Kurulum scripti ilk kez doldurur: ölçüler araç modellerinden.</summary>
        public void SetCars(CarKind[] cars) => _cars = cars;

        public void SetPrefabs(StreetVehicle[] vehicles, StreetPedestrian pedestrian)
        {
            _vehicles = vehicles;
            _pedestrian = pedestrian;
        }
    }
}
