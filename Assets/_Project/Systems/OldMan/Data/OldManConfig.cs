using System.Collections.Generic;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.OldMan
{
    /// <summary>Yaşlı adamın bütün ziyaretleri. Yeni ziyaret bu listeye eklenir.</summary>
    [CreateAssetMenu(fileName = "OldManConfig", menuName = "MrWashee/OldMan/Old Man Config")]
    public sealed class OldManConfig : ScriptableObject
    {
        [SerializeField] private List<OldManVisitDefinition> _visits = new List<OldManVisitDefinition>();

        public IReadOnlyList<OldManVisitDefinition> Visits => _visits;

        public List<OldManVisitSpec> CreateSpecs()
        {
            var specs = new List<OldManVisitSpec>(_visits.Count);
            foreach (var visit in _visits)
            {
                if (visit != null)
                {
                    specs.Add(visit.ToSpec());
                }
            }

            return specs;
        }

        /// <summary>Host: yaşlı adamı kurar.</summary>
        public OldManDirector CreateDirector(EventBus bus) => new OldManDirector(CreateSpecs(), bus);
    }
}
