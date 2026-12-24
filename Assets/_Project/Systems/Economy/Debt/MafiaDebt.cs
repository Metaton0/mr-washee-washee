using System;
using MrWashee.Shared;

namespace MrWashee.Economy
{
    /// <summary>
    /// Büyük mafyanın borcu (docs/28, #144). Düz C#, yalnızca host. Her gün sonunda (<see cref="DayEnded"/>):
    /// <list type="bullet">
    /// <item>Haber günü geldiyse vade haber verilir (<see cref="DebtAnnounced"/>): ödeme istenmez.</item>
    /// <item>Vade günü geldiyse temiz para alınır; yetmezse kasada olan kadarı. Kalan sonraki vadeye ×2 eklenir, bir yaptırım
    /// başlar (seed'le oda kilidi ya da makineye el koyma). Kaçıncı kez ödenemezse oyun biter (<see cref="MafiaTookOver"/>).</item>
    /// </list>
    /// Vade tutarı oyuncu sayısı çarpanıyla ölçeklenir ("Haraç, rüşvet tabanı", docs/10).
    /// </summary>
    public sealed class MafiaDebt : IDisposable
    {
        public const string Category = "mafia";

        private readonly DebtRules _rules;
        private readonly EventBus _bus;
        private readonly Treasury _treasury;
        private readonly Random _random;
        private readonly IDisposable _dayEnded;

        public MafiaDebt(DebtRules rules, EventBus bus, Treasury treasury, Random random, float playerScale)
        {
            _rules = rules ?? throw new ArgumentNullException(nameof(rules));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _treasury = treasury ?? throw new ArgumentNullException(nameof(treasury));
            _random = random ?? new Random(0);
            PlayerScale = playerScale > 0f ? playerScale : 1f;
            _dayEnded = bus.Subscribe<DayEnded>(e => OnDayEnded(e.DayNumber));
        }

        public DebtRules Rules => _rules;

        /// <summary>Oyuncu sayısı çarpanı (5 oyuncu = 1).</summary>
        public float PlayerScale { get; }

        public bool Announced { get; private set; }

        /// <summary>Sıradaki vadenin sırası (0 = ilk vade).</summary>
        public int DueIndex { get; private set; }

        /// <summary>Önceki vadeden kalan, çarpılmış (sıradaki vadeye eklenir).</summary>
        public int Carry { get; private set; }

        public int Strikes { get; private set; }

        public bool Lost { get; private set; }

        public MafiaPenaltyKind Penalty { get; private set; }

        /// <summary>Yaptırımın bittiği gün (o günün sonunda); yaptırım yoksa 0.</summary>
        public int PenaltyUntilDay { get; private set; }

        public int DueDay => _rules.DueDay(DueIndex);

        /// <summary>Sıradaki vadede istenecek tutar (taban + önceki kalan).</summary>
        public int DueAmount => _rules.BaseAmount(DueIndex, PlayerScale) + Carry;

        /// <summary>Durum değişti (kayıt ve ağ için).</summary>
        public event Action Changed;

        public void Dispose() => _dayEnded.Dispose();

        /// <summary>Gün sonu. Oyun döngüsü <see cref="DayEnded"/> ile çağırır; testler doğrudan.</summary>
        public void OnDayEnded(int day)
        {
            if (Lost)
            {
                return;
            }

            var changed = false;
            if (Penalty != MafiaPenaltyKind.None && day >= PenaltyUntilDay)
            {
                var ended = Penalty;
                Penalty = MafiaPenaltyKind.None;
                PenaltyUntilDay = 0;
                _bus.Publish(new MafiaPenaltyEnded(ended));
                changed = true;
            }

            if (!Announced && day >= _rules.AnnounceDay)
            {
                Announced = true;
                _bus.Publish(new DebtAnnounced(DueDay, DueAmount));
                changed = true;
            }

            if (Announced && day >= DueDay)
            {
                Settle(day);
                changed = true;
            }

            if (changed)
            {
                PublishStatus();
            }
        }

        public DebtStatusChanged Status() => new DebtStatusChanged(Announced, DueDay, DueAmount, Strikes);

        /// <summary>Kayıttan geri yükler (host). Tutarlar kayda yazılmaz, kurallardan yeniden hesaplanır.</summary>
        public void Restore(bool announced, int dueIndex, int carry, int strikes, bool lost, MafiaPenaltyKind penalty, int penaltyUntilDay)
        {
            Announced = announced;
            DueIndex = Math.Max(0, dueIndex);
            Carry = Math.Max(0, carry);
            Strikes = Math.Max(0, strikes);
            Lost = lost;
            Penalty = penalty;
            PenaltyUntilDay = penalty == MafiaPenaltyKind.None ? 0 : Math.Max(0, penaltyUntilDay);
            PublishStatus();
            if (Lost)
            {
                // Mafyaya geçmiş bir kayıt: aynı kaybetme ekranı yeniden açılır.
                _bus.Publish(new MafiaTookOver(Math.Max(1, DueDay - _rules.IntervalDays), 0, 0));
            }
        }

        private void Settle(int day)
        {
            var due = DueAmount;
            var paid = Math.Min(Math.Max(0, _treasury.CleanBalance), due);
            if (paid > 0 && !_treasury.TrySpendClean(paid, Category))
            {
                paid = 0;
            }

            var remaining = due - paid;
            DueIndex++;
            if (remaining <= 0)
            {
                Carry = 0;
                _bus.Publish(new DebtSettled(day, due, paid));
                return;
            }

            Strikes++;
            if (Strikes >= _rules.StrikesToLose)
            {
                Lost = true;
                Carry = 0;
                _bus.Publish(new DebtSettled(day, due, paid));
                _bus.Publish(new MafiaTookOver(day, due, paid));
                return;
            }

            Carry = (int)Math.Round(remaining * (double)_rules.UnpaidMultiplier, MidpointRounding.AwayFromZero);
            Penalty = _random.Next(2) == 0 ? MafiaPenaltyKind.RoomLocked : MafiaPenaltyKind.MachineSeized;
            PenaltyUntilDay = day + _rules.PenaltyDays;
            _bus.Publish(new DebtSettled(day, due, paid));
            _bus.Publish(new MafiaPenaltyStarted(Penalty, PenaltyUntilDay));
        }

        private void PublishStatus()
        {
            _bus.Publish(Status());
            Changed?.Invoke();
        }
    }
}
