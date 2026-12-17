using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Geliştirmelerin kaydı (docs/19 <c>state.upgrades</c>): alınan geliştirmelerin <b>id listesi</b>. Fiyat yazılmaz.
    /// </summary>
    public sealed class UpgradesSaveable : ISaveable
    {
        private readonly UpgradeShop _shop;

        public UpgradesSaveable(UpgradeShop shop)
        {
            _shop = shop ?? throw new ArgumentNullException(nameof(shop));
        }

        public string SaveKey => "upgrades";

        public object Capture() => new UpgradesState { owned = new List<string>(_shop.Owned) };

        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                return;
            }

            var owned = new List<string>();
            var token = state["owned"];
            if (token != null && token.Type == JTokenType.Array)
            {
                foreach (var item in token)
                {
                    if (item.Type == JTokenType.String)
                    {
                        owned.Add((string)item);
                    }
                }
            }

            _shop.Restore(owned);
        }

        private sealed class UpgradesState
        {
            // ReSharper disable once InconsistentNaming: JSON alan adı
            public List<string> owned;
        }
    }
}
