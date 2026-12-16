using System;
using MrWashee.Shared;

namespace MrWashee.Economy
{
    /// <summary>
    /// Gün sonu tamir bedelini kasadan düşer (host, düz C#). Props gün bitince <see cref="RepairBillReady"/>
    /// yayınlar; bu sınıf toplamı <see cref="MoneyCategories.Repair"/> kalemiyle <see cref="Treasury.Extract"/>
    /// üzerinden alır, hesap defterindeki "Tamir" satırı bu kayıttan gelir (docs/13).
    /// </summary>
    /// <remarks>
    /// Öneri: tamir zorunlu kesinti sayılır; haraç ve ceza gibi önce kirli, yetmezse temiz paradan düşer,
    /// para yetmezse ne varsa alınır (docs/10 "borç yok"). Kirli/temiz sorusu docs/13'te açık.
    /// </remarks>
    public sealed class RepairPayment : IDisposable
    {
        private readonly Treasury _treasury;
        private readonly IDisposable _subscription;

        public RepairPayment(EventBus bus, Treasury treasury)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _subscription = bus.Subscribe<RepairBillReady>(OnBill);
        }

        /// <summary>Son tamir hesabında gerçekte alınan tutar (para yetmediyse toplamdan az).</summary>
        public int LastPaid { get; private set; }

        public void Dispose() => _subscription.Dispose();

        private void OnBill(RepairBillReady bill)
        {
            LastPaid = bill.Total > 0 ? _treasury.Extract(bill.Total, MoneyCategories.Repair) : 0;
        }
    }
}
