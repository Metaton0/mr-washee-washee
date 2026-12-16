using System;
using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>Tek enkaz parçası (yerel): ömrü dolunca küçülür ve silinir.</summary>
    public sealed class DebrisPiece : MonoBehaviour
    {
        private float _lifetime;
        private float _shrink;
        private float _age;
        private Vector3 _startScale;
        private Action<DebrisPiece> _released;

        public void Begin(float lifetimeSeconds, float shrinkSeconds, Action<DebrisPiece> released)
        {
            _lifetime = Mathf.Max(0f, lifetimeSeconds);
            _shrink = Mathf.Clamp(shrinkSeconds, 0f, _lifetime);
            _released = released;
            _startScale = transform.localScale;
            _age = 0f;
        }

        private void Update()
        {
            _age += Time.deltaTime;
            var shrinkStart = _lifetime - _shrink;
            if (_age >= _lifetime)
            {
                Destroy(gameObject);
                return;
            }

            if (_shrink > 0f && _age > shrinkStart)
            {
                transform.localScale = _startScale * (1f - (_age - shrinkStart) / _shrink);
            }
        }

        private void OnDestroy() => _released?.Invoke(this);
    }
}
