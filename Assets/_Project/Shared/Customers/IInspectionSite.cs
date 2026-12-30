using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Arkaya bakmak isteyen polisin gezdiği yer (#164, öneri). Alarm sistemi uygular; <c>Customers</c> polisi yürütür ve
    /// burada olanı sorar. Yalnızca host.
    /// </summary>
    public interface IInspectionSite
    {
        /// <summary>Tezgaha geldikten kaç saniye sonra ister.</summary>
        float AskDelaySeconds { get; }

        /// <summary>Her durakta kaç saniye bakar.</summary>
        float LookSeconds { get; }

        /// <summary>Durak sayısı. <see cref="Ask"/>'ten sonra tur bitene kadar değişmez.</summary>
        int PointCount { get; }

        Vector3 PointAt(int index);

        /// <summary>Durakta dönüp bakılan yer.</summary>
        Vector3 FocusAt(int index);

        /// <summary>Polis arkaya bakmak istedi.</summary>
        /// <returns>Söylediği cümlenin anahtarı (<c>Customers</c> tablosu).</returns>
        string Ask();

        /// <summary>İstedikten <paramref name="waitedSeconds"/> saniye sonra içeri yürüyebilir mi (ekibin hazırlanma süresi).</summary>
        bool MayEnter(float waitedSeconds);

        /// <summary>Durağa baktı. Açıktaysa şüphe yazılır.</summary>
        string Look(int index);

        /// <summary>Son duraktan sonra söylediği; hiçbir şey bulamadıysa utanır ve şüphe düşer.</summary>
        string Verdict();

        /// <summary>
        /// Son duraktan sonra: odayı bulamadı, perdenin arkasına hiç geçmedi mi? O zaman perdeye değil tezgaha döner (dolap ona
        /// kendiliğinden açılmasın).
        /// </summary>
        bool StayedOutside => false;

        /// <summary>Gazinodan çıktı; örtüler açılabilir.</summary>
        void Finish();

        /// <summary>Tur yarıda kaldı (kovuldu, dövüldü, gün bitti).</summary>
        void Cancel();
    }
}
