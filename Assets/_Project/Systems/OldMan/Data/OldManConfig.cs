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

        [Tooltip("Bir cümle en az bu kadar saniye ekranda kalmadan sonrakine geçilmez (iki oyuncu aynı anda E'ye basarsa cümle atlanmasın).")]
        [Min(0f)] [SerializeField] private float _minLineSeconds = 0.5f;

        [Header("Yürüme")]
        [Tooltip("Sokakta belirdiği ve kaybolduğu yerin kapıya uzaklığı (m).")]
        [Min(0.5f)] [SerializeField] private float _streetDistance = 3f;

        [Min(0.1f)] [SerializeField] private float _walkSpeed = 1.1f;

        [Tooltip("Yerine varınca oyunculara dönme hızı (derece/sn).")]
        [Min(1f)] [SerializeField] private float _turnSpeed = 240f;

        [Tooltip("Bu sürede varamazsa (yolu kapalı) beklemez: girerken yerine geçer, çıkarken kaybolur (sn).")]
        [Min(1f)] [SerializeField] private float _walkGiveUpSeconds = 25f;

        public float StreetDistance => _streetDistance;

        public float WalkSpeed => _walkSpeed;

        public float TurnSpeed => _turnSpeed;

        public float WalkGiveUpSeconds => _walkGiveUpSeconds;

        public float MinLineSeconds => _minLineSeconds;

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
        public OldManDirector CreateDirector(EventBus bus, System.Func<string, bool> isFact = null) =>
            new OldManDirector(CreateSpecs(), bus, _minLineSeconds, isFact);
    }
}
