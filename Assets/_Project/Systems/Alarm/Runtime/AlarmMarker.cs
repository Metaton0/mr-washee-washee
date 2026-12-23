using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>Saklanmayı bekleyen şeyin üstünde zıplayıp dönen ok. Yalnızca görünüş.</summary>
    public sealed class AlarmMarker : MonoBehaviour
    {
        [SerializeField] private Vector3 _bounce = new Vector3(0.14f, 2.2f, 90f);

        private Vector3 _rest;

        private void Awake() => _rest = transform.localPosition;

        private void Update()
        {
            transform.localPosition = _rest + Vector3.up * (Mathf.Abs(Mathf.Sin(Time.time * _bounce.y * Mathf.PI)) * _bounce.x);
            transform.localRotation = Quaternion.Euler(0f, Time.time * _bounce.z, 0f);
        }
    }
}
