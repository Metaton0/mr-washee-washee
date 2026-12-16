using System;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Suspicion
{
    /// <summary>
    /// Şüphenin kayda katılımı (<see cref="ISaveable"/>, [docs/19](../../../../docs/19-kayit.md) <c>state.suspicion</c>):
    /// şüphe değeri ve fazla (rüşvet seviyesi fazladan hesaplanır, docs/10).
    /// </summary>
    public sealed class SuspicionSaveable : ISaveable
    {
        private readonly SuspicionMeter _meter;
        private readonly PoliceBribe _bribe;

        /// <param name="bribe">Host'ta rüşvet dönemi de kaydedilir (docs/19 <c>state.suspicion</c>: "rüşvet seviyesi"). Yoksa null.</param>
        public SuspicionSaveable(SuspicionMeter meter, PoliceBribe bribe = null)
        {
            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
            _bribe = bribe;
        }

        /// <summary>Sabit metin id; yayına çıktıktan sonra değişmez.</summary>
        public string SaveKey => "suspicion";

        public object Capture() => new SuspicionState
        {
            value = _meter.Value,
            excess = _meter.Excess,
            bribing = _bribe != null && _bribe.IsBribing,
        };

        /// <summary>
        /// Host: kayıttaki değeri yükler. Kayıtta <c>suspicion</c> yoksa değer değişmez; eksik ya da geçersiz alan 0,
        /// değer 0-100 arasına sıkıştırılır.
        /// </summary>
        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                return;
            }

            _meter.RestoreState(ReadNonNegative(state["value"]), ReadNonNegative(state["excess"]));

            // Eksik alan varsayılanla dolar (docs/19): eski kayıtta "bribing" yoksa dönem kapalı başlar,
            // şüphe 100'se yine açılır.
            var bribing = state["bribing"];
            _bribe?.RestoreState(bribing != null && bribing.Type == JTokenType.Boolean && (bool)bribing);
        }

        private static float ReadNonNegative(JToken token)
        {
            if (token == null || (token.Type != JTokenType.Float && token.Type != JTokenType.Integer))
            {
                return 0f;
            }

            var value = (double)token;
            if (double.IsNaN(value) || value <= 0d)
            {
                return 0f;
            }

            return value >= float.MaxValue ? float.MaxValue : (float)value;
        }

        /// <summary>Kayıttaki şekil (alan adları değiştirilmez).</summary>
        private sealed class SuspicionState
        {
            // ReSharper disable InconsistentNaming: JSON alan adları
            public float value;
            public float excess;
            public bool bribing;
            // ReSharper restore InconsistentNaming
        }
    }
}
