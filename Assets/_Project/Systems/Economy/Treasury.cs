using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Economy
{
    /// <summary>
    /// Kasa: iki bakiye (temiz ve kirli) ve gelir/gider kalemleri. Düz C#.
    /// Yalnızca host (<c>isAuthority</c>) değiştirir; istemci host'tan gelen <see cref="TreasurySnapshot"/>'ı uygular
    /// (docs/16, AGENTS.md: oyun durumunu yalnızca host değiştirir). Tutarlar tam sayı ₺'dir.
    /// </summary>
    public sealed class Treasury
    {
        private sealed class Account
        {
            public string Category;
            public MoneyKind Kind;
            public int Income;
            public int Expense;
        }

        private readonly EventBus _bus;
        private readonly bool _isAuthority;
        private readonly List<Account> _accounts = new List<Account>();

        public int CleanBalance { get; private set; }

        public int DirtyBalance { get; private set; }

        /// <summary>Her değişiklikten sonra (host'ta) ağ katmanının istemcilere yollaması için.</summary>
        public event Action<TreasurySnapshot> SnapshotReady;

        public Treasury(int startingCleanMoney, EventBus bus, bool isAuthority)
        {
            if (startingCleanMoney < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(startingCleanMoney), "Başlangıç sermayesi negatif olamaz.");
            }

            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _isAuthority = isAuthority;
            CleanBalance = startingCleanMoney;
        }

        /// <summary>Gelir ekler (host).</summary>
        /// <exception cref="OverflowException">Bakiye <see cref="int.MaxValue"/>'yu aşacaksa; bakiye değişmez.</exception>
        public void Earn(MoneyKind kind, int amount, string category)
        {
            RequireAuthority();
            ValidateAmount(amount);
            ValidateCategory(category);

            var balance = checked(GetBalance(kind) + amount);
            SetBalance(kind, balance);
            Record(category, kind, income: amount, expense: 0);
            Publish(kind, amount, category);
            RaiseSnapshot();
        }

        /// <summary>
        /// Yalnızca temiz parayla ödeme (geliştirmeler, docs/10). Temiz bakiye yetmezse hiçbir şey olmaz
        /// ve <c>false</c> döner; kirli para devreye girmez.
        /// </summary>
        public bool TrySpendClean(int amount, string category)
        {
            RequireAuthority();
            ValidateAmount(amount);
            ValidateCategory(category);

            if (CleanBalance < amount)
            {
                return false;
            }

            CleanBalance -= amount;
            Record(category, MoneyKind.Clean, income: 0, expense: amount);
            Publish(MoneyKind.Clean, -amount, category);
            RaiseSnapshot();
            return true;
        }

        /// <summary>
        /// Zorunlu kesinti (haraç, rüşvet, ceza): önce kirli, yetmezse temiz paradan düşer; para yetmezse
        /// ne varsa alınır, kasa 0'a iner, borç oluşmaz (docs/10). Gerçekte alınan tutarı döner.
        /// </summary>
        /// <remarks>Öneri: kirli-önce sırası docs/10'da "öneri" olarak işaretli.</remarks>
        public int Extract(int amount, string category)
        {
            RequireAuthority();
            ValidateAmount(amount);
            ValidateCategory(category);

            var fromDirty = Math.Min(amount, DirtyBalance);
            var fromClean = Math.Min(amount - fromDirty, CleanBalance);

            if (fromDirty > 0)
            {
                DirtyBalance -= fromDirty;
                Record(category, MoneyKind.Dirty, income: 0, expense: fromDirty);
                Publish(MoneyKind.Dirty, -fromDirty, category);
            }

            if (fromClean > 0)
            {
                CleanBalance -= fromClean;
                Record(category, MoneyKind.Clean, income: 0, expense: fromClean);
                Publish(MoneyKind.Clean, -fromClean, category);
            }

            var taken = fromDirty + fromClean;
            if (taken > 0)
            {
                RaiseSnapshot();
            }

            return taken;
        }

        /// <summary>Gün sonu hesabı için kalem satırları.</summary>
        public IReadOnlyList<LedgerLine> GetLedger()
        {
            var lines = new List<LedgerLine>(_accounts.Count);
            foreach (var account in _accounts)
            {
                lines.Add(new LedgerLine(account.Category, account.Kind, account.Income, account.Expense));
            }

            return lines;
        }

        /// <summary>Gün sonu hesabı onaylanınca kalem satırlarını sıfırlar; bakiyeler korunur (host, <c>SessionGraph</c> çağırır).</summary>
        public void ResetLedger()
        {
            RequireAuthority();
            _accounts.Clear();
            RaiseSnapshot();
        }

        /// <summary>
        /// Host: kayıttan yüklerken bakiyeleri doğrudan ayarlar ve kalemleri sıfırlar. Fark için
        /// <see cref="MoneyChanged"/> (kalem <see cref="MoneyCategories.SaveLoad"/>) yayınlar, istemcilere
        /// anlık görüntü gönderir. Yalnızca <see cref="TreasurySaveable"/> çağırır.
        /// </summary>
        internal void RestoreBalances(int clean, int dirty)
        {
            RequireAuthority();
            if (clean < 0 || dirty < 0)
            {
                throw new ArgumentOutOfRangeException(clean < 0 ? nameof(clean) : nameof(dirty), "Bakiye negatif olamaz.");
            }

            _accounts.Clear();
            var dirtyDelta = dirty - DirtyBalance;
            var cleanDelta = clean - CleanBalance;
            DirtyBalance = dirty;
            CleanBalance = clean;

            if (dirtyDelta != 0)
            {
                Publish(MoneyKind.Dirty, dirtyDelta, MoneyCategories.SaveLoad);
            }

            if (cleanDelta != 0)
            {
                Publish(MoneyKind.Clean, cleanDelta, MoneyCategories.SaveLoad);
            }

            RaiseSnapshot();
        }

        public TreasurySnapshot CreateSnapshot() => new TreasurySnapshot(CleanBalance, DirtyBalance, GetLedger());

        /// <summary>İstemci: host'tan gelen durumu uygular; bakiye farkı için <see cref="MoneyChanged"/> yayınlar.</summary>
        public void ApplySnapshot(TreasurySnapshot snapshot)
        {
            if (_isAuthority)
            {
                throw new InvalidOperationException("Host kendi kasasına anlık görüntü uygulamaz.");
            }

            if (snapshot == null)
            {
                throw new ArgumentNullException(nameof(snapshot));
            }

            _accounts.Clear();
            foreach (var line in snapshot.Lines)
            {
                _accounts.Add(new Account { Category = line.Category, Kind = line.Kind, Income = line.Income, Expense = line.Expense });
            }

            var dirtyDelta = snapshot.DirtyBalance - DirtyBalance;
            var cleanDelta = snapshot.CleanBalance - CleanBalance;
            DirtyBalance = snapshot.DirtyBalance;
            CleanBalance = snapshot.CleanBalance;

            if (dirtyDelta != 0)
            {
                _bus.Publish(new MoneyChanged(MoneyKind.Dirty, dirtyDelta, MoneyCategories.Sync, CleanBalance, DirtyBalance));
            }

            if (cleanDelta != 0)
            {
                _bus.Publish(new MoneyChanged(MoneyKind.Clean, cleanDelta, MoneyCategories.Sync, CleanBalance, DirtyBalance));
            }
        }

        private int GetBalance(MoneyKind kind) => kind == MoneyKind.Clean ? CleanBalance : DirtyBalance;

        private void SetBalance(MoneyKind kind, int value)
        {
            if (kind == MoneyKind.Clean)
            {
                CleanBalance = value;
            }
            else
            {
                DirtyBalance = value;
            }
        }

        private void Record(string category, MoneyKind kind, int income, int expense)
        {
            foreach (var account in _accounts)
            {
                if (account.Kind == kind && string.Equals(account.Category, category, StringComparison.Ordinal))
                {
                    account.Income += income;
                    account.Expense += expense;
                    return;
                }
            }

            _accounts.Add(new Account { Category = category, Kind = kind, Income = income, Expense = expense });
        }

        private void Publish(MoneyKind kind, int delta, string category) =>
            _bus.Publish(new MoneyChanged(kind, delta, category, CleanBalance, DirtyBalance));

        private void RaiseSnapshot() => SnapshotReady?.Invoke(CreateSnapshot());

        private void RequireAuthority()
        {
            if (!_isAuthority)
            {
                throw new InvalidOperationException("Kasayı yalnızca host değiştirir.");
            }
        }

        private static void ValidateAmount(int amount)
        {
            if (amount <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(amount), "Tutar pozitif olmalı.");
            }
        }

        private static void ValidateCategory(string category)
        {
            if (string.IsNullOrEmpty(category))
            {
                throw new ArgumentException("Kalem kimliği boş olamaz.", nameof(category));
            }
        }
    }
}
