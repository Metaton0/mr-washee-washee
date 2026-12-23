using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Mekan kedisi (#145, docs/30): noktalar, süreler, ağırlıklar, itme. Kodda sayı yok.</summary>
    [CreateAssetMenu(fileName = "CatConfig", menuName = "MrWashee/Venue/Cat Config")]
    public sealed class CatConfig : ScriptableObject
    {
        [Tooltip("Gidebildiği noktalar (dünya konumu). Zemin: çamaşırhane, müşteri sırasının dışı; uyku: kurutucunun üstü, bekleme sandalyesi; raf: tezgahın boş ucu, depo rafı; nöbet: gazino dolabının önü, geçenin yanı. Yüksektekinin dibi, eşyanın kenarı ikisinin ortasına gelecek kadar uzaktadır.")]
        [SerializeField] private List<CatSpot> _spots = new List<CatSpot>
        {
            new CatSpot(new Vector3(-1.5f, 0f, 5.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(1.5f, 0f, 7.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(0.4f, 0f, 8.7f), CatSpotKind.Floor),
            new CatSpot(new Vector3(-4f, 0f, 8.5f), CatSpotKind.Floor, VenueRooms.LaundromatLeft),
            new CatSpot(new Vector3(2.6f, 0f, 5.2f), CatSpotKind.Floor),
            new CatSpot(new Vector3(5.6f, 1.82f, 2.6f), CatSpotKind.Sleep, new Vector3(4.75f, 0f, 3f), 270f),
            new CatSpot(new Vector3(5.6f, 1.82f, 5.4f), CatSpotKind.Sleep, new Vector3(4.75f, 0f, 5f), 270f),
            new CatSpot(new Vector3(-5.57f, 0.46f, 6.52f), CatSpotKind.Sleep, new Vector3(-5f, 0f, 6.85f), 180f, VenueRooms.LaundromatLeft),
            new CatSpot(new Vector3(-2.66f, 1.115f, 3.77f), CatSpotKind.Shelf, new Vector3(-1.35f, 0f, 3.77f), 90f),
            new CatSpot(new Vector3(-5.71f, 1.945f, 11.12f), CatSpotKind.Shelf, new Vector3(-4.95f, 0f, 11.12f), 90f),
            new CatSpot(new Vector3(2.35f, 0f, 13.1f), CatSpotKind.Guard, new Vector3(2.35f, 0f, 13.1f), 180f)
        };

        [Min(0)][SerializeField] private int _startSpot;

        [Tooltip("Çevresinden dolaştığı eşyalar. İlki çamaşırhanenin ortası (kurulum scripti yazar); sonra katlama masası, kayıp eşya kutusu (arka duvarın dibi), kapı yanındaki kumaş yığını, depodaki koliler.")]
        [SerializeField] private List<CatObstacle> _obstacles = new List<CatObstacle>
        {
            new CatObstacle(new Vector3(0f, 0f, 6f), 1.05f),
            new CatObstacle(new Vector3(-1.5f, 0f, 8.3f), 0.9f),
            new CatObstacle(new Vector3(-0.1f, 0f, 9.7f), 0.5f),
            new CatObstacle(new Vector3(2f, 0f, 9.4f), 0.45f),
            new CatObstacle(new Vector3(-2.6f, 0f, 12f), 0.7f)
        };

        [Tooltip("Çamaşırhane ile depo arasındaki geçişin iki ağzı: öbür odaya buradan geçer.")]
        [SerializeField] private CatDoor _door = new CatDoor(new Vector3(3f, 0f, 9f), new Vector3(3f, 0f, 10.6f));

        [Header("Hareket")]
        [Min(0.05f)][SerializeField] private float _walkSpeed = 0.9f;
        [Tooltip("Zıplama ve inme hızı, dibi ile nokta arasında (m/sn).")]
        [Min(0.1f)][SerializeField] private float _hopSpeed = 2.6f;
        [Tooltip("Zıplamadan önce çömelme (sn).")]
        [Min(0f)][SerializeField] private float _crouchSeconds = 0.25f;
        [Tooltip("Zıplarken gövdenin en fazla eğimi (derece).")]
        [Range(0f, 80f)][SerializeField] private float _hopPitch = 50f;
        [Tooltip("Dönme hızı (derece/sn).")]
        [Min(1f)][SerializeField] private float _turnSpeed = 400f;
        [Tooltip("Zıplama klibinde ayakların yerden kesildiği ve yeniden bastığı an (klibin 0-1'i).")]
        [SerializeField] private Vector2 _jumpClip = new Vector2(0.3f, 0.68f);

        [Header("Süreler (sn)")]
        [Min(0f)][SerializeField] private float _idleMin = 4f;
        [Min(0f)][SerializeField] private float _idleMax = 10f;
        [Min(0f)][SerializeField] private float _sleepMin = 25f;
        [Min(0f)][SerializeField] private float _sleepMax = 60f;
        [Min(0f)][SerializeField] private float _knockDuration = 2.5f;
        [Min(0f)][SerializeField] private float _petDuration = 3f;
        [Min(0f)][SerializeField] private float _petCooldown = 4f;

        [Header("Ne yapacağı (ağırlık)")]
        [Min(0f)][SerializeField] private float _floorWeight = 5f;
        [Min(0f)][SerializeField] private float _sleepWeight = 3f;
        [Min(0f)][SerializeField] private float _shelfWeight = 1f;

        [Header("Eşya itme (host fiziği)")]
        [Min(0f)][SerializeField] private float _knockRadius = 0.6f;
        [Min(0f)][SerializeField] private float _knockImpulse = 0.6f;

        [Header("Görünüş (greybox, Cozy paleti)")]
        [Tooltip("Kedi modelinin ölçeği.")]
        [SerializeField, Min(0.01f)] private float _modelScale = 1f;
        [Tooltip("Sevme/etkileşim alanı yarıçapı (m).")]
        [Min(0.1f)][SerializeField] private float _interactRadius = 0.35f;

        [Header("Ağ")]
        [Tooltip("Host kedinin yerini kaç saniyede bir düzeltir (istemci arada kendi yürütür).")]
        [Min(0.1f)][SerializeField] private float _syncInterval = 1f;

        public IReadOnlyList<CatSpot> Spots => _spots;
        public int StartSpot => _startSpot;
        public IReadOnlyList<CatObstacle> Obstacles => _obstacles;
        public float KnockRadius => _knockRadius;
        public float KnockImpulse => _knockImpulse;
        public float SyncInterval => _syncInterval;
        public CatDoor Door => _door;
        public Vector2 JumpClip => _jumpClip;
        public float ModelScale => _modelScale;
        public float InteractRadius => _interactRadius;

        public CatRules CreateRules() => new CatRules(_walkSpeed, _hopSpeed, _turnSpeed, _crouchSeconds, _hopPitch, _idleMin, _idleMax, _sleepMin, _sleepMax,
            _knockDuration, _petDuration, _petCooldown, _floorWeight, _sleepWeight, _shelfWeight);
    }
}
