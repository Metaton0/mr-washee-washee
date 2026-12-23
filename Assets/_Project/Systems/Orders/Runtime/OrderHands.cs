using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Orders
{
    /// <summary>
    /// Kurye ve hırsızın elleri (#187): koliyi iki eliyle taşır, eğilip bırakır, eğilip kaldırır. Yalnızca görünüş: her makine kendi
    /// oynatır, ne yaptığını <see cref="OrderNpc"/>'den okur. Kuryenin kolisi görüntüdür, bırakınca yerine gerçek paket doğar;
    /// hırsızın kaptığı gerçek paketi <see cref="OrderPackage"/> <see cref="Box"/>'a koyar.
    /// </summary>
    [RequireComponent(typeof(OrderNpc))]
    [DefaultExecutionOrder(-10)] // El duruşu CharacterView'den, kolinin yeri OrderPackage'dan önce belli olur.
    public sealed class OrderHands : MonoBehaviour
    {
        [SerializeField] private BoxMoves _moves = new BoxMoves();

        [Tooltip("Kuryenin taşıdığı koli (kökeni ortasında); hırsızda boş.")]
        [SerializeField] private GameObject _boxModel;

        [Tooltip("Yere serilen kuryenin düşürdüğü kolinin eline dönme süresi (sn).")]
        [SerializeField, Min(0.05f)] private float _pickUpSeconds = 0.5f;

        private OrderNpc _npc;
        private CharacterView _view;
        private HandProp _prop;
        private BoxAct _act;
        private float _seconds;
        private int _quarters;

        public BoxMoves Moves => _moves;

        /// <summary>Elleri kolide mi.</summary>
        public bool Holds => _act != BoxAct.None;

        /// <summary>Kolinin ortası, iki elin arasında (dünya).</summary>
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
                _quarters = _npc.Act == BoxAct.None ? 0 : BoxMoves.QuartersOf(Quaternion.Inverse(transform.rotation) * _npc.BoxOnGround.rotation);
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

            if (_prop != null)
            {
                _prop.Item.gameObject.SetActive(Holds);
            }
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
            if (_boxModel == null)
            {
                return;
            }

            _prop = _prop ?? new HandProp(Instantiate(_boxModel, transform).transform, _moves.Size.y * 0.5f, _pickUpSeconds);
            _prop.Place(Box, _view.IsDown, Floor, Time.deltaTime);
        }
    }
}
