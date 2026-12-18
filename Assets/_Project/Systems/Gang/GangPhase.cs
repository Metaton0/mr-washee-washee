namespace MrWashee.Gang
{
    /// <summary>Çete karşılaşmasının aşaması. Sayılar sabittir (ağda bu gider).</summary>
    public enum GangPhase : byte
    {
        /// <summary>Çete yok.</summary>
        Idle = 0,
        /// <summary>Lider tezgahta, ekip "Öde" / "Defol" kararını veriyor.</summary>
        Deciding = 1,
        /// <summary>Kavga sürüyor.</summary>
        Fighting = 2,
        /// <summary>Karşılaşma bitti (<c>GangResolved</c>), çete gidiyor.</summary>
        Done = 3,
    }
}
