namespace MrWashee.Player
{
    /// <summary>Tutma kuralları: tutulabilir mi, ne zaman düşer, sahiplik ne zaman host'a döner. Düz C#, test edilir.</summary>
    public static class GrabRules
    {
        /// <summary>Eşya tutulabilir mi? Başkası tutuyorsa ya da çok ağırsa hayır.</summary>
        public static bool CanGrab(float mass, float maxMass, bool heldByOther)
        {
            return !heldByOther && mass > 0f && mass <= maxMass;
        }

        /// <summary>Eşya elde duracağı yerden (<see cref="HoldRules.ItemPose"/>) çok uzaklaştıysa (bir şeye takıldı) elden düşer.</summary>
        public static bool ShouldDrop(float distanceFromHands, float breakDistance)
        {
            return distanceFromHands > breakDistance;
        }

        /// <summary>
        /// Tutan oyuncu ile eşya arasındaki çarpışma tutarken kapalıdır (eşya oyuncuyu taşıyamasın). Bırakılınca
        /// eşya oyuncudan açılınca ya da süre dolunca geri açılır; hâlâ tutuluyorsa hiç açılmaz.
        /// </summary>
        public static bool ShouldRestoreHolderCollision(bool stillHeld, float secondsSinceRelease, bool separated, float restoreTime)
        {
            if (stillHeld)
            {
                return false;
            }

            return separated || secondsSinceRelease >= restoreTime;
        }

        /// <summary>
        /// Bırakılan/fırlatılan eşyanın sahipliği host'a dönsün mü? En erken <see cref="GrabSettings.OwnershipMinTime"/>
        /// sonra, eşya durduysa döner; durmasa da <see cref="GrabSettings.OwnershipReturnTime"/> dolunca döner.
        /// </summary>
        public static bool ShouldReturnOwnership(float secondsSinceRelease, float speed, GrabSettings settings)
        {
            if (secondsSinceRelease >= settings.OwnershipReturnTime)
            {
                return true;
            }

            return secondsSinceRelease >= settings.OwnershipMinTime && speed <= settings.RestSpeed;
        }
    }
}
