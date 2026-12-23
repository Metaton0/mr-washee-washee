namespace MrWashee.Customers
{
    /// <summary>
    /// Müşterinin durumu (docs/11 ortak durum makinesi): Gel → Tezgaha yürü → Sırada bekle → Yönlendirilmeyi bekle
    /// → Hedef → Çık. "Konuş" adımı kapı sistemine (#12) aittir; burada sıranın başındaki bekleme içindedir.
    /// </summary>
    public enum CustomerState
    {
        /// <summary>Kapıdan girdi, sıradaki yerine yürüyor ya da sırada bekliyor (başta: yönlendirilmeyi bekler).</summary>
        InQueue = 0,
        /// <summary>Yönlendirildi, hedefe (makine / masa) yürüyor.</summary>
        ToDestination = 1,
        /// <summary>Hedefte hizmet alıyor (yıkama / masada oyun).</summary>
        AtDestination = 2,
        /// <summary>Çıkışa yürüyor.</summary>
        Leaving = 3,
        /// <summary>Mekandan çıktı; ağdan kaldırılır.</summary>
        Gone = 4,
        /// <summary>Israrcı: ikinci kez reddedildi, gitmiyor; perdeye yürüyüp orada oyalanır (docs/11). Sabrı bitince gider.</summary>
        Lingering = 5,
        /// <summary>Arkaya bakmak isteyen polis: tezgahın yanında izin bekler, sonra gazinoyu gezer (#164, <see cref="InspectionTour"/>).</summary>
        Inspecting = 6,
    }

    /// <summary>Müşterinin yürüdüğü yer.</summary>
    public enum CustomerTargetKind
    {
        /// <summary>Tezgah önündeki sıranın <c>Index</c>. yeri (0 = tezgah).</summary>
        QueueSlot = 0,
        /// <summary><c>Index</c>. makine yeri.</summary>
        Machine = 1,
        /// <summary><c>Index</c>. gazino koltuğu.</summary>
        Seat = 2,
        /// <summary>Sokak (çıkış).</summary>
        Exit = 3,
        /// <summary>Perde önü (ısrarcının oyalandığı yer).</summary>
        Curtain = 4,
        /// <summary>Tezgahın yanı (izin bekleyen polis).</summary>
        CounterSide = 5,
        /// <summary>Gazino turunun <c>Index</c>. durağı.</summary>
        Inspection = 6,
    }

    /// <summary>Müşterinin şu anki hedefi.</summary>
    public readonly struct CustomerTarget
    {
        public CustomerTargetKind Kind { get; }

        public int Index { get; }

        public CustomerTarget(CustomerTargetKind kind, int index)
        {
            Kind = kind;
            Index = index;
        }

        public bool Equals(CustomerTarget other) => Kind == other.Kind && Index == other.Index;

        public override string ToString() => Kind + "#" + Index;
    }
}
