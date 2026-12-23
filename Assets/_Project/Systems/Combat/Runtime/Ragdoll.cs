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

        [Tooltip("Yakasından kaldırılınca göğsün dikleşme hızı (1/sn).")]
        [SerializeField, Min(1f)] private float _straightenSpeed = 12f;

        private readonly List<Pose> _localPoses = new List<Pose>();
        private Rigidbody _chest;
        private Pose _chestRest;
        private bool _active;
        private bool _heldUp;
        private bool _carriedHere;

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
                if (body != _pelvis && body.name == "Chest")
                {
                    _chest = body;
                    _chestRest = _localPoses[_localPoses.Count - 1];
                }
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
            SetInterpolation(_pelvis, _carriedHere);
            foreach (var limb in _limbs)
            {
                if (limb != null)
                {
                    SetInterpolation(limb, false);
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

        /// <summary>
        /// Yakasından tutulurken gövde dik ve katı durur; baş, kollar ve bacaklar sarkar (her makinede). Tutan makinede
        /// (<paramref name="carriedHere"/>) pelvis fizik adımlarıyla taşınır, arası yumuşatılır.
        /// </summary>
        public void HoldUp(bool held, bool carriedHere)
        {
            held &= _active;
            _carriedHere = held && carriedHere;
            if (_chest == null)
            {
                return;
            }

            if (_heldUp != held)
            {
                _heldUp = held;
                ResetVelocity(_chest);
                _chest.isKinematic = held || !_active;
            }

            if (held)
            {
                var ease = 1f - Mathf.Exp(-_straightenSpeed * Time.deltaTime);
                var chest = _chest.transform;
                chest.localPosition = Vector3.Lerp(chest.localPosition, _chestRest.position, ease);
                chest.localRotation = Quaternion.Slerp(chest.localRotation, _chestRest.rotation, ease);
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
        public void Launch(Vector3 velocity) => Launch(velocity, 4f);

        /// <summary>Elden bırakıldı ya da fırlatıldı: göğüs çözülür; fırlatmada bütün beden birlikte uçar.</summary>
        public void LetGo(Vector3 velocity)
        {
            HoldUp(false, false);
            if (velocity.sqrMagnitude > 0f)
            {
                Launch(velocity, 0f);
            }
        }

        private void Launch(Vector3 velocity, float spin)
        {
            foreach (var body in AllBodies())
            {
                if (!body.isKinematic)
                {
                    body.linearVelocity = velocity;
                    body.angularVelocity = Random.insideUnitSphere * spin;
                }
            }
        }

        private static void SetInterpolation(Rigidbody body, bool movedByPhysics)
        {
            var wanted = body.isKinematic && !movedByPhysics ? RigidbodyInterpolation.None : RigidbodyInterpolation.Interpolate;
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
