using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>
    /// Sandalye: gelip geçen onu itebilir, oturan müşteri altına geri çeker (#159). Yeri <c>NetworkTransform</c> yayar.
    /// </summary>
    [RequireComponent(typeof(Rigidbody))]
    public sealed class Chair : MonoBehaviour, ISeatFurniture
    {
        [Tooltip("Kalkan kişi bu kadar (m) uzaklaşana kadar sandalye yerinde sabit kalır; yoksa gövdesi onu fırlatır.")]
        [SerializeField, Min(0.1f)] private float _leaveDistance = 0.9f;

        [Tooltip("Ayakların bastığı zemin (m).")]
        [SerializeField] private float _floorHeight;

        private Rigidbody _body;
        private BreakableProp _prop;
        private Transform _occupant;
        private Transform _leaving;

        public Vector3 Position => transform.position;

        public bool IsFree => !Body.isKinematic && (_prop == null || !_prop.IsBroken) && _occupant == null;

        private Rigidbody Body => _body != null ? _body : _body = GetComponent<Rigidbody>();

        private void Awake() => _prop = GetComponent<BreakableProp>();

        private void FixedUpdate()
        {
            if (Body.constraints == RigidbodyConstraints.None)
            {
                return;
            }

            if (Body.isKinematic)
            {
                Release();
            }
            else if (_occupant != null)
            {
                Follow();
            }
            else if (_leaving == null || Vector3.Distance(_leaving.position, transform.position) > _leaveDistance)
            {
                Release();
            }
        }

        private void Release()
        {
            Body.constraints = RigidbodyConstraints.None;
            _occupant = null;
            _leaving = null;
        }

        /// <inheritdoc />
        public void PullUnder(Transform occupant)
        {
            _occupant = occupant;
            _leaving = null;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            // Oturanın gövde parçaları içinde durduğu sandalyeyi itmesin.
            Body.constraints = RigidbodyConstraints.FreezeAll;
            Follow();
        }

        /// <inheritdoc />
        public void StandUp()
        {
            _leaving = _occupant;
            _occupant = null;
        }

        private void Follow()
        {
            var position = new Vector3(_occupant.position.x, _floorHeight, _occupant.position.z);
            var rotation = Quaternion.Euler(0f, _occupant.eulerAngles.y, 0f);
            transform.SetPositionAndRotation(position, rotation);
            Body.position = position;
            Body.rotation = rotation;
        }
    }
}
