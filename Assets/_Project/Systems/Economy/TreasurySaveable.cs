using System;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Economy
{
    /// <summary>
    /// Kasanın kayda katılımı (<see cref="ISaveable"/>, docs/19 <c>state.economy</c>): yalnızca temiz ve kirli
    /// bakiye. Gün içi kalemler kaydedilmez; kayıt gün başında/gün sonu onayında alınır (docs/16).
    /// </summary>
    public sealed class TreasurySaveable : ISaveable
    {
        private readonly Treasury _treasury;

        public TreasurySaveable(Treasury treasury)
        {
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
        }

        /// <summary>Sabit metin id; yayına çıktıktan sonra değişmez.</summary>
        public string SaveKey => "economy";

        public object Capture() => new EconomyState { clean = _treasury.CleanBalance, dirty = _treasury.DirtyBalance };

        /// <summary>
        /// Host: kayıttaki bakiyeleri yükler. Kayıtta <c>economy</c> yoksa başlangıç sermayesi kalır; eksik ya da
        /// geçersiz alan 0, negatif değer 0 olur (borç yok, docs/10).
        /// </summary>
        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                return;
            }

            _treasury.RestoreBalances(ReadNonNegative(state["clean"]), ReadNonNegative(state["dirty"]));
        }

        private static int ReadNonNegative(JToken token)
        {
            if (token == null || token.Type != JTokenType.Integer)
            {
                return 0;
            }

            var value = (long)token;
            return value <= 0 ? 0 : value >= int.MaxValue ? int.MaxValue : (int)value;
        }

        /// <summary>Kayıttaki şekil (alan adları docs/19 tablosuyla aynı, değiştirilmez).</summary>
        private sealed class EconomyState
        {
            // ReSharper disable InconsistentNaming: JSON alan adları
            public int clean;
            public int dirty;
            // ReSharper restore InconsistentNaming
        }
    }
}
