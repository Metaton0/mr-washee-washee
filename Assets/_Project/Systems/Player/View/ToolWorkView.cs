using MrWashee.Characters;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Player
{
    /// <summary>
    /// Makine tamirinde oyuncunun elinde İngiliz anahtarı belirir ve vidayı çevirir (<see cref="HandWork"/>, #218): kendi
    /// ekranında sağ elinde (<see cref="FistsView"/> sorar), başkalarının ekranında karakterinin elinde. Yalnızca görünüş;
    /// tamirin süresini makine sayar, uzaklaşan oyuncunun eli çekilir ama tamir sürer.
    /// </summary>
    [DefaultExecutionOrder(-5)] // CarriedItemView elleri bıraktıktan sonra, CharacterView yerleştirmeden önce.
    public sealed class ToolWorkView : MonoBehaviour
    {
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private FistsView _fists;
        [SerializeField] private CharacterView _character;

        private Transform _own;
        private Transform _world;
        private HandJob _job;
        private bool _working;
        private bool _squatting;
        private float _seconds;
        private float _ownShown;
        private float _worldShown;
        private Pose _worldPose;

        /// <summary>Oyuncu şu an elinde aletle çalışıyor: elindeki küçük eşya (içki) bu sırada görünmez.</summary>
        public bool IsWorking => _working;

        private ToolSettings Settings => _movement.Config.Tool;

        private void Awake()
        {
            if (_fists != null)
            {
                _fists.Tool = this;
            }
        }

        private void LateUpdate()
        {
            var settings = Settings;
            var body = _movement.transform;
            var working = settings.Wrench != null
                && HandWork.TryGetNearest(_avatar.Id.Value, body.position, out var job)
                && Begin(job)
                && GrabbableBody.HeldBy(_movement.OwnerId) == null
                && !_character.IsDown
                && WrenchTurn.IsAtWork(body.position, body.forward, _job.Point, settings);
            _seconds = working && !_working && _ownShown <= 0f && _worldShown <= 0f ? 0f : _seconds + Time.deltaTime;
            _working = working;
            WorkCharacter(settings);
        }

        private bool Begin(HandJob job)
        {
            _job = job;
            return true;
        }

        /// <summary>Karakter: çömelip eğilir, sağ eli sapta. Kendi karakterinde yalnızca duruş (gölge).</summary>
        private void WorkCharacter(in ToolSettings settings)
        {
            if (_working && _character.TryGetShoulder(false, out var shoulder))
            {
                var root = _character.transform;
                var bolt = root.InverseTransformPoint(_job.Point) - shoulder;
                bolt = shoulder + WrenchTurn.WithinReach(bolt, bolt, settings.ArmDistance, 0f);
                _worldPose = WrenchTurn.Place(root.TransformPoint(bolt), _job.Normal, Vector3.up, _seconds, settings);
                var grip = WrenchTurn.Grip(_worldPose, 1f, settings);
                var hand = CarryPoses.Grip(root.InverseTransformPoint(grip.Point), root.InverseTransformDirection(grip.Thumb), true, shoulder, 1f);
                _character.SetHandling(new SeatActing { Right = hand, Lean = settings.Lean }, false);
                _character.SetSquat(settings.Squat);
                _squatting = true;
            }
            else if (_squatting)
            {
                _character.SetSquat(0f);
                _squatting = false;
            }

            _worldShown = Toward(_worldShown, _working && !_avatar.IsOwner, settings);
            Show(ref _world, transform, _worldShown, 1f, true, settings);
            if (_world != null)
            {
                _world.SetPositionAndRotation(_worldPose.position, _worldPose.rotation);
            }
        }

        /// <summary>
        /// Ekrandaki sağ el için (her karede, kamera yerini aldıktan sonra): anahtarı yerleştirir, elin sapı tuttuğu yeri verir.
        /// </summary>
        /// <param name="eye">Kamera.</param>
        /// <param name="handFree">El başka işte değil (yumruk, itme).</param>
        public bool TryHoldOwn(Transform eye, bool handFree, out HandGrip grip)
        {
            var settings = Settings;
            var working = _working && handFree;
            grip = default;
            _ownShown = Toward(_ownShown, working, settings);
            Show(ref _own, eye, _ownShown, settings.OwnScale, false, settings);
            if (!working)
            {
                return false;
            }

            var bolt = WrenchTurn.WithinReach(eye.InverseTransformPoint(_job.Point), Vector3.forward, settings.OwnDistance, settings.OwnAngle);
            var toEye = -eye.TransformDirection(bolt.normalized);
            var normal = Vector3.Slerp(_job.Normal, toEye, settings.OwnFacing);
            var pose = WrenchTurn.Place(eye.TransformPoint(bolt), normal, eye.up, _seconds, settings);
            _own.SetPositionAndRotation(pose.position, pose.rotation);
            grip = WrenchTurn.Grip(pose, settings.OwnScale, settings);
            return true;
        }

        private static float Toward(float shown, bool on, in ToolSettings settings) =>
            Mathf.MoveTowards(shown, on ? 1f : 0f, Time.deltaTime / settings.ShowSeconds);

        /// <summary>Anahtar büyüyerek belirir, küçülerek kaybolur.</summary>
        private static void Show(ref Transform tool, Transform parent, float shown, float scale, bool shadows, in ToolSettings settings)
        {
            if (tool == null)
            {
                if (shown <= 0f)
                {
                    return;
                }

                // Dönüş ve boy üst nesnede: FBX kökünün kendi dönüşü bozulmaz.
                tool = new GameObject("Wrench").transform;
                tool.SetParent(parent, false);
                foreach (var part in Instantiate(settings.Wrench, tool, false).GetComponentsInChildren<Renderer>())
                {
                    part.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                }
            }

            tool.gameObject.SetActive(shown > 0f);
            tool.localScale = Vector3.one * (scale * Mathf.SmoothStep(0f, 1f, shown));
        }

#if UNITY_EDITOR
        /// <summary>Kurulum scripti bağlar (Kurulum/Eller).</summary>
        public void EditorSetup(PlayerMovement movement, PlayerAvatar avatar, FistsView fists, CharacterView character)
        {
            _movement = movement;
            _avatar = avatar;
            _fists = fists;
            _character = character;
        }
#endif
    }
}
