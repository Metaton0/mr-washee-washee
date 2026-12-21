using System;
using System.Collections.Generic;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bir oyuncunun kırdığı eşya (gün sonu ödül ekranı, docs/27). <see cref="PropBroken"/>'a ek olarak, yalnızca kıranı
    /// bilinen kırılmalarda yayınlanır (NPC'nin tek başına kırdığı eşya sayılmaz). Host yayınlar.
    /// </summary>
    public readonly struct PropBrokenBy : IGameEvent
    {
        public int PropId { get; }

        public PlayerId Player { get; }

        /// <summary>Gün sonu tamir bedeli (₺), <see cref="PropBroken.RepairCost"/> ile aynı.</summary>
        public int RepairCost { get; }

        public PropBrokenBy(int propId, PlayerId player, int repairCost)
        {
            PropId = propId;
            Player = player;
            RepairCost = repairCost;
        }
    }

    /// <summary>Bir oyuncunun yere serdiği NPC (docs/27). Host yayınlar.</summary>
    public readonly struct NpcKnockedDownBy : IGameEvent
    {
        /// <summary><see cref="BrawlAreas.NpcKey"/> biçiminde NPC anahtarı.</summary>
        public string NpcKey { get; }

        public PlayerId Player { get; }

        public NpcKnockedDownBy(string npcKey, PlayerId player)
        {
            NpcKey = npcKey;
            Player = player;
        }
    }

    /// <summary>Bir oyuncunun dışarı attığı NPC (son tutan ya da son vuran, docs/27). <see cref="ThrownOut"/>'a ek. Host yayınlar.</summary>
    public readonly struct NpcThrownOutBy : IGameEvent
    {
        public string NpcKey { get; }

        public PlayerId Player { get; }

        public NpcThrownOutBy(string npcKey, PlayerId player)
        {
            NpcKey = npcKey;
            Player = player;
        }
    }

    /// <summary>Gün sonu ödül ekranındaki bir ödül: sabit metin id'si, kazanan ve sayısı.</summary>
    public readonly struct AwardResult : IEquatable<AwardResult>
    {
        /// <summary>Sabit metin id (ör. <c>award.breaker</c>); metni <c>Ledger</c> tablosunda.</summary>
        public string AwardId { get; }

        public PlayerId Player { get; }

        public int Value { get; }

        public AwardResult(string awardId, PlayerId player, int value)
        {
            AwardId = awardId;
            Player = player;
            Value = value;
        }

        public bool Equals(AwardResult other) =>
            string.Equals(AwardId, other.AwardId, StringComparison.Ordinal) && Player.Equals(other.Player) && Value == other.Value;

        public override bool Equals(object obj) => obj is AwardResult other && Equals(other);

        public override int GetHashCode() => (AwardId != null ? StringComparer.Ordinal.GetHashCode(AwardId) : 0) ^ Player.GetHashCode() ^ Value;

        public override string ToString() => AwardId + ":" + Player + "=" + Value;
    }

    /// <summary>
    /// Gün sonu ödülleri hazır (docs/27). Host hesaplar ve kendi yolunda yayınlar; oturum istemcilere iletir.
    /// Ekran hesap defterinin üstünde açılır.
    /// </summary>
    public readonly struct DayAwardsReady : IGameEvent
    {
        public int DayNumber { get; }

        /// <summary>Manşet metninin anahtarı (<c>Ledger</c> tablosu, ör. <c>ledger.headline.gang_won</c>).</summary>
        public string HeadlineKey { get; }

        /// <summary>Ekrandaki sırayla ödüller (ilki MVP).</summary>
        public IReadOnlyList<AwardResult> Awards { get; }

        public DayAwardsReady(int dayNumber, string headlineKey, IReadOnlyList<AwardResult> awards)
        {
            DayNumber = dayNumber;
            HeadlineKey = headlineKey;
            Awards = awards ?? Array.Empty<AwardResult>();
        }
    }

    /// <summary>Host ödül ekranını geçti; herkeste kapanır (docs/27). Oturum istemcilere iletir.</summary>
    public readonly struct DayAwardsDismissed : IGameEvent
    {
        public int DayNumber { get; }

        public DayAwardsDismissed(int dayNumber)
        {
            DayNumber = dayNumber;
        }
    }
}
