using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Venue
{
    /// <summary>
    /// Gazino girişinin kapalı perdesi (karar Ferhat, 2026-12-30, #209). Yakından geçen oyuncu, müşteri ve atılan eşya kumaşı aralar.
    /// Her makinede kendi başına çalışır: yalnızca görüntüdür, çarpışması yoktur, ağdan bir şey göndermez.
    /// </summary>
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ClothCurtain : MonoBehaviour
    {
        /// <summary>Kumaşın kit modeli (<c>Art/Kit/~Source/perde_kapali.py</c>).</summary>
        public const string ModelName = "CurtainCloth";

        [SerializeField] private CurtainConfig _config;

        private readonly Collider[] _hits = new Collider[64];
        private readonly List<CurtainBody> _bodies = new();
        private Dictionary<Collider, Vector3> _lastCenters = new();
        private Dictionary<Collider, Vector3> _centers = new();
        private CurtainSim _sim;
        private CurtainSkin _skin;
        private Mesh _mesh;

        public CurtainConfig Config => _config;

        public void Configure(CurtainConfig config) => _config = config;

        private void Awake()
        {
            var filter = GetComponent<MeshFilter>();
            if (_config == null || filter.sharedMesh == null || !filter.sharedMesh.isReadable)
            {
                Debug.LogError("[ClothCurtain] Ayar yok ya da model okunamıyor (Read/Write)", this);
                enabled = false;
                return;
            }

            _mesh = Instantiate(filter.sharedMesh);
            _mesh.name = ModelName + " (kumaş)";
            _mesh.MarkDynamic();
            _skin = CurtainSkin.Create(_config.Settings, _mesh.vertices, _mesh.normals, _mesh.tangents, _mesh.uv, out _sim);
            var bounds = _mesh.bounds;
            bounds.Expand(new Vector3(0f, 0f, _config.Probe.z * 2f));
            _mesh.bounds = bounds;
            filter.sharedMesh = _mesh;
        }

        private void OnDestroy()
        {
            if (_mesh != null)
            {
                Destroy(_mesh);
            }
        }

        private void LateUpdate()
        {
            CollectBodies(Time.deltaTime);
            if (!_sim.Tick(Time.deltaTime, _bodies))
            {
                return;
            }

            _skin.Update();
            _mesh.SetVertices(_skin.Vertices, 0, _skin.Vertices.Length, UnityEngine.Rendering.MeshUpdateFlags.DontRecalculateBounds);
            _mesh.SetNormals(_skin.Normals);
            _mesh.SetTangents(_skin.Tangents);
        }

        private void CollectBodies(float dt)
        {
            _bodies.Clear();
            (_lastCenters, _centers) = (_centers, _lastCenters);
            _centers.Clear();
            var probe = _config.Probe;
            var middle = transform.TransformPoint(new Vector3(0f, probe.y, _skin.Depth));
            var count = Physics.OverlapBoxNonAlloc(middle, probe, _hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var hit = _hits[i];
                if (hit.attachedRigidbody == null && hit is not CharacterController)
                {
                    continue; // Duvar, zemin, raf.
                }

                var bounds = hit.bounds;
                var center = transform.InverseTransformPoint(bounds.center);
                center.z -= _skin.Depth;
                _centers[hit] = center;
                var radius = Mathf.Max(bounds.extents.x, bounds.extents.z);
                if (!_sim.Touches(center, radius))
                {
                    continue;
                }

                var velocity = dt > 0f && _lastCenters.TryGetValue(hit, out var last) ? (center - last) * (1f / dt) : Vector3.zero;
                _bodies.Add(new CurtainBody { Center = center, Radius = radius, HalfHeight = bounds.extents.y, Velocity = velocity });
            }
        }
    }
}
