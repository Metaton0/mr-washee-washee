using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Roles;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Gang
{
    /// <summary>Çetenin bütün sayıları (docs/10 "Çete (GangConfig)", başlangıç değerleri öneri).</summary>
    [CreateAssetMenu(fileName = "GangConfig", menuName = "MrWashee/Gang/Gang Config")]
    public sealed class GangConfig : ScriptableObject
    {
        [Tooltip("Sabit metin id; kayıtta bu durur, sonradan değiştirme.")]
        [SerializeField] private string _encounterId = "day3_harac";

        [Tooltip("Çetenin geldiği gün.")]
        [Min(1)] [SerializeField] private int _day = 3;

        [Tooltip("DayEventTriggered olay kimliği. Zamanı (açılıştan ~4 dk) o günün DayDefinition'ı verir.")]
        [SerializeField] private string _arrivalEventId = "gang_arrives";

        [Tooltip("Çetecinin sabit tip id'si (ThrownOut / BrawlHappened içinde).")]
        [SerializeField] private string _memberTypeId = "gang";

        [Tooltip("Haraç (₺, 5 oyuncu). Oyuncu sayısı çarpanı PlayerScalingConfig'ten.")]
        [Min(0)] [SerializeField] private int _harac = 800;

        [Tooltip("Kavga kaybedilince alınan para (₺, 5 oyuncu).")]
        [Min(0)] [SerializeField] private int _fightLossTake = 1200;

        [Tooltip("Liderin karar için beklediği süre (sn); dolarsa ödeme reddedilmiş sayılır (docs/11).")]
        [Min(0f)] [SerializeField] private float _decisionSeconds = 30f;

        [Tooltip("Kavga süre sınırı (sn); dolarsa kavga kaybedilir.")]
        [Min(0f)] [SerializeField] private float _fightTimeLimitSeconds = 90f;

        [Tooltip("Yere düşen oyuncunun yerde kaldığı süre (sn, docs/13).")]
        [Min(0.1f)] [SerializeField] private float _playerDownSeconds = 3f;

        [Tooltip("Öneri: oyuncu kaç çeteci vuruşunda yere düşer.")]
        [Min(1)] [SerializeField] private int _hitsToKnockDownPlayer = 3;

        [Tooltip("Öneri: herkes aynı anda yere düşünce kavga kaç kez bitmez, oyuncular kalkıp sürdürür.")]
        [Min(0)] [SerializeField] private int _standUpChances = 2;

        [Tooltip("Öneri: bir çeteci kaç kez dışarı atılınca pes eder (1 = hemen).")]
        [Min(1)] [SerializeField] private int _throwOutsToBeat = 2;

        [Tooltip("Oyuncu sayısına göre haraç çarpanı ve çeteci sayısı (Roles).")]
        [SerializeField] private PlayerScalingConfig _playerScaling;

        [Header("Çeteci davranışı (öneri)")]
        [Tooltip("Çetecinin vurabildiği mesafe (m).")]
        [Min(0.1f)] [SerializeField] private float _attackRange = 1.4f;

        [Tooltip("İki vuruş arası (sn).")]
        [Min(0.1f)] [SerializeField] private float _attackCooldownSeconds = 1.2f;

        [Tooltip("Çeteci yumruğa başladıktan kaç sn sonra vuruş iner (oyuncu bu arada kaçabilir ya da vurup kesebilir).")]
        [Min(0f)] [SerializeField] private float _windupSeconds = 0.45f;

        [Tooltip("Vuruş inerken oyuncu menzilin bu kadar dışındaysa ıskalar (m).")]
        [Min(0f)] [SerializeField] private float _missMargin = 0.3f;

        [Tooltip("Yumruğun oyuncuda değdiği yer: zeminden yüksekliği ve gövdenin ortasından çeteciye doğru uzaklığı (m).")]
        [SerializeField] private Vector2 _punchPoint = new Vector2(1.35f, 0.25f);

        [Tooltip("Çeteci hedefine bu hızla döner (derece/sn).")]
        [Min(1f)] [SerializeField] private float _turnSpeed = 540f;

        [Tooltip("Vurulan oyuncunun geri itilme hızı (m/sn).")]
        [Min(0f)] [SerializeField] private float _hitKnockbackSpeed = 5f;

        [Tooltip("Dışarı atılıp geri dönen çeteci bu kadar hızlanır (çarpan).")]
        [Min(1f)] [SerializeField] private float _comebackSpeedMultiplier = 1.35f;

        [Tooltip("Hedefi yeniden seçme aralığı (sn).")]
        [Min(0.05f)] [SerializeField] private float _retargetSeconds = 0.5f;

        [Tooltip("Karşılaşma bitince çetenin mekandan çıkıp kaybolma süresi (sn).")]
        [Min(0f)] [SerializeField] private float _leaveSeconds = 6f;

        [Tooltip("Lider kapıdan tezgaha bu sürede varamazsa (yolu kapalı) sözünü olduğu yerden söyler (sn).")]
        [Min(0f)] [SerializeField] private float _leaderWalkSeconds = 10f;

        [Tooltip("Çete sokakta yan yana bu arayla doğar (m).")]
        [Min(0f)] [SerializeField] private float _entranceGap = 0.8f;

        [Header("Makine devirme (öneri, docs/11)")]
        [Tooltip("Kavga başladıktan kaç sn sonra bir çeteci ilk makineyi devirmeye gider.")]
        [Min(0f)] [SerializeField] private float _firstKnockDelaySeconds = 12f;

        [Tooltip("Bir devirmeden sonra sıradakine kadar bekleme (sn).")]
        [Min(0f)] [SerializeField] private float _knockIntervalSeconds = 25f;

        [Tooltip("Bir kavgada en fazla kaç makine devrilir (0 = hiç).")]
        [Min(0)] [SerializeField] private int _maxKnocksPerFight = 2;

        [Tooltip("Görevi alan çeteci bu sürede makineye varamazsa vazgeçer (sn).")]
        [Min(1f)] [SerializeField] private float _knockJobTimeoutSeconds = 15f;

        [Tooltip("Çetecinin makineye vurmak için durduğu yer: önünde, kolunun tam uzandığı uzaklık (m, makinenin merkezine).")]
        [Min(0.1f)] [SerializeField] private float _machineStand = 0.95f;

        [Tooltip("Makinenin önünde müşteri duruyorsa bu kadar yanından vurur (m).")]
        [Min(0f)] [SerializeField] private float _machineSide = 0.6f;

        [Tooltip("Yolu kapanırsa makineye en fazla bu uzaklıktan vurur (m, merkeze).")]
        [Min(0.1f)] [SerializeField] private float _knockRange = 1.25f;

        [Tooltip("Makinenin ön yüzünün merkeze uzaklığı ve yarı eni (m); yumruğun yüksekliği (m).")]
        [SerializeField] private Vector2 _machineFront = new Vector2(0.4f, 0.25f);

        [Min(0f)] [SerializeField] private float _machinePunchHeight = 1.15f;

        [Tooltip("Makine yerlerinin sahnedeki ad öneki (Venue: MachineSlot_1..N, makine sırası N-1).")]
        [SerializeField] private string _machineSlotPrefix = "MachineSlot_";

        public PlayerScalingConfig PlayerScaling => _playerScaling;

        public float MachineStand => _machineStand;

        public float MachineSide => _machineSide;

        public float KnockRange => _knockRange;

        public Vector2 MachineFront => _machineFront;

        public float MachinePunchHeight => _machinePunchHeight;

        public string MachineSlotPrefix => _machineSlotPrefix;

        public GangWreckSettings WreckSettings =>
            new GangWreckSettings(_firstKnockDelaySeconds, _knockIntervalSeconds, _maxKnocksPerFight, _knockJobTimeoutSeconds);

        public float LeaveSeconds => _leaveSeconds;

        public float LeaderWalkSeconds => _leaderWalkSeconds;

        public float EntranceGap => _entranceGap;

        public float AttackRange => _attackRange;

        public float AttackCooldownSeconds => _attackCooldownSeconds;

        public float WindupSeconds => _windupSeconds;

        public float ComebackSpeedMultiplier => _comebackSpeedMultiplier;

        public float MissMargin => _missMargin;

        public Vector2 PunchPoint => _punchPoint;

        public float TurnSpeed => _turnSpeed;

        public float HitKnockbackSpeed => _hitKnockbackSpeed;

        public float RetargetSeconds => _retargetSeconds;

        public GangSettings Settings => new GangSettings(_encounterId, _day, _arrivalEventId, _memberTypeId, _harac,
            _fightLossTake, _decisionSeconds, _fightTimeLimitSeconds, _playerDownSeconds, _hitsToKnockDownPlayer,
            _standUpChances, _throwOutsToBeat);

        /// <summary>Oyuncu sayısına göre ölçek; <see cref="PlayerScaling"/> yoksa ×1, 3 çeteci.</summary>
        public GangScale ScaleFor(int playerCount)
        {
            if (_playerScaling == null)
            {
                return new GangScale(1f, 3);
            }

            var row = _playerScaling.For(playerCount);
            return new GangScale(row.ExtortionBase, row.GangMembers);
        }

        /// <summary>Host: çeteyi kurar.</summary>
        public GangDirector CreateDirector(EventBus bus, Treasury treasury, Func<IReadOnlyCollection<PlayerId>> players) =>
            new GangDirector(Settings, bus, treasury, players, ScaleFor);
    }
}
