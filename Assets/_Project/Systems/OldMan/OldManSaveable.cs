using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamın kaydı ([docs/19](../../../../docs/19-kayit.md)): biten ziyaretler ve defterdeki notlar,
    /// ikisi de sabit metin id. Bitmiş ziyaret kayıttan devamda tekrar gelmez.
    /// </summary>
    public sealed class OldManSaveable : ISaveable
    {
        private readonly OldManDirector _director;

        public OldManSaveable(OldManDirector director)
        {
            _director = director ?? throw new ArgumentNullException(nameof(director));
        }

        public string SaveKey => "oldman";

        public object Capture() => new OldManState
        {
            completedVisits = new List<string>(_director.CompletedVisitIds),
            notes = new List<string>(_director.Notes),
        };

        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                return;
            }

            _director.Restore(ReadStrings(state["completedVisits"]), ReadStrings(state["notes"]));
        }

        private static List<string> ReadStrings(JToken token)
        {
            var result = new List<string>();
            if (token == null || token.Type != JTokenType.Array)
            {
                return result;
            }

            foreach (var item in token)
            {
                if (item.Type == JTokenType.String)
                {
                    result.Add((string)item);
                }
            }

            return result;
        }

        private sealed class OldManState
        {
            // ReSharper disable InconsistentNaming: JSON alan adları
            public List<string> completedVisits;
            public List<string> notes;
            // ReSharper restore InconsistentNaming
        }
    }
}
