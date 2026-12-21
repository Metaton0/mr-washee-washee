using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Kayıt: <c>state.venue = { rooms: [id…], placements: [{item, x, z, rot}…], inventory: [id…] }</c> (docs/26 §3, saveVersion 2).
    /// Oda id'si durur, duvarın konumu değil; yerleşimde hücre (0,5 m grid) ve dönüş durur, sahne nesnesi değil.
    /// </summary>
    public sealed class VenueSaveable : ISaveable
    {
        private readonly VenueBuild _build;

        public VenueSaveable(VenueBuild build)
        {
            _build = build ?? throw new ArgumentNullException(nameof(build));
        }

        public string SaveKey => "venue";

        public object Capture()
        {
            var placements = new JArray();
            foreach (var p in _build.Placements)
            {
                placements.Add(new JObject { ["item"] = p.ItemId, ["x"] = p.X, ["z"] = p.Z, ["rot"] = p.Rotation });
            }

            return new JObject
            {
                ["rooms"] = new JArray(_build.OpenRooms),
                ["placements"] = placements,
                ["inventory"] = new JArray(_build.Inventory)
            };
        }

        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                _build.Restore(null, null, null);
                return;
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
