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
        [Tooltip("Ayakların bastığı zemin (m).")]
        [SerializeField] private float _floorHeight;

        private Rigidbody _body;
        private BreakableProp _prop;
        private Transform _occupant;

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

            // Oturan yok olduysa ya da biri sandalyeyi eline aldıysa serbest; değilse oturanın son adımını izler.
            if (_occupant == null || Body.isKinematic)
            {
                StandUp();
            }
            else
            {
                Follow();
            }
        }

        /// <inheritdoc />
        public void PullUnder(Transform occupant)
        {
            _occupant = occupant;
            Body.linearVelocity = Vector3.zero;
            Body.angularVelocity = Vector3.zero;
            // Oturanın gövde parçaları içinde durduğu sandalyeyi itmesin.
            Body.constraints = RigidbodyConstraints.FreezeAll;
            Follow();
        }

        /// <inheritdoc />
        public void StandUp()
        {
            Body.constraints = RigidbodyConstraints.None;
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
