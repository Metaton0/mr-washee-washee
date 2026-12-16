using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Kırılabilir bir eşya kırıldı (host karar verir, [docs/13](../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)).
    /// <see cref="TypeId"/> sabit metin id'dir (ör. <c>bottle</c>); <see cref="RepairCost"/> gün sonu tamir bedeline eklenir.
    /// </summary>
    public readonly struct PropBroken : IGameEvent
    {
        /// <summary>Eşyanın ağ kimliği (yalnızca o oturum için).</summary>
        public int PropId { get; }

        public string TypeId { get; }

        /// <summary>Tamir bedeli (₺).</summary>
        public int RepairCost { get; }

        /// <summary>Kırıldığı yer (dünya konumu).</summary>
        public Vector3 Position { get; }

        public PropBroken(int propId, string typeId, int repairCost, Vector3 position)
        {
            PropId = propId;
            TypeId = typeId ?? string.Empty;
            RepairCost = repairCost < 0 ? 0 : repairCost;
            Position = position;
        }
    }

    /// <summary>
    /// Gün sonunda o gün kırılanların toplam tamir bedeli (host). Hesap ekranındaki "Tamir" satırı bundan gelir;
    /// parayı kasadan düşmek Economy'nin işidir.
    /// </summary>
    public readonly struct RepairBillReady : IGameEvent
    {
        public int DayNumber { get; }

        public int Total { get; }

        /// <summary>O gün kırılan eşya sayısı.</summary>
        public int BrokenCount { get; }

        public RepairBillReady(int dayNumber, int total, int brokenCount)
        {
            DayNumber = dayNumber;
            Total = total < 0 ? 0 : total;
            BrokenCount = brokenCount < 0 ? 0 : brokenCount;
        }
    }
}
