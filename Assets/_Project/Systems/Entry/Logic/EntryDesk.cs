using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Entry
{
    /// <summary>
    /// Kapı (docs/04 "Şifre ve kapı", docs/11): oyunun şifresini tutar, tezgaha varan müşteriye tipine göre cümlesini
    /// söyletir, çamaşırhanecinin seçimini (makine / gazino / dışarı) tezgaha (<see cref="ICustomerDesk"/>) iletir.
    /// Düz C#, yalnızca host. <c>EntryController</c> bağlar.
    /// </summary>
    /// <remarks>
    /// Yönlendirmenin sonucu (yanlış yere giden müşterinin çıkması, <c>CustomerRouted</c>) <c>Customers</c>'ta;
    /// bedeli (şüphe, gelir) ilgili sistemler olayları dinleyerek öder.
    /// </remarks>
    public sealed class EntryDesk
    {
        /// <summary><see cref="RunSeed"/> alt dizisi: cümle ve yanlış kelime seçimi.</summary>
        public const string LinesSeedSystemId = "Entry/lines";

        private readonly EventBus _bus;
        private readonly EntrySpec _spec;
        private readonly Random _random;
        private readonly List<string> _decoys = new List<string>();
        private int _customerId;

        public EntryDesk(EventBus bus, EntrySpec spec, RunSeed seed)
        {
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _spec = spec ?? throw new ArgumentNullException(nameof(spec));
            PasswordKey = PasswordPicker.Pick(spec.PasswordWordKeys, seed);
            _random = seed.CreateRandom(LinesSeedSystemId);

            // Yanlış kelime: şifre olmayan her kelime (diğer şifre adayları + benzer kelimeler).
            foreach (var key in Concat(spec.PasswordWordKeys, spec.DecoyWordKeys))
            {
                if (!string.IsNullOrEmpty(key) && key != PasswordKey && !_decoys.Contains(key))
                {
                    _decoys.Add(key);
                }
            }
        }

        /// <summary>Tezgahta konuşan müşteri değişti (ya da tezgah boşaldı: <see cref="CustomerLine.IsEmpty"/>).</summary>
        public event Action<CustomerLine> LineChanged;

        /// <summary>Bu oyunun şifresi (<c>Customers</c> tablosunda kelime anahtarı). Tezgah altındaki kağıtta yazar.</summary>
        public string PasswordKey { get; }

        /// <summary>Tezgahta yönlendirilmeyi bekleyen müşteri var mı?</summary>
        public bool HasCustomer => _customerId != 0;

        /// <summary>Bekleyen müşterinin numarası; yoksa 0.</summary>
        public int CustomerId => _customerId;

        public CustomerLine CurrentLine { get; private set; }

        /// <summary>
        /// Her karede (host): tezgahı devralır (<see cref="ICustomerDesk.ExternalRouting"/>) ve sıranın başındaki
        /// müşteri değiştiyse yeni cümlesini söyletir.
        /// </summary>
        public void Tick(ICustomerDesk desk)
        {
            if (desk == null)
            {
                SetCustomer(0, null);
                return;
            }

            if (!desk.ExternalRouting)
            {
                desk.ExternalRouting = true;
            }

            if (desk.TryGetWaitingCustomer(out var id, out var typeId))
            {
                if (id != _customerId)
                {
                    SetCustomer(id, typeId, SpeakAs(desk, id));
                }
            }
            else
            {
                SetCustomer(0, null);
            }
        }

        /// <summary>
        /// Bu oyuncu yönlendirebilir mi? Çamaşırhaneci (ya da onun yerine geçebilen barmen, docs/02).
        /// <paramref name="roles"/> yoksa (rol sistemi sahnede değil, deneme) herkes.
        /// </summary>
        public static bool CanRoute(PlayerId actor, IRoleService roles) =>
            roles == null || roles.CanActAs(actor, RoleId.Laundromat);

        /// <summary>Çamaşırhanecinin seçimi. Yalnızca host. Müşteri yoksa, oyuncu yetkisizse ya da hedefte yer yoksa <c>false</c>.</summary>
        public bool TryRoute(ICustomerDesk desk, PlayerId actor, CustomerDestination destination, IRoleService roles)
        {
            if (desk == null || !HasCustomer || !CanRoute(actor, roles))
            {
                return false;
            }

            if (!desk.Route(_customerId, destination))
            {
                return false;
            }

            SetCustomer(0, null);
            return true;
        }

        /// <summary>Tezgah müşterinin başka bir tipin cümlesini söylediğini biliyorsa o tip (<see cref="ICustomerSpeakAs"/>).</summary>
        private static string SpeakAs(ICustomerDesk desk, int customerId) =>
            desk is ICustomerSpeakAs speakAs && speakAs.TryGetSpeakAs(customerId, out var asType) ? asType : null;

        private void SetCustomer(int id, string typeId, string speakAsTypeId = null)
        {
            if (id == _customerId)
            {
                return;
            }

            _customerId = id;
            CurrentLine = id == 0 ? CustomerLine.Empty : MakeLine(id, typeId, speakAsTypeId ?? typeId);
            if (!CurrentLine.IsEmpty)
            {
                _bus.Publish(new CustomerSpoke(CurrentLine.CustomerId, CurrentLine.TypeId, CurrentLine.LineKey,
                    CurrentLine.WordKey, CurrentLine.SaysPassword));
            }

            LineChanged?.Invoke(CurrentLine);
        }

        /// <param name="linesTypeId">Cümlenin seçildiği tip; olaydaki tip yine <paramref name="typeId"/>.</param>
        private CustomerLine MakeLine(int id, string typeId, string linesTypeId)
        {
            var set = _spec.LinesFor(linesTypeId) ?? _spec.LinesFor(typeId);
            if (set == null)
            {
                // Öneri: cümlesi tanımlı olmayan tip (ör. senaryolu NPC) tezgahta konuşmaz; yine de yönlendirilebilir.
                return new CustomerLine(id, typeId, null, null, false);
            }

            var lineKey = set.LineKeys[_random.Next(set.LineKeys.Count)];
            switch (set.Words)
            {
                case WordSource.Password:
                    return new CustomerLine(id, typeId, lineKey, PasswordKey, true);
                case WordSource.Decoy when _decoys.Count > 0:
                    return new CustomerLine(id, typeId, lineKey, _decoys[_random.Next(_decoys.Count)], false);
                default:
                    return new CustomerLine(id, typeId, lineKey, null, false);
            }
        }

        private static IEnumerable<string> Concat(IEnumerable<string> a, IEnumerable<string> b)
        {
            foreach (var item in a)
            {
                yield return item;
            }

            foreach (var item in b)
            {
                yield return item;
            }
        }
    }
}
