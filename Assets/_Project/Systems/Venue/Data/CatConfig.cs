using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>Mekan kedisi (#145, docs/30): noktalar, süreler, ağırlıklar, itme. Kodda sayı yok.</summary>
    [CreateAssetMenu(fileName = "CatConfig", menuName = "MrWashee/Venue/Cat Config")]
    public sealed class CatConfig : ScriptableObject
    {
        [Tooltip("Gidebildiği noktalar (dünya konumu). Zemin: çamaşırhane; uyku: makine üstü, bank; raf: tezgah, depo rafı; nöbet: gazino dolabının önü.")]
        [SerializeField] private List<CatSpot> _spots = new List<CatSpot>
        {
            new CatSpot(new Vector3(0f, 0f, 2.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(-1.5f, 0f, 5.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(1.5f, 0f, 7.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(-4f, 0f, 8.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(2.5f, 0f, 3.5f), CatSpotKind.Floor),
            new CatSpot(new Vector3(5.6f, 0.9f, 2.5f), CatSpotKind.Sleep),
            new CatSpot(new Vector3(5.6f, 0.9f, 5.5f), CatSpotKind.Sleep),
            new CatSpot(new Vector3(-5.65f, 0.44f, 6f), CatSpotKind.Sleep),
            new CatSpot(new Vector3(-2.5f, 1.11f, 3.4f), CatSpotKind.Shelf),
            new CatSpot(new Vector3(-5.75f, 2f, 11f), CatSpotKind.Shelf),
            new CatSpot(new Vector3(3f, 0f, 12.9f), CatSpotKind.Guard)
        };

        [Min(0)][SerializeField] private int _startSpot;

        [Header("Hareket")]
        [Min(0.05f)][SerializeField] private float _walkSpeed = 0.9f;
        [Tooltip("Hedefe bu kadar kala zıplar (yükseklik değişir).")]
        [Min(0f)][SerializeField] private float _hopDistance = 0.8f;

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
        [SerializeField] private Color _furColor = new Color(0.96f, 0.66f, 0.38f);
        [SerializeField] private Color _accentColor = new Color(0.20f, 0.14f, 0.12f);
        [Tooltip("Sevme/etkileşim alanı yarıçapı (m).")]
        [Min(0.1f)][SerializeField] private float _interactRadius = 0.35f;

        [Header("Ağ")]
        [Tooltip("Host kedinin yerini kaç saniyede bir düzeltir (istemci arada kendi yürütür).")]
        [Min(0.1f)][SerializeField] private float _syncInterval = 1f;

        public IReadOnlyList<CatSpot> Spots => _spots;
        public int StartSpot => _startSpot;
        public float KnockRadius => _knockRadius;
        public float KnockImpulse => _knockImpulse;
        public float SyncInterval => _syncInterval;
        public float WalkSpeed => _walkSpeed;
        public float HopDistance => _hopDistance;
        public Color FurColor => _furColor;
        public Color AccentColor => _accentColor;
        public float InteractRadius => _interactRadius;

        public CatRules CreateRules() => new CatRules(_walkSpeed, _hopDistance, _idleMin, _idleMax, _sleepMin, _sleepMax,
            _knockDuration, _petDuration, _petCooldown, _floorWeight, _sleepWeight, _shelfWeight);
    }
}
