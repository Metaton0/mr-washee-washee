using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Aklama ve kasa sayıları ([docs/10](../../../../../docs/10-denge.md#çamaşır-makineleri-ve-aklama-machineconfig-launderingconfig)).
    /// Başlangıç değerleri docs/10'dan (öneri); ayar burada yapılır, kodda sayı yoktur. Yük süresi makinenin yıkama
    /// süresidir (<c>MachineConfig</c>).
    /// </summary>
    [CreateAssetMenu(fileName = "LaunderingConfig", menuName = "MrWashee/Laundering/Laundering Config")]
    public sealed class LaunderingConfig : ScriptableObject
    {
        [Tooltip("Bir aklama yükünün en fazla tutarı (₺, kirli → temiz).")]
        [Min(1)] [SerializeField] private int _maxLoadAmount = 150;

        [Tooltip("Aynı anda şüphesiz dönebilecek yük sayısı. Üstündeki her yeni yük şüphe getirir (miktar SuspicionConfig'te).")]
        [Min(0)] [SerializeField] private int _safeConcurrentLoads = 2;

        [Tooltip("Barmen boş kasiyerin yerine aklarsa yük süresi çarpanı.")]
        [Min(1f)] [SerializeField] private float _standInSlowdown = 1.5f;

        [Tooltip("Kasiyer yoksa gün sonunda kirli paranın kendiliğinden temize geçen payı (0-1).")]
        [Range(0f, 1f)] [SerializeField] private float _autoLaunderShare = 0.85f;

        [Tooltip("Öneri: kasiyerin nakite çevirdiği her fiş için komisyon (₺, kirli).")]
        [Min(0)] [SerializeField] private int _cashOutCommission = 10;

        [Tooltip("Öneri: çıkan müşterinin fişi kasada kaç saniye bekler.")]
        [Min(1f)] [SerializeField] private float _cashOutTicketSeconds = 30f;

        [Header("Para çuvalı (docs/04)")]
        [Tooltip("Kasadan alınan çuval (ağ prefab'ı).")]
        [SerializeField] private MoneySack _sackPrefab;

        [Tooltip("Öneri: kasiyerin çuvalı doldurma süresi (sn). Başkası _standInSlowdown kat uzun doldurur.")]
        [Min(0.1f)] [SerializeField] private float _sackFillSeconds = 0.8f;

        [Tooltip("Öneri: elden çıkan çuval boş makineye bu kadar yaklaşırsa içine girer (m).")]
        [Min(0.1f)] [SerializeField] private float _sackIntakeDistance = 1.2f;

        [Tooltip("Öneri: çuval elden çıktıktan sonra kaç saniye makineye girebilir. Yerde unutulan çuval kendiliğinden girmez.")]
        [Min(0.1f)] [SerializeField] private float _sackThrowSeconds = 2f;

        [Tooltip("Polis bu kadar yakındaki, önü açık çuvalı görür (m).")]
        [Min(0f)] [SerializeField] private float _copSeeDistance = 4f;

        [Tooltip("Makinenin camında dönen banknotlar.")]
        [SerializeField] private Material _noteMaterial;

        [Tooltip("Makinenin camındaki köpük.")]
        [SerializeField] private Material _foamMaterial;

        [Header("Makine kapağı (yalnızca görünüş)")]
        [Tooltip("Çamaşır makinesi modellerinin kapaksız gövdesi ve kapağı (Venue/Art/Kit/~Source/kit_washer_door.py).")]
        [SerializeField] private WasherDoorModel[] _washerDoors = new WasherDoorModel[0];

        [Tooltip("Açık kapağın açısı (derece).")]
        [Range(10f, 170f)] [SerializeField] private float _doorOpenAngle = 110f;

        [Tooltip("Kapağın açılma ve kapanma süresi (sn).")]
        [Min(0.01f)] [SerializeField] private float _doorSeconds = 0.25f;

        [Tooltip("Para çuvalı boş makineye bu kadar yaklaşınca kapak açılır (m).")]
        [Min(0f)] [SerializeField] private float _doorOpenDistance = 2.5f;

        public System.Collections.Generic.IReadOnlyList<WasherDoorModel> WasherDoors => _washerDoors;
        public float DoorOpenAngle => _doorOpenAngle;
        public float DoorSeconds => _doorSeconds;
        public float DoorOpenDistance => _doorOpenDistance;

        public MoneySack SackPrefab => _sackPrefab;
        public float SackFillSeconds => _sackFillSeconds;
        public float SackIntakeDistance => _sackIntakeDistance;
        public float SackThrowSeconds => _sackThrowSeconds;
        public float CopSeeDistance => _copSeeDistance;
        public Material NoteMaterial => _noteMaterial;
        public Material FoamMaterial => _foamMaterial;

        public int MaxLoadAmount => _maxLoadAmount;
        public int SafeConcurrentLoads => _safeConcurrentLoads;
        public float StandInSlowdown => _standInSlowdown;
        public float AutoLaunderShare => _autoLaunderShare;
        public int CashOutCommission => _cashOutCommission;
        public float CashOutTicketSeconds => _cashOutTicketSeconds;

        public LaunderingRules CreateRules() => new LaunderingRules(_maxLoadAmount, _safeConcurrentLoads, _standInSlowdown,
            _autoLaunderShare, _cashOutCommission, _cashOutTicketSeconds, _sackFillSeconds);
    }
}
