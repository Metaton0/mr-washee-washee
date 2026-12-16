namespace MrWashee.Shared
{
    /// <summary>
    /// Müşteri olmayan bir NPC'nin (ör. çeteci) kimliği. <c>Combat</c>, <c>CustomerAgent</c>'ı olmayan bir bedene
    /// vurunca ya da onu dışarı atınca olaylardaki id ve tip id'yi buradan alır (<see cref="ThrownOut"/>, <see cref="BrawlHappened"/>).
    /// </summary>
    public interface INpcIdentity
    {
        /// <summary>Oturum içinde tekil id (ör. FishNet <c>ObjectId</c>). Müşteri id'leriyle karışmaz, tip id'siyle birlikte okunur.</summary>
        int NpcId { get; }

        /// <summary>Sabit metin tip id'si (ör. <c>gang</c>).</summary>
        string TypeId { get; }
    }
}
