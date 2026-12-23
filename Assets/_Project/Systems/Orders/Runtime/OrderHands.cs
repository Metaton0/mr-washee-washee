using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>
    /// Kurye ve hırsızın elleri (#187): koliyi iki eliyle taşır, eğilip bırakır, eğilip kaldırır. Yalnızca görünüş: her makine kendi
    /// oynatır, ne yaptığını <see cref="OrderNpc"/>'den okur. Kuryenin kolisi görüntüdür: yere serilince düşer, bırakınca yerine gerçek
    /// paket doğar; hırsızın kaptığı gerçek paketi <see cref="OrderPackage"/> <see cref="Box"/>'a koyar.
    /// </summary>
    [RequireComponent(typeof(OrderNpc))]
    [DefaultExecutionOrder(-10)] // El duruşu CharacterView'den, kolinin yeri OrderPackage'dan önce belli olur.
    public sealed class OrderHands : MonoBehaviour
    {
        [SerializeField] private BoxMoves _moves = new BoxMoves();

        [Tooltip("Kuryenin taşıdığı koli (kökeni ortasında); hırsızda boş.")]
        [SerializeField] private GameObject _boxModel;

        private OrderNpc _npc;
        private CharacterView _view;
        private Transform _box;
        private Pose _fellFrom;
        private BoxAct _act;
        private float _seconds;
        private int _quarters;

        public BoxMoves Moves => _moves;

        /// <summary>Elleri kolide mi.</summary>
        public bool Holds => _act != BoxAct.None && _act != BoxAct.Dropped;

        /// <summary>Kolinin ortası (dünya): iki elin arasında, düştüyse yerde.</summary>
        public Pose Box { get; private set; }

        /// <summary>Bastığı zeminin yüksekliği (dünya, m).</summary>
        public float Floor => transform.position.y - (_view != null ? _view.GroundOffset : 0f);

        private void Awake()
        {
            _npc = GetComponent<OrderNpc>();
            _view = GetComponent<CharacterView>();
        }

        private void LateUpdate()
        {
            if (_view == null)
            {
                return;
            }

            var began = _act != _npc.Act;
            if (began && _npc.Act != BoxAct.Carry)
            {
                _quarters = _npc.Act == BoxAct.None || _npc.Act == BoxAct.Dropped ? 0 : BoxMoves.QuartersOf(Quaternion.Inverse(transform.rotation) * _npc.BoxOnGround.rotation);
            }

            _act = _npc.Act;
            _seconds = began ? 0f : _seconds + Time.deltaTime;
            if (Holds)
            {
                Hold();
            }
            else if (began)
            {
                _view.ClearHandling();
                _view.SetSquat(0f);
            }

            ShowBox(began);
        }

        /// <summary>Kuryenin kolisi: elinde ya da düştüğü yerde.</summary>
        private void ShowBox(bool began)
        {
            if (_boxModel == null || (_box == null && _act == BoxAct.None))
            {
                return;
            }

            if (_act == BoxAct.Dropped)
            {
                var ground = _npc.BoxOnGround;
                _fellFrom = !began ? _fellFrom : _box != null ? new Pose(_box.position, _box.rotation) : ground;
                Box = BoxMoves.Fall(_fellFrom, ground, _seconds, -Physics.gravity.y);
            }

            _box = _box != null ? _box : Instantiate(_boxModel, transform).transform;
            _box.gameObject.SetActive(_act != BoxAct.None);
            _box.SetPositionAndRotation(Box.position, Box.rotation);
        }

        private void Hold()
        {
            var ground = _npc.BoxOnGround;
            _view.TryGetShoulder(false, out var shoulder);
            var local = new Pose(transform.InverseTransformPoint(ground.position), Quaternion.Inverse(transform.rotation) * ground.rotation);
            var pose = _moves.Pose(_act, _seconds, local, _quarters, shoulder);
            _view.SetHandling(pose.Hands);
            _view.SetSquat(pose.Squat);
            Box = new Pose(transform.TransformPoint(pose.Box.position), transform.rotation * pose.Box.rotation);
        }
    }
}
