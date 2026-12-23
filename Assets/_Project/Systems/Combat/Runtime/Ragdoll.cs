using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Combat
{
    /// <summary>
    /// Greybox ragdoll: pelvis + gövde, baş, kollar, bacaklar (CharacterJoint, Unity Ragdoll Wizard yöntemi).
    /// Ayaktayken tüm parçalar kinematik ve duruşunda; ragdoll'da uzuvlar her makinede yerelde simüle edilir.
    /// Pelvisin fiziğini <see cref="MrWashee.Player.GrabbableBody"/> yönetir (yalnızca o ağda senkron, docs/13).
    /// </summary>
    public sealed class Ragdoll : MonoBehaviour
    {
        [SerializeField] private Rigidbody _pelvis;
        [Tooltip("Pelvis dışındaki parçalar.")]
        [SerializeField] private Rigidbody[] _limbs = new Rigidbody[0];
        [Tooltip("Ayaktayken kullanılan tek kapsül (NavMesh ajanı ve oyuncu çarpışması). Ragdoll'da kapanır.")]
        [SerializeField] private Collider _standingCollider;

        private readonly List<Pose> _localPoses = new List<Pose>();
        private bool _active;

        public Rigidbody Pelvis => _pelvis;

        public bool Active => _active;

        public Vector3 PelvisPosition => _pelvis != null ? _pelvis.transform.position : transform.position;

        /// <summary>Pelvisin hızı. Kinematik (başka makinenin simüle ettiği) pelviste konum farkından.</summary>
        public float PelvisSpeed => _pelvis != null && !_pelvis.isKinematic ? _pelvis.linearVelocity.magnitude : _observedSpeed;

        private Vector3 _lastPelvis;
        private float _observedSpeed;

        private void Awake()
        {
            foreach (var body in AllBodies())
            {
                _localPoses.Add(new Pose(body.transform.localPosition, body.transform.localRotation));
                body.interpolation = RigidbodyInterpolation.None;
                body.collisionDetectionMode = CollisionDetectionMode.ContinuousSpeculative;
            }

            if (_standingCollider != null)
            {
                foreach (var body in AllBodies())
                {
                    foreach (var part in body.GetComponents<Collider>())
                    {
                        Physics.IgnoreCollision(_standingCollider, part, true);
                    }
                }
            }

            SetActive(false);
        }

        private void FixedUpdate()
        {
            if (_pelvis == null)
            {
                return;
            }

            // Ara değerleme yalnızca simüle edilen parçada: kinematik parçada açık kalırsa transform'u eski fizik
            // pozuna geri yazar, ayaktaki NPC yürürken pelvis geride kalır.
            SetInterpolation(_pelvis);
            foreach (var limb in _limbs)
            {
                if (limb != null)
                {
                    SetInterpolation(limb);
                }
            }

            var position = _pelvis.transform.position;
            _observedSpeed = Time.fixedDeltaTime > 0f ? (position - _lastPelvis).magnitude / Time.fixedDeltaTime : 0f;
            _lastPelvis = position;
        }

        /// <summary>Ragdoll aç/kapat (her makinede). Kapanınca duruşa döner.</summary>
        public void SetActive(bool active)
        {
            _active = active;
            foreach (var limb in _limbs)
            {
                if (limb == null)
                {
                    continue;
                }

                if (!active)
                {
                    ResetVelocity(limb);
                }

                limb.isKinematic = !active;
            }

            if (_standingCollider != null)
            {
                _standingCollider.enabled = !active;
            }

            if (!active)
            {
                RestorePose();
            }
        }

        /// <summary>Tüm parçaları ayaktaki duruşuna koyar (pelvis dahil).</summary>
        public void RestorePose()
        {
            var i = 0;
            foreach (var body in AllBodies())
            {
                if (i < _localPoses.Count)
                {
                    body.transform.localPosition = _localPoses[i].position;
                    body.transform.localRotation = _localPoses[i].rotation;

                    // Bekleyen bir MovePosition / fizik pozu transform'u bir sonraki adımda geri yazmasın.
                    body.position = body.transform.position;
                    body.rotation = body.transform.rotation;
                }

                if (!body.isKinematic)
                {
                    ResetVelocity(body);
                }

                i++;
            }

            if (_pelvis != null)
            {
                _lastPelvis = _pelvis.transform.position;
            }
        }

        /// <summary>Parçaların en yüksek hızını ve ayrılma itmesini sınırlar; duvara sıkışan beden zeminden geçip gitmesin.</summary>
        public void Limit(float maxSpeed, float maxPushOut)
        {
            foreach (var body in AllBodies())
            {
                body.maxLinearVelocity = maxSpeed;
                body.maxDepenetrationVelocity = maxPushOut;
            }
        }

        /// <summary>Simüle edilen (kinematik olmayan) tüm parçalara aynı hızı verir: bütün beden birlikte uçar.</summary>
        public void Launch(Vector3 velocity)
        {
            foreach (var body in AllBodies())
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = velocity;
                    body.angularVelocity = Random.insideUnitSphere * 4f;
                }
            }
        }

        private static void SetInterpolation(Rigidbody body)
        {
            var wanted = body.isKinematic ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
            if (body.interpolation != wanted)
            {
                body.interpolation = wanted;
            }
        }

        private static void ResetVelocity(Rigidbody body)
        {
            if (body.isKinematic)
            {
                return;
            }

            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
        }

        private IEnumerable<Rigidbody> AllBodies()
        {
            if (_pelvis != null)
            {
                yield return _pelvis;
            }

            foreach (var limb in _limbs)
            {
                if (limb != null)
                {
                    yield return limb;
                }
            }
        }

#if UNITY_EDITOR
        /// <summary>Yalnızca prefab kurulumu (editör aracı) için.</summary>
        public void EditorSetup(Rigidbody pelvis, Rigidbody[] limbs, Collider standing)
        {
            _pelvis = pelvis;
            _limbs = limbs;
            _standingCollider = standing;
        }
#endif
    }
}
