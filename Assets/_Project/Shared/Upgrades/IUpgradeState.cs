using System;

namespace MrWashee.Shared
{
    /// <summary>
    /// Alınmış geliştirmeler (docs/10 "Geliştirmeler"). <c>Upgrades</c> uygular; host'ta ve istemcide aynı listeyi
    /// gösterir. Diğer sistemler (ör. <c>Cctv</c> monitörü) yalnızca sorar.
    /// </summary>
    public interface IUpgradeState
    {
        /// <summary>Bu geliştirme alınmış mı (sabit metin id, <see cref="UpgradeIds"/>).</summary>
        bool Owns(string upgradeId);

        /// <summary>Alınanlar değişti (satın alma ya da kayıttan yükleme).</summary>
        event Action Changed;
    }
}
