using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Masada oturan müşterinin görünüşü (greybox): pelvis tabureye iner, bacaklar öne uzanır, kollar masaya gider;
    /// önünde iki kart ve bir fiş yığını kendi kendine oynar (kart açılır/kapanır, fiş yığını büyür/küçülür).
    /// Yalnızca görünüş: oyun durumu değişmez, her makine kendi başına oynatır. <see cref="CustomerAgent"/> ekler ve
    /// oturma bilgisini (host'tan <c>SyncVar</c>) verir. Öneri: görsel stil seçilince animasyonla değişir.
    /// </summary>
    public sealed class CustomerSeatPose : MonoBehaviour
    {
        [Tooltip("Oturunca pelvisin inişi (m). Tabure üstü ~0,46 m.")]
        [SerializeField, Min(0f)] private float _pelvisDrop = 0.42f;

        [Tooltip("Bacakların öne dönüşü (derece).")]
        [SerializeField] private float _legPitch = -85f;

        [Tooltip("Kolların masaya uzanışı (derece).")]
        [SerializeField] private float _armPitch = -55f;

        [Tooltip("Kart ve fişlerin yüksekliği (masa üstü, m).")]
        [SerializeField, Min(0f)] private float _tableHeight = 0.79f;

        [Tooltip("Kartlar müşteriden masa merkezine giden yolun bu oranında durur (masanın üstünde kalsın).")]
        [SerializeField, Range(0f, 1f)] private float _propsAlong = 0.75f;

        [Tooltip("Müşterinin altına konan greybox taburenin boyu (m).")]
        [SerializeField] private Vector3 _stoolSize = new Vector3(0.4f, 0.46f, 0.4f);

        [Tooltip("Kart hareketleri arası en az / en çok süre (sn).")]
        [SerializeField] private Vector2 _playInterval = new Vector2(1.2f, 3f);

        [Header("Masadaki modeller (boşsa renkli kutu; Venue/Editor/DeviceSetup bağlar)")]
        [SerializeField] private GameObject _cardModel;
        [SerializeField] private GameObject _chipsModel;

        [Tooltip("Yemeye gelen müşterinin önündeki tabak.")]
        [SerializeField] private GameObject _plateModel;

        [Tooltip("Tabağın kartların önündeki yeri (m).")]
        [SerializeField] private Vector3 _platePosition = new Vector3(-0.02f, 0f, -0.16f);

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private Transform _pelvis;
        private Transform _legL;
        private Transform _legR;
        private Transform _armL;
        private Transform _armR;
        private Vector3 _pelvisPos;
        private Quaternion _legLRot;
        private Quaternion _legRRot;
        private Quaternion _armLRot;
        private Quaternion _armRRot;
        private bool _found;
        private bool _seated;

        private GameObject _props;
        private Transform _cardA;
        private Transform _cardB;
        private Transform _chips;
        private Transform _stool;
        private GameObject _plate;
        private bool _chipsAreModel;
        private float _nextMove;
        private float _flipA;
        private float _flipB;
        private float _chipHeight = 1f;
        private float _chipTarget = 1f;

        public bool IsSeated => _seated;

        private void Awake() => FindBones();

        /// <param name="tableDistance">Müşteriden masa merkezine yatay uzaklık (kartlar masanın üstüne konsun).</param>
        /// <param name="eats">Yemeye gelen müşteri: önüne tabak konur.</param>
        public void SetSeated(bool seated, float tableDistance, bool eats = false)
        {
            if (_seated == seated)
            {
                return;
            }

            _seated = seated;
            ApplyPose();
            if (seated)
            {
                EnsureProps();
                _props.transform.localPosition = new Vector3(0f, _tableHeight, Mathf.Max(0.3f, tableDistance * _propsAlong));
                _nextMove = Time.time + Random.Range(_playInterval.x, _playInterval.y);
                if (eats && _plate == null && _plateModel != null)
                {
                    _plate = Instantiate(_plateModel, _props.transform, false);
                    _plate.name = "Plate";
                    _plate.transform.localPosition = _platePosition;
                }

                if (_plate != null)
                {
                    _plate.SetActive(eats);
                }
            }

            if (_props != null)
            {
                _props.SetActive(seated);
                // Koltukta gerçek bir sandalye varsa (Props) greybox tabure çıkmaz.
                _stool.gameObject.SetActive(seated && !ChairUnder());
            }
        }

        private static readonly Collider[] Hits = new Collider[8];

        /// <summary>Oturduğu yerde (kendi gövdesi dışında) bir oturak var mı.</summary>
        private bool ChairUnder()
        {
            var center = transform.position + Vector3.up * (_stoolSize.y * 0.9f);
            var count = Physics.OverlapSphereNonAlloc(center, _stoolSize.x * 0.6f, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                if (!Hits[i].transform.IsChildOf(transform))
                {
                    return true;
                }
            }

            return false;
        }

        private void FindBones()
        {
            _pelvis = Find("Pelvis");
            _legL = Find("LegL");
            _legR = Find("LegR");
            _armL = Find("ArmL");
            _armR = Find("ArmR");
            _found = _pelvis != null;
            if (!_found)
            {
                return;
            }

            _pelvisPos = _pelvis.localPosition;
            _legLRot = _legL != null ? _legL.localRotation : Quaternion.identity;
            _legRRot = _legR != null ? _legR.localRotation : Quaternion.identity;
            _armLRot = _armL != null ? _armL.localRotation : Quaternion.identity;
            _armRRot = _armR != null ? _armR.localRotation : Quaternion.identity;
        }

        private void ApplyPose()
        {
            if (!_found)
            {
                return;
            }

            _pelvis.localPosition = _seated ? _pelvisPos + Vector3.down * _pelvisDrop : _pelvisPos;
            Rotate(_legL, _legLRot, _legPitch);
            Rotate(_legR, _legRRot, _legPitch);
            Rotate(_armL, _armLRot, _armPitch);
            Rotate(_armR, _armRRot, _armPitch);
        }

        private void Rotate(Transform bone, Quaternion rest, float pitch)
        {
            if (bone != null)
            {
                bone.localRotation = _seated ? rest * Quaternion.Euler(pitch, 0f, 0f) : rest;
            }
        }

        private void Update()
        {
            if (!_seated || _props == null)
            {
                return;
            }

            if (Time.time >= _nextMove)
            {
                if (_stool.gameObject.activeSelf && ChairUnder())
                {
                    _stool.gameObject.SetActive(false); // Sandalye ağdan sonradan geldi.
                }

                _nextMove = Time.time + Random.Range(_playInterval.x, _playInterval.y);
                switch (Random.Range(0, 3))
                {
                    case 0:
                        _flipA = 180f - _flipA;
                        break;
                    case 1:
                        _flipB = 180f - _flipB;
                        break;
                    default:
                        _chipTarget = Random.Range(0.4f, 1.8f);
                        break;
                }
            }

            var step = Time.deltaTime * 6f;
            _cardA.localRotation = Quaternion.Slerp(_cardA.localRotation, Quaternion.Euler(0f, -12f, _flipA), step);
            _cardB.localRotation = Quaternion.Slerp(_cardB.localRotation, Quaternion.Euler(0f, 10f, _flipB), step);
            _chipHeight = Mathf.Lerp(_chipHeight, _chipTarget, step);
            if (_chipsAreModel)
            {
                _chips.localScale = new Vector3(1f, _chipHeight, 1f);
                return;
            }

            _chips.localScale = new Vector3(0.07f, 0.02f * _chipHeight, 0.07f);
            _chips.localPosition = new Vector3(0.2f, 0.02f * _chipHeight, 0f);
        }

        private void EnsureProps()
        {
            if (_props != null)
            {
                return;
            }

            _props = new GameObject("TablePlay");
            _props.AddComponent<CustomerPropTint>(); // Kart, fiş ve tabak müşterinin rengine boyanmaz.
            _props.transform.SetParent(transform, false);
            _stool = Prop(PrimitiveType.Cube, "Stool", new Vector3(0f, _stoolSize.y * 0.5f, -0.05f), _stoolSize,
                new Color(0.4f, 0.28f, 0.18f), transform);
            _chipsAreModel = _chipsModel != null;
            if (_cardModel != null && _chipsAreModel)
            {
                _cardA = Model(_cardModel, "CardA", new Vector3(-0.08f, 0.005f, 0f));
                _cardB = Model(_cardModel, "CardB", new Vector3(0.04f, 0.008f, 0.02f));
                _chips = Model(_chipsModel, "Chips", new Vector3(0.2f, 0f, 0f));
                return;
            }

            _chipsAreModel = false;
            _cardA = Prop(PrimitiveType.Cube, "CardA", new Vector3(-0.08f, 0.005f, 0f), new Vector3(0.09f, 0.004f, 0.13f), new Color(0.95f, 0.95f, 0.92f));
            _cardB = Prop(PrimitiveType.Cube, "CardB", new Vector3(0.04f, 0.006f, 0.02f), new Vector3(0.09f, 0.004f, 0.13f), new Color(0.75f, 0.15f, 0.15f));
            _chips = Prop(PrimitiveType.Cylinder, "Chips", new Vector3(0.2f, 0.02f, 0f), new Vector3(0.07f, 0.02f, 0.07f), new Color(0.15f, 0.45f, 0.25f));
        }

        private Transform Model(GameObject model, string partName, Vector3 position)
        {
            // Dönüş ve ölçek üst nesnede: FBX kökünün kendi dönüşü bozulmaz.
            var pivot = new GameObject(partName).transform;
            pivot.SetParent(_props.transform, false);
            pivot.localPosition = position;
            Instantiate(model, pivot, false);
            return pivot;
        }

        private Transform Prop(PrimitiveType type, string name, Vector3 position, Vector3 scale, Color color, Transform parent = null)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            Destroy(go.GetComponent<Collider>());
            go.AddComponent<CustomerPropTint>();
            go.transform.SetParent(parent != null ? parent : _props.transform, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            var block = new MaterialPropertyBlock();
            block.SetColor(BaseColorId, color);
            block.SetColor(ColorId, color);
            go.GetComponent<Renderer>().SetPropertyBlock(block);
            return go.transform;
        }

        private Transform Find(string boneName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                if (t.name == boneName)
                {
                    return t;
                }
            }

            return null;
        }
    }
}
