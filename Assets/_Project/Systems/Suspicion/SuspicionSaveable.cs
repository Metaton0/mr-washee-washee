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

        public SuspicionSaveable(SuspicionMeter meter)
        {
            _meter = meter ?? throw new ArgumentNullException(nameof(meter));
        }

        /// <summary>Sabit metin id; yayına çıktıktan sonra değişmez.</summary>
        public string SaveKey => "suspicion";

        public object Capture() => new SuspicionState { value = _meter.Value, excess = _meter.Excess };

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
            // ReSharper restore InconsistentNaming
        }
    }
}
