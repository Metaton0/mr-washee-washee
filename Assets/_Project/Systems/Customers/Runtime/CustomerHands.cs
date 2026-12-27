using System;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Ayaktaki müşterinin elleri ve üstündekiler (#187): makinede çalışır, sepeti tezgaha koyar, polisin torbası, katlı
    /// çamaşırı ve botları elinde ve ayağındadır. Duruşları <see cref="StandMoves"/> kurar, <see cref="CharacterView"/> oynatır.
    /// Yalnızca görünüş: her makine kendi oynatır, ne yaptığını <see cref="CustomerAgent"/> (host'tan) verir.
    /// </summary>
    [DefaultExecutionOrder(-10)] // El duruşu CharacterView.LateUpdate'ten önce verilir.
    public sealed class CustomerHands : MonoBehaviour
    {
        /// <summary>Kemikle dönen giysi parçası (botun ayağı, koncu).</summary>
        [Serializable]
        public struct WornPart
        {
            public string Bone;
            public GameObject Model;

            [Tooltip("Kemiğe göre yeri (kemik ekseninde, m) ve dönüşü.")]
            public Vector3 Offset;
            public Vector3 Euler;
        }

        [SerializeField] private StandMoves _moves = new StandMoves();

        [Tooltip("Eşyanın elden tezgaha, yere, öbür ele geçme süresi ve yere düşenin ele dönme süresi (sn).")]
        [SerializeField, Min(0.05f)] private float _moveSeconds = 0.4f;

        [Tooltip("Yere serilip kalkanın düşürdüğü eşyayı alabildiği uzaklık (m); daha uzağa savrulursa eşya yerde kalır.")]
        [SerializeField, Min(0f)] private float _reach = 1.1f;

        [Header("Modeller (Kurulum > Müşteri Eşyaları bağlar)")]
        [SerializeField] private GameObject _basketModel;
        [SerializeField] private GameObject _laundryModel;

        [Tooltip("Kökeni sapında; boyu kökenden aşağı (m).")]
        [SerializeField] private GameObject _bagModel;
        [SerializeField, Min(0f)] private float _bagHang = 0.57f;

        [Tooltip("Polis botları: ayak ve baldır kemiklerini izler.")]
        [SerializeField] private WornPart[] _boots = new WornPart[0];

        private Transform[] _worn = new Transform[0];
        private CharacterView _view;
        private Transform _props;
        private HandProp _basket;
        private HandProp _laundry;
        private HandProp _bag;
        private StandMoment _moment;
        private StandAct _act;
        private bool _hasLaundry;
        private bool _hasBag;
        private StandPose _pose;
        private Vector3 _spot;
        private bool _peeking;
        private bool _seated;
        private bool _wearsBoots;

        /// <summary>Sepetin tezgaha konma süresi (sn).</summary>
        public float PutSeconds => _moves.PutSeconds;

        private void Awake() => _view = GetComponent<CharacterView>();

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.Posed += PlaceProps;
            }
        }

        private void OnDisable()
        {
            if (_view != null)
            {
                _view.Posed -= PlaceProps;
            }
        }

        /// <param name="spot">Makinenin ön yüzünün zemindeki ortası ya da sepetin tezgahtaki yeri (dünya).</param>
        public void SetAct(StandAct act, Vector3 spot)
        {
            if (act != _act)
            {
                _act = act;
                _moment.Seconds = 0f;
            }

            _spot = spot;
        }

        public void SetSeated(bool seated) => _seated = seated;

        /// <summary>Tezgahın altına bakıyor.</summary>
        public void SetPeeking(bool peeking) => _peeking = peeking;

        /// <summary>Polisin eşya işaretleri.</summary>
        public void SetThings(bool laundry, bool bag, bool boots)
        {
            _hasLaundry = laundry;
            _hasBag = bag;
            _wearsBoots = boots;
        }

        private void LateUpdate()
        {
            if (_view == null || !_view.TryGetShoulder(false, out var shoulder))
            {
                return;
            }

            // Yerde kalan eşyayı tutar gibi durmaz.
            _moment.Act = HasBasket && !InHand(_basket) ? StandAct.None : _act;
            _moment.Laundry = _hasLaundry && InHand(_laundry);
            _moment.Bag = _hasBag && InHand(_bag);

            var dt = Time.deltaTime;
            _moment.Seconds += dt;
            _moment.Shoulder = shoulder;
            _moment.Spot = transform.InverseTransformPoint(_spot);
            _moment.Work = Toward(_moment.Work, _moment.Act == StandAct.Machine, _moveSeconds);
            _moment.Put = Toward(_moment.Put, _moment.Act == StandAct.PutBasket, _moves.PutSeconds);
            _moment.Peek = Toward(_moment.Peek, _peeking, _moveSeconds);
            _moment.Seat = Toward(_moment.Seat, _seated || _act.Sits(), _moveSeconds);
            _pose = _moves.Pose(_moment);
            if (_pose.Left || _pose.Right)
            {
                _view.SetHandling(_pose.Hands, _pose.Left, _pose.Right);
            }
            else
            {
                _view.ClearHandling();
            }

            _view.SetSquat(_pose.Squat);
        }

        private bool HasBasket => _act == StandAct.CarryBasket || _act == StandAct.PutBasket;

        private static bool InHand(HandProp prop) => prop == null || prop.InHand;

        private static float Toward(float share, bool on, float seconds) =>
            Mathf.MoveTowards(share, on ? 1f : 0f, Time.deltaTime / seconds);

        /// <summary>Kemikler yerini aldıktan sonra eldekiler ve botlar.</summary>
        private void PlaceProps()
        {
            Hold(ref _basket, _basketModel, HasBasket, _pose.Basket);
            Hold(ref _laundry, _laundryModel, _hasLaundry, _pose.Laundry);
            PlaceBag();
            WearBoots();
        }

        private void Hold(ref HandProp prop, GameObject model, bool shown, Vector3 local)
        {
            if (Show(ref prop, model, shown, 0f))
            {
                Place(prop, new Pose(transform.TransformPoint(local), transform.rotation));
            }
        }

        private void PlaceBag()
        {
            if (!Show(ref _bag, _bagModel, _hasBag, _bagHang))
            {
                return;
            }

            var floor = new Pose(transform.TransformPoint(_pose.BagFloor + Vector3.up * _bagHang), transform.rotation);
            if (!_view.TryGetHand(true, out var wrist, out var hand))
            {
                Place(_bag, floor);
                return;
            }

            // Avuçtaysa düzlemi bacağa paralel, koldan sarkıyorsa öne bakar; oturunca yere iner.
            var inPalm = _pose.BagOnArm <= 0f;
            var grip = inPalm
                ? wrist + hand * new Vector3(0f, CarryPoses.PalmDepth, CarryPoses.PalmAlong)
                : wrist - hand * Vector3.forward * _pose.BagOnArm;
            var held = new Pose(grip, transform.rotation * Quaternion.Euler(0f, inPalm ? 90f : 0f, 0f));
            var seat = Mathf.SmoothStep(0f, 1f, _moment.Seat);
            Place(_bag, new Pose(Vector3.Lerp(held.position, floor.position, seat), Quaternion.Slerp(held.rotation, floor.rotation, seat)));
        }

        private void Place(HandProp prop, Pose held) =>
            prop.Place(held, _view.IsDown, transform.position.y - _view.GroundOffset, Time.deltaTime);

        private void WearBoots()
        {
            if (_worn.Length == 0 && _wearsBoots)
            {
                _worn = new Transform[_boots.Length];
            }

            for (var i = 0; i < _worn.Length; i++)
            {
                var part = _boots[i];
                var bone = _wearsBoots && part.Model != null ? _view.Visual.Bone(part.Bone) : null;
                if (bone != null)
                {
                    _worn[i] = _worn[i] != null ? _worn[i] : Create(part.Model, "Boot_" + part.Bone);
                    _worn[i].SetPositionAndRotation(bone.position + bone.rotation * part.Offset, bone.rotation * Quaternion.Euler(part.Euler));
                }

                if (_worn[i] != null)
                {
                    _worn[i].gameObject.SetActive(bone != null);
                }
            }
        }

        private bool Show(ref HandProp prop, GameObject model, bool shown, float hang)
        {
            if (shown && prop == null && model != null)
            {
                prop = new HandProp(Create(model, model.name), hang, _moveSeconds, _reach);
            }

            prop?.Item.gameObject.SetActive(shown);
            return shown && prop != null;
        }

        private Transform Create(GameObject model, string partName)
        {
            if (_props == null)
            {
                _props = new GameObject("HandProps").transform;
                _props.gameObject.AddComponent<CustomerPropTint>(); // Müşterinin rengine boyanmaz.
                _props.SetParent(transform, false);
            }

            // Dönüş üst nesnede: FBX kökünün kendi dönüşü bozulmaz.
            var pivot = new GameObject(partName).transform;
            pivot.SetParent(_props, false);
            Instantiate(model, pivot, false);
            return pivot;
        }
    }
}
