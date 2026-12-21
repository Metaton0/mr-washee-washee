using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Kayıt: <c>state.venue = { rooms: [id…], placements: [{item, x, z, rot}…], inventory: [id…] }</c> (docs/26 §3, saveVersion 2).
    /// Oda id'si durur, duvarın konumu değil; yerleşimde hücre (0,5 m grid) ve dönüş durur, sahne nesnesi değil.
    /// Eşya seviyeleri (#156, saveVersion 5): <c>tiers: {id: 1..3}</c> ve <c>tierDefault</c> (yazılmamış id'lerin seviyesi).
    /// <c>tierDefault</c> yoksa yeni oyun sayılır (başlangıç seviyesi).
    /// </summary>
    public sealed class VenueSaveable : ISaveable
    {
        private readonly VenueBuild _build;
        private readonly VenueTiers _tiers;
        private readonly int _startTier;

        public VenueSaveable(VenueBuild build, VenueTiers tiers = null, int startTier = VenueTiers.MinTier)
        {
            _build = build ?? throw new ArgumentNullException(nameof(build));
            _tiers = tiers;
            _startTier = startTier;
        }

        public string SaveKey => "venue";

        public object Capture()
        {
            var placements = new JArray();
            foreach (var p in _build.Placements)
            {
                placements.Add(new JObject { ["item"] = p.ItemId, ["x"] = p.X, ["z"] = p.Z, ["rot"] = p.Rotation });
            }

            var result = new JObject
            {
                ["rooms"] = new JArray(_build.OpenRooms),
                ["placements"] = placements,
                ["inventory"] = new JArray(_build.Inventory)
            };
            if (_tiers != null)
            {
                var tiers = new JObject();
                foreach (var pair in _tiers.Tiers)
                {
                    tiers[pair.Key] = pair.Value;
                }

                result["tiers"] = tiers;
                result["tierDefault"] = _tiers.DefaultTier;
            }

            return result;
        }

        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                _build.Restore(null, null, null);
                _tiers?.Restore(null, _startTier);
                return;
            }

            if (_tiers != null)
            {
                var tiers = new List<KeyValuePair<string, int>>();
                if (state["tiers"] is JObject map)
                {
                    foreach (var pair in map)
                    {
                        if (pair.Value != null && pair.Value.Type == JTokenType.Integer)
                        {
                            tiers.Add(new KeyValuePair<string, int>(pair.Key, (int)pair.Value));
                        }
                    }
                }

                var fallback = state["tierDefault"] != null && state["tierDefault"].Type == JTokenType.Integer ? (int)state["tierDefault"] : _startTier;
                _tiers.Restore(tiers, fallback);
            }

            var placements = new List<BuildPlacement>();
            if (state["placements"] is JArray array)
            {
                foreach (var token in array)
                {
                    if (token is JObject o && o["item"]?.Type == JTokenType.String)
                    {
                        placements.Add(new BuildPlacement(0, (string)o["item"], Int(o["x"]), Int(o["z"]), Int(o["rot"])));
                    }
                }
            }

            _build.Restore(Strings(state["rooms"]), placements, Strings(state["inventory"]));
        }

        private static List<string> Strings(JToken token)
        {
            var list = new List<string>();
            if (token is JArray array)
            {
                foreach (var item in array)
                {
                    if (item.Type == JTokenType.String)
                    {
                        list.Add((string)item);
                    }
                }
            }

            return list;
        }

        private static int Int(JToken token) => token != null && token.Type == JTokenType.Integer ? (int)token : 0;
    }
}
