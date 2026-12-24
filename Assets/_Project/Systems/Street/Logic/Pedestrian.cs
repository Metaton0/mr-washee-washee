using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Street
{
    public enum PedestrianState
    {
        /// <summary>Kapının ardında, görünmez.</summary>
        Inside = 0,
        Walk = 1,
        WaitToCross = 2,

        /// <summary>Durma yerine ya da bankın önüne son adımlar.</summary>
        Approach = 3,
        Look = 4,
        Phone = 5,
        Chat = 6,
        Sit = 7,

        /// <summary>Kavgaya, bağırışa dönüp bakar.</summary>
        Startled = 8
    }

    /// <summary>Yaya davranışının sayıları.</summary>
    [Serializable]
    public sealed class PedestrianTuning
    {
        [Tooltip("Sokaktaki yaya (kapıların ardındakiler dahil).")]
        [Range(0, 16)] public int count = 9;

        [Tooltip("Bunlardan kaçı ikişerli yürüyen, sohbet eden çift.")]
        [Range(0, 3)] public int couples = 1;

        [Tooltip("Yürüme hızı (m/sn): en yavaş, en hızlı.")]
        public Vector2 walkSpeed = new Vector2(0.95f, 1.55f);

        [Tooltip("Kaçarken hız (m/sn).")]
        [Min(0.5f)] public float fleeSpeed = 3.1f;

        [Min(0.5f)] public float acceleration = 4f;

        [Tooltip("Dönüş hızı (derece/sn).")]
        [Min(30f)] public float turnSpeed = 260f;

        [Tooltip("İki kişinin arasında bırakılan yer (m).")]
        [Min(0.2f)] public float personalSpace = 0.62f;

        [Tooltip("Kaç metre öndekine göre yana kayılır.")]
        [Min(0.5f)] public float avoidAhead = 3f;

        [Tooltip("Vitrin, telefon, sohbet süresi (sn).")]
        public Vector2 idleSeconds = new Vector2(5f, 14f);
        public Vector2 sitSeconds = new Vector2(18f, 50f);

        [Tooltip("Kapının ardında kalma süresi (sn); çıkan kişi başka görünüştedir.")]
        public Vector2 insideSeconds = new Vector2(4f, 22f);

        [Tooltip("Son kaç hedefe geri dönülmez.")]
        [Range(1, 8)] public int memory = 5;

        [Tooltip("Hedef ağırlıkları: kapı, durma yeri, bank.")]
        [Min(0f)] public float doorWeight = 1f;
        [Min(0f)] public float spotWeight = 1f;
        [Min(0f)] public float seatWeight = 1.2f;

        [Tooltip("Oyuncu bu kadar yakınken dönüp bakar (m), bakış süresi ve arası (sn).")]
        [Min(0f)] public float gazeDistance = 3.4f;
        [Min(0f)] public float gazeSeconds = 2.2f;
        [Min(0f)] public float gazePause = 9f;

        [Tooltip("Kavgaya bu kadar yakın olan kaçar, bu kadar yakın olan durup bakar (m).")]
        [Min(0f)] public float fleeDistance = 7f;
        [Min(0f)] public float startleDistance = 22f;
        public Vector2 startleSeconds = new Vector2(2.5f, 6f);

        [Tooltip("Yaya geçidinde en az bekleme ve vazgeçme süresi (sn).")]
        [Min(0f)] public float crossPause = 0.7f;
        [Min(2f)] public float crossGiveUp = 24f;

        [Tooltip("İlerleyemeyen yayanın kurtarma adımları (sn): kenara geç, başka yol seç, kapıya ışınlan.")]
        public Vector3 stuckSeconds = new Vector3(1.6f, 4.5f, 14f);

        [Tooltip("Karar aralığı (sn): yakında, uzakta.")]
        public Vector2 thinkSeconds = new Vector2(0.08f, 0.35f);

        [Tooltip("Bu mesafeden (m) sonra uzak sayılır.")]
        [Min(1f)] public float farDistance = 18f;
    }

    /// <summary>Bir yaya: yeri, hâli ve gideceği yol. Oyuna karışmaz.</summary>
    public sealed class Pedestrian
    {
        public int Id;

        /// <summary>Kapıdan her çıkışta artar: başka bir kişi.</summary>
        public int Generation;

        public PedestrianState State;
        public Vector2 Position;
        public float Height;
        public float Yaw;
        public Vector2 Velocity;

        /// <summary>Bankta oturma (0-1).</summary>
        public float Seated;

        /// <summary>Sohbette sıra bunda mı.</summary>
        public bool Talking;

        public bool Fleeing;

        /// <summary>Bakılan nokta (kaçan, sohbet eden, oyuncuyu gören).</summary>
        public Vector2? Gaze;

        /// <summary>Çiftin öbürü; öndeki kişi yolu seçer.</summary>
        public Pedestrian Partner;
        public bool Follows;

        public bool IsVisible => State != PedestrianState.Inside;

        public bool OnCrossing { get; internal set; }

        internal readonly List<int> Route = new List<int>();
        internal int Leg;
        internal PedestrianGoal Goal;
        internal readonly List<int> Recent = new List<int>();
        internal float Pace;
        internal float Side;
        internal float Ease = 1f;
        internal float Timer;
        internal float Think;
        internal float Stuck;
        internal float Ghost;
        internal bool Replanned;
        /// <summary>Son adımların hedefi (durma yeri, bankın önü).</summary>
        internal Vector2 Anchor;

        /// <summary>Koridorda tutulan yan konum (m, sağ artı).</summary>
        internal float Lane;

        internal float Fright;
        internal Vector2 FrightAt;
        internal float GazeTimer;
        internal PedestrianState After;
        internal readonly List<Vector3> Trail = new List<Vector3>();

        public Vector2 Forward => new Vector2(Mathf.Sin(Yaw * Mathf.Deg2Rad), Mathf.Cos(Yaw * Mathf.Deg2Rad));

        /// <summary>Şu anki hedefin numarası (test ve tanı).</summary>
        public int GoalKey => Goal.Key;
    }

    public enum PedestrianGoalKind
    {
        None = 0,
        Door = 1,
        Spot = 2,
        Seat = 3
    }

    public readonly struct PedestrianGoal
    {
        public readonly PedestrianGoalKind Kind;
        public readonly int Index;
        public readonly int Node;

        public PedestrianGoal(PedestrianGoalKind kind, int index, int node)
        {
            Kind = kind;
            Index = index;
            Node = node;
        }

        public int Key => (int)Kind * 1000 + Index;
    }
}
