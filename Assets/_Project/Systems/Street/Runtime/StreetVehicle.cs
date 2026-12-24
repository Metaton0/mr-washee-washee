using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Bir aracın görünüşü: gövde, dönen dört teker, ön tekerin direksiyonu, far ve fren lambası. Nereye gideceğini
    /// <see cref="TrafficSim"/> söyler. Collider yalnızca dururken açılır; araç kimseyi itmez.
    /// </summary>
    public sealed class StreetVehicle : MonoBehaviour
    {
        [SerializeField] private Transform _body;

        [Tooltip("Ön sol, ön sağ, arka sol, arka sağ: direksiyon noktası; ilk çocuğu döner.")]
        [SerializeField] private Transform[] _wheels = new Transform[0];
        [SerializeField] private Renderer _paintRenderer;
        [SerializeField] private int _paintIndex;

        [Tooltip("Bu araca yakışan renkler (paylaşılan malzemeler).")]
        [SerializeField] private Material[] _paints = new Material[0];
        [SerializeField] private GlowSlot[] _headLights = new GlowSlot[0];
        [SerializeField] private GlowSlot[] _tailLights = new GlowSlot[0];
        [SerializeField] private Collider _solid;

        [Tooltip("Motor sesi. Projede CC0 motor klibi yok: klip boşsa ses kapalı kalır.")]
        [SerializeField] private AudioSource _engine;

        private float _pitch;
        private bool _braking;
        private bool _lit;

        public Collider Solid => _solid;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(Transform body, Transform[] wheels, Renderer paintRenderer, int paintIndex, Material[] paints,
            GlowSlot[] headLights, GlowSlot[] tailLights, Collider solid, AudioSource engine)
        {
            _body = body;
            _wheels = wheels;
            _paintRenderer = paintRenderer;
            _paintIndex = paintIndex;
            _paints = paints;
            _headLights = headLights;
            _tailLights = tailLights;
            _solid = solid;
            _engine = engine;
        }

        /// <summary>Havuzdan çıkar: yeni renk, sönük fren.</summary>
        public void Begin(int seed)
        {
            _lit = false;
            _pitch = 0f;
            SetSolid(false);
            if (_paintRenderer != null && _paints.Length > 0)
            {
                var materials = _paintRenderer.sharedMaterials;
                materials[_paintIndex] = _paints[(int)((uint)seed % (uint)_paints.Length)];
                _paintRenderer.sharedMaterials = materials;
            }

            if (_engine != null)
            {
                _engine.enabled = _engine.clip != null;
                if (_engine.enabled)
                {
                    _engine.time = (uint)seed % 97u / 97f * _engine.clip.length; // Araçlar aynı anda aynı yerden çalmasın.
                }
            }
        }

        public void SetSolid(bool on)
        {
            if (_solid != null && _solid.enabled != on)
            {
                _solid.enabled = on;
            }
        }

        public void Apply(Car car, float roadHeight, StreetLifeConfig config, float dt)
        {
            var at = car.Position;
            var heading = car.Heading;
            var yaw = Mathf.Atan2(heading.x, heading.y) * Mathf.Rad2Deg;
            transform.localPosition = new Vector3(at.x, roadHeight, at.y);
            transform.localRotation = Quaternion.Euler(0f, yaw, 0f);

            var steer = car.DirectionAt(car.Kind.frontAxle);
            var turn = Mathf.DeltaAngle(yaw, Mathf.Atan2(steer.x, steer.y) * Mathf.Rad2Deg);
            var spin = Mathf.Repeat(car.Travelled / car.Kind.wheelRadius * Mathf.Rad2Deg, 360f);
            for (var i = 0; i < _wheels.Length; i++)
            {
                _wheels[i].localRotation = Quaternion.Euler(0f, i < 2 ? turn : 0f, 0f);
                _wheels[i].GetChild(0).localRotation = Quaternion.Euler(spin, 0f, 0f);
            }

            var pitch = car.Speed < 0.05f ? 0f : Mathf.Clamp(-car.Acceleration * config.BodyPitch, -config.MaxBodyPitch, config.MaxBodyPitch);
            _pitch = Mathf.Lerp(_pitch, pitch, 1f - Mathf.Exp(-6f * dt));
            _body.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            Light(car.Braking, config.Lights);
            if (_engine != null && _engine.enabled)
            {
                var share = Mathf.Clamp01(car.Speed / Mathf.Max(0.1f, config.Traffic.driving.cruiseSpeed));
                _engine.pitch = Mathf.Lerp(config.EnginePitch.x, config.EnginePitch.y, share);
                _engine.volume = Mathf.Lerp(config.EngineVolume.x, config.EngineVolume.y, share);
            }
        }

        private void Light(bool braking, StreetLifeConfig.LightLook look)
        {
            if (_lit && braking == _braking)
            {
                return;
            }

            _lit = true;
            _braking = braking;
            foreach (var slot in _headLights)
            {
                slot.Set(look.head);
            }

            foreach (var slot in _tailLights)
            {
                slot.Set(braking ? look.brake : look.tail);
            }
        }
    }
}
