using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Masanın başında oyuncu var mı? Host'ta masanın çevresindeki kutuda bir oyuncu (<see cref="CharacterController"/>;
    /// müşteriler NavMeshAgent ile yürür, onlarda yok) arar ve <see cref="CasinoTables.SetAttended"/>'e bildirir.
    /// Masanın (<c>TableSlot_N</c>) üstüne konur.
    /// </summary>
    public sealed class TableAttendanceZone : MonoBehaviour
    {
        [SerializeField] private TablesController _controller;

        [Tooltip("0'dan masa sırası (TableSlot_N için N-1).")]
        [Min(0)] [SerializeField] private int _tableIndex;

        private readonly Collider[] _hits = new Collider[16];
        private float _nextCheck;

        private void Update()
        {
            var tables = _controller != null ? _controller.Tables : null;
            if (tables == null || !_controller.IsHost || Time.time < _nextCheck || _tableIndex >= tables.MaxTables)
            {
                return;
            }

            var config = _controller.Config;
            _nextCheck = Time.time + config.AttendanceCheckSeconds;
            tables.SetAttended(_tableIndex, HasPlayer(config.AttendanceHalfExtents));
        }

        private bool HasPlayer(Vector3 halfExtents)
        {
            var count = Physics.OverlapBoxNonAlloc(transform.position, halfExtents, _hits, transform.rotation, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (_hits[i] is CharacterController)
                {
                    return true;
                }
            }

            return false;
        }

        private void OnDrawGizmosSelected()
        {
            if (_controller == null || _controller.Config == null)
            {
                return;
            }

            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(Vector3.zero, _controller.Config.AttendanceHalfExtents * 2f);
        }
    }
}
