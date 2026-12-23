namespace MrWashee.Shared
{
    /// <summary>
    /// Çalışma anındaki yürüme yüzeyini (NavMesh) yeniden kurar. Mekanın şekli değişince (duvar yıkılıp oda açıldı, docs/26 §3)
    /// çağrılır. <c>Customers</c> uygular (<c>CustomerDirector</c>); yalnızca host.
    /// </summary>
    public interface INavigationRebuild
    {
        /// <summary>Yüzeyi yeniden kurar; kurulduysa <c>true</c>.</summary>
        bool RebuildNavigation();
    }
}
