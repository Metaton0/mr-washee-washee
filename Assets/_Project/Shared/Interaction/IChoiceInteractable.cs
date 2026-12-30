using System.Collections.Generic;

namespace MrWashee.Shared
{
    /// <summary>Seçenekli etkileşimde ekrana çıkan tek satır.</summary>
    public readonly struct InteractionChoice
    {
        /// <param name="id">Host'a giden sabit seçenek numarası.</param>
        /// <param name="textKey">Satırın metni (<c>UI</c> tablosu).</param>
        /// <param name="enabled">Kapalı seçenek görünür ama seçilemez; neden kapalı olduğunu metni söyler.</param>
        public InteractionChoice(int id, string textKey, bool enabled = true)
        {
            Id = id;
            TextKey = textKey ?? string.Empty;
            Enabled = enabled;
        }

        public int Id { get; }

        public string TextKey { get; }

        public bool Enabled { get; }
    }

    /// <summary>
    /// E'ye basınca tek iş yapmak yerine seçenek listesi açan nesne (docs/21; ör. tezgahtaki müşteri). Listeyi oyuncunun kendi
    /// makinesi gösterir, seçim host'a gider. Liste boşsa nesne sıradan <see cref="IInteractable"/> gibi davranır.
    /// </summary>
    public interface IChoiceInteractable : IInteractable
    {
        /// <summary>Şu anki seçenekler, ekrandaki sırayla. Ağdan gelen durumdan üretilir (istemcide de çağrılır); listeyi temizleyip doldurur.</summary>
        void GetChoices(PlayerId actor, List<InteractionChoice> choices);

        /// <summary>Seçimi uygular. Yalnızca host çağırır; artık geçerli olmayan seçim yok sayılır.</summary>
        void Choose(PlayerId actor, int choiceId);
    }
}
