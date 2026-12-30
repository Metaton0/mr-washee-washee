using System.Collections.Generic;
using FishNet.Object;
using FishNet.Object.Synchronizing;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Venue
{
    /// <summary>
    /// Menteşeli yaylı kapı (#199, Öneri): itince öbür yana açılır, bırakınca yay geri getirir ve birkaç kez sallanır.
    /// Kanadın fiziği (<see cref="HingeJoint"/>) yalnızca host'ta; açı <see cref="SyncVar{T}"/> ile gider, istemcide kanat
    /// kinematiktir ve açıyı izler (docs/09 kalıbı).
    /// </summary>
    /// <remarks>
    /// Oyuncu, müşteri ve ragdoll kanada takılmaz: çarpışmaları host'ta kapatılır, kapıyı yaklaşınca iterler
    /// (<see cref="SpringDoorLogic"/>). Böylece oyuncunun tahminli hareketi, müşteri NavMesh yolu ve kapıdan fırlatılan NPC'nin
    /// "dışarı atıldı" sayılması (docs/13) kapıdan etkilenmez. Fırlatılan eşya kanada gerçekten çarpar.
    /// </remarks>
    public sealed class SpringDoor : NetworkBehaviour
    {
        [SerializeField] private SpringDoorConfig _config;

        [Tooltip("Menteşe noktasında pivot; kapalıyken yerel dönüşü sıfır, kanat yerel +X'e uzanır.")]
        [SerializeField] private Rigidbody _leaf;
        [SerializeField] private HingeJoint _hinge;
        [SerializeField] private Collider _leafCollider;

        [Tooltip("Boşluğun genişliği (m).")]
        [SerializeField, Min(0.5f)] private float _width = 1.25f;

        private readonly SyncVar<float> _angle = new SyncVar<float>(0f, new SyncTypeSettings(0.05f));
        private readonly SpringDoorLogic _logic = new SpringDoorLogic();
        private readonly Collider[] _nearby = new Collider[96];
        private Dictionary<Collider, Vector3> _last = new Dictionary<Collider, Vector3>();
        private Dictionary<Collider, Vector3> _now = new Dictionary<Collider, Vector3>();
        private float _shown;

        public SpringDoorConfig Config => _config;

        /// <summary>Kanadın kapalı duruştan açısı (derece): + kanat +Z'ye açık.</summary>
        public float Angle => _leaf != null ? -Mathf.DeltaAngle(0f, _leaf.transform.localEulerAngles.y) : 0f;

        private void Awake() => Simulate(false);

        public override void OnStartServer()
        {
            base.OnStartServer();
            Simulate(true);
        }

        public override void OnStopServer()
        {
            base.OnStopServer();
            Simulate(false);
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            if (!IsServerInitialized)
            {
                _shown = _angle.Value;
            }
        }

        /// <summary>Host: kanat serbest. İstemci: kinematik ve yalnızca görüntü (oyuncu tahmini kanada takılmasın).</summary>
        public void Simulate(bool on)
        {
            if (_leaf == null)
            {
                return;
            }

            _leaf.isKinematic = !on;
            if (_leafCollider != null)
            {
                _leafCollider.isTrigger = !on;
            }

            Drive(0);
        }

        private void FixedUpdate()
        {
            if (_config == null || !IsServerInitialized)
            {
                return;
            }

            Step(Time.fixedDeltaTime);
            var angle = Angle;
            if (Mathf.Abs(angle - _angle.Value) >= _config.SyncStep || (_angle.Value != 0f && Mathf.Abs(angle) < 0.2f))
            {
                _angle.Value = Mathf.Abs(angle) < 0.2f ? 0f : angle;
            }
        }

        private void Update()
        {
            if (_config == null || _leaf == null || !IsClientOnlyInitialized)
            {
                return;
            }

            _shown = Mathf.Lerp(_shown, _angle.Value, 1f - Mathf.Exp(-_config.ClientFollow * Time.deltaTime));
            _leaf.transform.localRotation = Quaternion.Euler(0f, -_shown, 0f);
        }

        /// <summary>Host: bir fizik adımı. Yakındakileri bulur, kapıyı kimin ittiğine karar verir, yayı kurar.</summary>
        public void Step(float deltaTime)
        {
            var reach = _config.MaxReach;
            var rules = _config.Rules;
            var center = transform.TransformPoint(new Vector3(_width / 2f, 1.1f, 0f));
            var count = Physics.OverlapBoxNonAlloc(center, new Vector3(_width / 2f, 1f, reach), _nearby, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            _logic.Begin();
            _now.Clear();
            for (var i = 0; i < count; i++)
            {
                var body = _nearby[i];
                if (body == _leafCollider || !IsCharacter(body))
                {
                    continue;
                }

                // Çarpıştırıcı kapanıp açılınca Unity bu ayarı unutur; bu yüzden her adımda.
                Physics.IgnoreCollision(_leafCollider, body, true);
                var position = transform.InverseTransformPoint(body.bounds.center);
                _now[body] = position;
                var speed = deltaTime > 0f && _last.TryGetValue(body, out var before) ? (position.z - before.z) / deltaTime : 0f;
                _logic.Add(position.z, speed, rules);
            }

            (_last, _now) = (_now, _last);
            Drive(_logic.End());
        }

        /// <summary>Yayın hedefi: <paramref name="direction"/> yönünde açık, 0 ise kapalı.</summary>
        public void Drive(int direction)
        {
            if (_hinge == null || _config == null)
            {
                return;
            }

            var spring = _hinge.spring;
            spring.spring = direction != 0 ? _config.PushSpring : _config.ReturnSpring;
            spring.damper = direction != 0 ? _config.PushDamper : _config.ReturnDamper;
            spring.targetPosition = -direction * _config.MaxAngle;
            _hinge.spring = spring;
            _hinge.useSpring = true;
            if (!_leaf.isKinematic)
            {
                _leaf.WakeUp();
            }
        }

        private static bool IsCharacter(Collider body) =>
            body is CharacterController || body.GetComponentInParent<NavMeshAgent>() != null ||
            body.GetComponentInParent<CharacterController>() != null;
    }
}
