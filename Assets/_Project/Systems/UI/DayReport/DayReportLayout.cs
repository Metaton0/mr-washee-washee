using System;
using System.Collections.Generic;

namespace MrWashee.UI
{
    /// <summary>Defterdeki bir bölümün tanımı: başlık anahtarı ve sırasıyla kalem kimlikleri.</summary>
    [Serializable]
    public sealed class DayReportSectionDefinition
    {
        public string TitleKey;
        public string[] Categories;

        public DayReportSectionDefinition()
        {
        }

        public DayReportSectionDefinition(string titleKey, params string[] categories)
        {
            TitleKey = titleKey;
            Categories = categories;
        }
    }

    /// <summary>Defterin düzeni (<see cref="DayReportConfig"/> verir; testler doğrudan kurar).</summary>
    public sealed class DayReportLayout
    {
        public IReadOnlyList<DayReportSectionDefinition> Sections { get; }

        /// <summary>Gösterilmeyen kalemler (ör. <c>sync</c>, <c>save_load</c>: gerçek gelir/gider değil).</summary>
        public IReadOnlyCollection<string> Hidden { get; }

        /// <summary>Düzende olmayan kalemlerin toplandığı bölümün başlığı (hiçbir kalem kaybolmaz).</summary>
        public string OtherTitleKey { get; }

        public DayReportLayout(IReadOnlyList<DayReportSectionDefinition> sections, IReadOnlyCollection<string> hidden,
            string otherTitleKey)
        {
            Sections = sections ?? throw new ArgumentNullException(nameof(sections));
            Hidden = hidden ?? Array.Empty<string>();
            OtherTitleKey = otherTitleKey;
        }
    }
}
