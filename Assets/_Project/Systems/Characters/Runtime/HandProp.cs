using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>
    /// NPC'nin elindeki eşya, yalnızca görünüş (sepet, çamaşır, torba). Verilen yerde durur; taşıyan yere serilirse olduğu yere
    /// düşer, kalkınca eline döner.
    /// </summary>
    public sealed class HandProp
    {
        private readonly float _pickUpSeconds;
        private Pose _fallen;
        private float _floor;
        private float _speed;
        private float _returning;
        private bool _dropped;

        /// <param name="item">Köken eşyanın altında (elden sarkan torbada sapında).</param>
        /// <param name="hang">Kökenden aşağı sarkan boy (m); düşünce bu kadar yukarıda kalır.</param>
        /// <param name="pickUpSeconds">Yerden ele dönüş süresi (sn).</param>
        public HandProp(Transform item, float hang, float pickUpSeconds)
        {
            Item = item;
            Hang = hang;
            _pickUpSeconds = Mathf.Max(0.01f, pickUpSeconds);
        }

        public Transform Item { get; }

        private float Hang { get; }

        /// <param name="held">Eşyanın elde duracağı yer (dünya).</param>
        /// <param name="down">Taşıyan yerde mi.</param>
        /// <param name="floor">Zeminin yüksekliği (dünya, m).</param>
        public void Place(Pose held, bool down, float floor, float deltaTime)
        {
            if (down)
            {
                Fall(floor, deltaTime);
                return;
            }

            _returning = _dropped ? 1f : Mathf.MoveTowards(_returning, 0f, deltaTime / _pickUpSeconds);
            _dropped = false;
            var back = Mathf.SmoothStep(0f, 1f, _returning);
            Item.SetPositionAndRotation(Vector3.Lerp(held.position, _fallen.position, back), Quaternion.Slerp(held.rotation, _fallen.rotation, back));
        }

        private void Fall(float floor, float deltaTime)
        {
            if (!_dropped)
            {
                _dropped = true;
                _speed = 0f;
                _floor = floor + Hang;
                _fallen = new Pose(Item.position, Quaternion.Euler(0f, Item.eulerAngles.y, 0f));
            }

            _speed -= Physics.gravity.y * deltaTime;
            _fallen.position.y = Mathf.Max(Mathf.Min(_floor, _fallen.position.y), _fallen.position.y - _speed * deltaTime);
            Item.SetPositionAndRotation(_fallen.position, _fallen.rotation);
        }
    }
}
