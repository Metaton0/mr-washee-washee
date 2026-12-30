using FishNet.Object;
using FishNet.Object.Synchronizing;
using MrWashee.Characters;
using MrWashee.Shared;
using TMPro;
using UnityEngine;
using UnityEngine.AI;

namespace MrWashee.Customers
{
    /// <summary>
    /// Ağdaki müşteri kapsülü. Yürüme yalnızca host'ta (<see cref="NavMeshAgent"/>); istemci konumu
    /// <c>NetworkTransform</c>'dan, rengi <see cref="SyncVar{T}"/>'tan alır. Karar vermez: <c>CustomerDirector</c> yönetir.
    /// Kavga (<c>Combat</c>) yürümeyi <see cref="Suspend"/> ile durdurur, <see cref="Shove"/> ile iter, <see cref="Resume"/> ile sürdürür.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class CustomerAgent : NetworkBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Tooltip("Renk verilecek gövde. Boşsa alt nesnelerdeki tüm Renderer'lar boyanır.")]
        [SerializeField] private Renderer _body;

        [Tooltip("Konuşma balonunun yazı tipi (Türkçe harfler için Noto). Boşsa TMP varsayılanı.")]
        [SerializeField] private TMP_FontAsset _speechFont;
        [Tooltip("Oturunca bu yarıçaptaki (m) en yakın boş sandalyeyi altına çeker.")]
        [SerializeField, Min(0f)] private float _chairReach = 1.2f;
        [Tooltip("Masanın yarı boyu (m) ve oturanın masa kenarına uzaklığı: koltuğa varınca masaya bu kadar yanaşır.")]
        [SerializeField] private Vector2 _tableHalfSize = new Vector2(0.8f, 0.45f);
        [SerializeField, Min(0f)] private float _sitGap = 0.28f;
        [Tooltip("Masaya yanaşma / kalkıp geri çekilme süresi (sn).")]
        [SerializeField, Min(0.05f)] private float _scootSeconds = 0.4f;
        [Tooltip("Yerine varınca tezgaha, makineye, masaya dönme hızı (derece/sn).")]
        [SerializeField, Min(1f)] private float _turnSpeed = 300f;
        [Tooltip("Dönmeye başlaması için hedefe kalan yol (m) ve hız (m/sn): yürürken yan yan kaymasın.")]
        [SerializeField] private Vector2 _settle = new Vector2(0.35f, 0.5f);
        [Tooltip("Konuşma balonunun malzemesi (Characters > Karakterler kurulumu bağlar); boşsa yalnızca yazı.")]
        [SerializeField] private Material _speechBubble;

        [Tooltip("Konuşma balonunun yerden yüksekliği (m) ve yazı boyu.")]
        [SerializeField] private float _speechHeight = 2.25f;

        [SerializeField] private float _speechSize = 2.2f;

        private readonly SyncVar<Color> _color = new SyncVar<Color>(Color.white);
        private readonly SyncVar<string> _lineKey = new SyncVar<string>(string.Empty);
        private readonly SyncVar<string> _look = new SyncVar<string>(string.Empty);
        private CharacterView _view;
        private TextMeshPro _speech;
        private Camera _camera;

        // Sıra önemli: ağdan bildirim sırasıyla okunur. Yer, onu kullanan durumdan önce gelmeli.
        private readonly SyncVar<Vector3> _table = new SyncVar<Vector3>(Vector3.zero);
        private readonly SyncVar<bool> _seated = new SyncVar<bool>(false);
        private readonly SyncVar<Vector3> _standSpot = new SyncVar<Vector3>(Vector3.zero);
        private readonly SyncVar<byte> _stand = new SyncVar<byte>(0);
        private CustomerSeatPose _seatPose;
        private CustomerHands _hands;
        private readonly SyncVar<string> _copSigns = new SyncVar<string>(string.Empty);
        private readonly SyncVar<int> _drinks = new SyncVar<int>(0);
        private readonly SyncVar<byte> _panic = new SyncVar<byte>(0);
        private readonly SyncVar<bool> _peeking = new SyncVar<bool>(false);
        private CopSigns _signs;
        private NavMeshAgent _agent;
        private MaterialPropertyBlock _block;
        private Vector3 _destination;
        private float _speed = 1.4f;
        private bool _fallbackMove;
        private Vector3? _facing;
        private Vector3? _glance;
        private Vector3? _talkFacing;
        private Vector3 _sitSpot;
        private Vector3 _sitFacing;
        private float _scoot;
        private ISeatFurniture _chair;
        private Pose _chairFrom;
        private Transform _chairAnchor;

        /// <summary>Mantıktaki müşteri numarası (yalnızca host).</summary>
        public int CustomerId { get; private set; }

        /// <summary>Müşteri tipinin sabit metin id'si (yalnızca host).</summary>
        public string TypeId { get; private set; }

        /// <summary>Kavga yüzünden yürümüyor (sendeliyor / yerde). Director bu sırada hedef vermez.</summary>
        public bool Suspended { get; private set; }

        private void Awake()
        {
            _agent = GetComponent<NavMeshAgent>();
            _agent.enabled = false; // İstemcide hiç açılmaz; host'ta Place ile açılır.
            _view = GetComponent<CharacterView>();
            _look.OnChange += (_, next, __) => ApplyLook(next);
            _color.OnChange += (_, next, __) => ApplyColor(next);
            _lineKey.OnChange += (_, next, __) => ShowLine(next);
            _seatPose = GetComponent<CustomerSeatPose>();
            if (_seatPose == null)
            {
                _seatPose = gameObject.AddComponent<CustomerSeatPose>();
            }

            _hands = GetComponent<CustomerHands>();
            if (_hands == null)
            {
                _hands = gameObject.AddComponent<CustomerHands>();
            }

            _drinks.OnChange += (_, next, __) => _seatPose.SetDrinks(next);
            _seated.OnChange += (_, next, __) => ApplySeated(next);
            _stand.OnChange += (_, next, __) => ApplyStand((StandAct)next, _standSpot.Value);
            _panic.OnChange += (_, next, __) => _seatPose.SetPanic((PanicAct)next);
            _copSigns.OnChange += (_, next, __) => ApplySigns(next);
            _peeking.OnChange += (_, next, __) => ApplyPeek(next);
        }

        /// <summary>Sivil polisin ele veren işaretleri (virgülle ayrılmış id'ler; boş = yok). Görünüş herkeste <see cref="CopSigns"/>.</summary>
        public string CopSignIds => _copSigns.Value;

        /// <summary>Host, doğurmadan önce: polis işaretleri.</summary>
        public void SetCopSigns(string csv)
        {
            _copSigns.Value = csv ?? string.Empty;
            ApplySigns(_copSigns.Value);
        }

        /// <summary>Host: tezgah altına bakıyor mu (öne eğilir).</summary>
        public void SetPeeking(bool peeking)
        {
            if (_peeking.Value == peeking)
            {
                return;
            }

            if (IsServerInitialized)
            {
                _peeking.Value = peeking;
            }

            ApplyPeek(peeking);
        }

        private void ApplySigns(string csv)
        {
            if (string.IsNullOrEmpty(csv) && _signs == null)
            {
                return;
            }

            if (_signs == null)
            {
                _signs = GetComponent<CopSigns>();
                if (_signs == null)
                {
                    _signs = gameObject.AddComponent<CopSigns>();
                }
            }

            _signs.SetSigns(csv);
            _hands.SetThings(CopSigns.Has(csv, CopSigns.CleanLaundry), CopSigns.Has(csv, CopSigns.EmptyBag), CopSigns.Has(csv, CopSigns.PoliceBoots));
        }

        private void ApplyPeek(bool peeking)
        {
            _hands.SetPeeking(peeking);
            if (_signs != null)
            {
                _signs.SetPeeking(peeking);
            }
        }

        private bool Eats => _view != null && _view.Eats;

        /// <summary>
        /// Host: makinede çalışır, sepeti taşır / koyar ya da oturup bekler; elleri herkeste <see cref="CustomerHands"/>, oturuşu
        /// <see cref="CustomerSeatPose"/> oynatır.
        /// </summary>
        /// <param name="spot">Makinenin ön yüzünün zemindeki ortası, sepetin tezgahtaki yeri ya da oturulacak yer (dünya).</param>
        /// <param name="facing">Oturunca baktığı yön.</param>
        public void SetStand(StandAct act, Vector3 spot = default, Vector3 facing = default)
        {
            if (_stand.Value == (byte)act)
            {
                return;
            }

            if (IsServerInitialized)
            {
                if (act.Sits())
                {
                    _sitSpot = spot;
                    _sitFacing = Flat(facing);
                }

                _standSpot.Value = spot;
                _stand.Value = (byte)act;
            }

            ApplyStand(act, spot);
        }

        private void ApplyStand(StandAct act, Vector3 spot)
        {
            _hands.SetAct(act, spot);
            _seatPose.SetRest(act);
        }

        /// <summary>Oturuyor mu: masada, bekleme sandalyesinde, yerde ya da barda (gövde ajandan ayrılıp yerine kayar).</summary>
        private bool Sits => _seated.Value || Stand.Sits();

        /// <summary>Ayaktayken yaptığı iş.</summary>
        public StandAct Stand => (StandAct)_stand.Value;

        /// <summary>Sepetin elden tezgaha geçme süresi (sn).</summary>
        public float PutBasketSeconds
        {
            get
            {
                var hands = GetComponent<CustomerHands>();
                return hands != null ? hands.PutSeconds : 0f;
            }
        }

        /// <summary>Bu koltuğa oturacak olanın çekebileceği sağlam ve boş bir sandalye var mı (host; prefab'dan da sorulur)?</summary>
        public bool HasChairFor(Vector3 table, Vector3 seat) =>
            FindChair(CustomerSpots.SitSpot(seat, table, _tableHalfSize, _sitGap), _chairReach) != null;

        private static ISeatFurniture FindChair(Vector3 spot, float reach)
        {
            var chairs = new System.Collections.Generic.HashSet<ISeatFurniture>();
            foreach (var hit in Physics.OverlapSphere(spot, reach, ~0, QueryTriggerInteraction.Ignore))
            {
                var chair = hit.GetComponentInParent<ISeatFurniture>();
                if (chair != null)
                {
                    chairs.Add(chair);
                }
            }

            return SeatFurniture.Nearest(chairs, spot, reach);
        }

        /// <summary>Yürürken itilen sandalye oturanın altına gelir.</summary>
        private void PullChair()
        {
            _chair = FindChair(_sitSpot, _chairReach);
            if (_chair == null)
            {
                return;
            }

            // Sandalye bir çapayı izler: oturanla birlikte masaya yumuşak yanaşır, oturan kalkınca onun uzaklaşmasını bekler.
            if (_chairAnchor == null)
            {
                _chairAnchor = new GameObject("ChairAnchor").transform;
                _chairAnchor.SetParent(transform, false);
            }

            var body = _chair as Component;
            _chairFrom = body != null ? new Pose(body.transform.position, body.transform.rotation) : new Pose(_sitSpot, transform.rotation);
            _chairAnchor.SetPositionAndRotation(_chairFrom.position, _chairFrom.rotation);
            _chair.PullUnder(_chairAnchor);
        }

        internal bool UsesChair(int propId) =>
            _chair is Component chair && chair.TryGetComponent<NetworkObject>(out var network) && network.ObjectId == propId;

        private void LeaveChair()
        {
            _chair?.StandUp();
            _chair = null;
            if (_chairAnchor != null)
            {
                _chairAnchor.localPosition = Vector3.zero;
                _chairAnchor.localRotation = Quaternion.identity;
            }
        }

        /// <summary>Host: alarmda masadaki müşterinin tepkisi (#164). Görünüş herkeste <see cref="CustomerSeatPose"/>'tan.</summary>
        public void SetPanic(PanicAct act)
        {
            if (_panic.Value == (byte)act)
            {
                return;
            }

            if (IsServerInitialized)
            {
                _panic.Value = (byte)act;
            }

            _seatPose.SetPanic(act);
        }

        /// <summary>Host: müşterinin bugün aldığı içki sayısı; önündeki bardağı ve yudumları herkeste <see cref="CustomerSeatPose"/> oynatır.</summary>
        public void SetDrinks(int count)
        {
            if (IsServerInitialized)
            {
                _drinks.Value = count;
            }

            _seatPose.SetDrinks(count);
        }

        /// <summary>Masada oturup oynuyor mu (herkeste, host'tan).</summary>
        public bool IsSeated => _seated.Value;

        /// <summary>
        /// Host: koltuğa vardı ve oyunda (<paramref name="seated"/>) ya da kalktı. Masanın kendi yanındaki kenarına, herkesle aynı
        /// uzaklığa yanaşır ve masaya döner; oturma pozu ve oyun görünüşü herkeste <see cref="CustomerSeatPose"/>'tan.
        /// </summary>
        /// <param name="table">Masanın merkezi (dünya).</param>
        /// <param name="seat">Koltuğun yeri; masanın hangi yanı olduğunu söyler.</param>
        /// <returns><c>false</c>: yakında sağlam sandalye yok, oturmadı.</returns>
        public bool SetSeated(bool seated, Vector3 table, Vector3 seat)
        {
            if (_seated.Value == seated)
            {
                return true;
            }

            if (IsServerInitialized)
            {
                if (seated)
                {
                    _sitSpot = _fallbackMove ? transform.position : CustomerSpots.SitSpot(seat, table, _tableHalfSize, _sitGap);
                    _sitFacing = Flat(table - _sitSpot);
                    PullChair();
                    if (_chair == null)
                    {
                        return false; // Havaya oturmaz.
                    }
                }
                else
                {
                    LeaveChair();
                }

                _table.Value = table;
                _seated.Value = seated;
            }

            ApplySeated(seated);
            return true;
        }

        private void ApplySeated(bool seated)
        {
            _seatPose.SetSeated(seated, _table.Value, Eats);
            _hands.SetSeated(seated);
        }

        private void Update()
        {
            Scoot(Time.deltaTime);
            Turn(Time.deltaTime);
        }

        /// <summary>
        /// Host: oturan masaya yanaşır. Koltuk NavMesh'te masadan uzaktır (masa engeldir); ajan yerinde kalır, gövde kayar.
        /// </summary>
        private void Scoot(float deltaTime)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh || (_scoot <= 0f && !Sits))
            {
                return;
            }

            _scoot = Mathf.MoveTowards(_scoot, Sits ? 1f : 0f, deltaTime / _scootSeconds);
            _agent.updatePosition = _scoot <= 0f;
            var share = Mathf.SmoothStep(0f, 1f, _scoot);
            var spot = new Vector3(_sitSpot.x, _agent.nextPosition.y, _sitSpot.z);
            transform.position = Vector3.Lerp(_agent.nextPosition, spot, share) + transform.forward * _seatPose.CrawlOffset;
            if (_chair != null)
            {
                _chairAnchor.SetPositionAndRotation(Vector3.Lerp(_chairFrom.position, spot, share),
                    Quaternion.Slerp(_chairFrom.rotation, Quaternion.LookRotation(_sitFacing), share));
            }
        }

        /// <summary>Host: bir süreliğine başka yöne bakar (polis perdeye); <c>null</c> = işine döner.</summary>
        public void Glance(Vector3? direction) => _glance = direction;

        /// <summary>Host: konuştuğu kişiye döner (duruyorsa); <c>null</c> = işine döner.</summary>
        public void TurnToTalk(Vector3? direction) => _talkFacing = direction;

        /// <summary>
        /// Host: yerine varıp yavaşlayınca işine (tezgah, öndeki kişi, makine, masa) yumuşak döner. NavMesh ajanı yalnızca yürüdüğü
        /// yöne bakar; varınca son yürüyüş yönünde kalırdı.
        /// </summary>
        private void Turn(float deltaTime)
        {
            if (!IsServerInitialized || Suspended)
            {
                return;
            }

            var look = Sits ? _sitFacing : IsSettled ? _talkFacing ?? _glance ?? _facing : null;
            if (_agent.enabled)
            {
                _agent.updateRotation = look == null;
            }

            if (look.HasValue)
            {
                transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(Flat(look.Value)), _turnSpeed * deltaTime);
            }
        }

        private bool IsSettled => _fallbackMove
            ? FlatDistance(transform.position, _destination) < 0.01f
            : _agent.isOnNavMesh && _agent.velocity.magnitude < _settle.y && HasArrived(_settle.x);

        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0.0001f ? direction.normalized : Vector3.forward;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyLook(_look.Value);
            ApplyColor(_color.Value);
            ApplySeated(_seated.Value);
            ApplyStand((StandAct)_stand.Value, _standSpot.Value);
            _seatPose.SetDrinks(_drinks.Value);
            _seatPose.SetPanic((PanicAct)_panic.Value);
            ShowLine(_lineKey.Value);
            ApplySigns(_copSigns.Value);
            ApplyPeek(_peeking.Value);
        }

        /// <summary>
        /// Host: başının üstünde altyazı balonu (docs/21; seslendirme yokken). <paramref name="lineKey"/>
        /// <c>Customers</c> tablosundan, her oyuncu kendi dilinde görür. Boş = balon kapanır.
        /// </summary>
        public void Say(string lineKey)
        {
            _lineKey.Value = lineKey ?? string.Empty;
            ShowLine(_lineKey.Value);
        }

        private void ShowLine(string lineKey)
        {
            if (string.IsNullOrEmpty(lineKey))
            {
                if (_speech != null)
                {
                    _speech.gameObject.SetActive(false);
                }

                return;
            }

            if (_speech == null)
            {
                var go = new GameObject("Speech");
                go.AddComponent<CustomerPropTint>();
                go.transform.SetParent(transform, false);
                go.transform.localPosition = Vector3.up * _speechHeight;
                _speech = go.AddComponent<TextMeshPro>();
                if (_speechFont != null)
                {
                    _speech.font = _speechFont;
                }

                _speech.fontSize = _speechSize;
                _speech.alignment = TextAlignmentOptions.Center;
                _speech.rectTransform.sizeDelta = new Vector2(2.4f, 1f);
                SpeechBubble.Attach(_speech, _speechBubble);
            }

            _speech.text = Loc.Get(LocTables.Customers, lineKey);
            _speech.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (_speech == null || !_speech.gameObject.activeSelf)
            {
                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _speech.transform.rotation = Quaternion.LookRotation(_speech.transform.position - _camera.transform.position);
            }
        }

        /// <summary>Host, doğurmadan önce: karakter görünüşü (Characters id'si).</summary>
        public void SetLook(string lookId)
        {
            _look.Value = lookId ?? string.Empty;
            ApplyLook(_look.Value);
        }

        /// <summary>Karakter görünüşleri (yoksa <c>null</c>: greybox).</summary>
        public CharacterSet Looks => _view != null ? _view.Set : null;

        private void ApplyLook(string lookId)
        {
            if (_view != null && !string.IsNullOrEmpty(lookId))
            {
                _view.SetLook(lookId);
            }
        }

        /// <summary>Host, doğurmadan önce: kimlik, renk, hız.</summary>
        public void Setup(int customerId, Color color, float speed, string typeId = null)
        {
            CustomerId = customerId;
            TypeId = typeId;
            _color.Value = color;
            _speed = speed;
            ApplyColor(color);
        }

        /// <summary>Host, doğurduktan sonra: NavMesh üzerine koy. NavMesh yoksa düz yürür (uyarı).</summary>
        public void Place(Vector3 position)
        {
            transform.position = position;
            _destination = position;
            _agent.enabled = true;
            _agent.speed = _speed;
            if (_agent.isOnNavMesh || _agent.Warp(position))
            {
                _fallbackMove = !_agent.isOnNavMesh;
            }
            else
            {
                _fallbackMove = true;
            }

            if (_fallbackMove)
            {
                _agent.enabled = false;
            }
        }

        public bool UsesNavMesh => !_fallbackMove;

        /// <summary>Host: yürümeyi durdurur (sendeleme: <paramref name="keepAgent"/> = true; ragdoll: false, ajan kapanır).</summary>
        public void Suspend(bool keepAgent)
        {
            // Oturan müşteri vurulunca önce ayağa: ragdoll oturma pozundan değil kendi pozundan başlasın.
            SetSeated(false, default, default);
            SetStand(StandAct.None);
            Suspended = true;
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }

            if (!keepAgent)
            {
                _agent.enabled = false;
                _agent.updatePosition = true;
                _scoot = 0f;
            }
        }

        /// <summary>Host: itme (sendeleme). NavMesh üzerindeyse duvardan geçmez.</summary>
        public void Shove(Vector3 delta)
        {
            delta.y = 0f;
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.Move(delta);
            }
            else
            {
                transform.position += delta;
            }
        }

        /// <summary>Host: verilen yerden (kalktığı yer) son hedefine yürümeyi sürdürür.</summary>
        public void Resume(Vector3 position)
        {
            var destination = _destination;
            Suspended = false;
            if (NavMesh.SamplePosition(position, out var hit, 2f, NavMesh.AllAreas))
            {
                position = hit.position;
            }

            Place(position);
            if (_agent.enabled && _agent.isOnNavMesh)
            {
                _agent.isStopped = false;
            }

            MoveTo(destination, _facing);
        }

        /// <param name="facing">Varınca döneceği yön; <c>null</c> = yürüdüğü yönde kalır.</param>
        public void MoveTo(Vector3 destination, Vector3? facing = null)
        {
            _destination = destination;
            _facing = facing;
            if (!_fallbackMove && _agent.isOnNavMesh)
            {
                _agent.SetDestination(destination);
            }
        }

        public bool HasArrived(float distance)
        {
            if (!_fallbackMove && _agent.isOnNavMesh)
            {
                if (_agent.pathPending)
                {
                    return false;
                }

                return _agent.remainingDistance <= Mathf.Max(distance, _agent.stoppingDistance) ||
                       FlatDistance(transform.position, _destination) <= distance;
            }

            return FlatDistance(transform.position, _destination) <= distance;
        }

        /// <summary>NavMesh yoksa host her karede düz yürütür.</summary>
        public void StepFallback(float deltaTime)
        {
            if (!_fallbackMove)
            {
                return;
            }

            var target = new Vector3(_destination.x, transform.position.y, _destination.z);
            transform.position = Vector3.MoveTowards(transform.position, target, _speed * deltaTime);
            var direction = target - transform.position;
            if (direction.sqrMagnitude > 0.0001f)
            {
                transform.rotation = Quaternion.LookRotation(direction);
            }
        }

        private static float FlatDistance(Vector3 a, Vector3 b)
        {
            a.y = 0f;
            b.y = 0f;
            return Vector3.Distance(a, b);
        }

        private void ApplyColor(Color color)
        {
            if (_block == null)
            {
                _block = new MaterialPropertyBlock();
            }

            if (_view != null)
            {
                _view.SetTint(color);
            }

            if (_body != null)
            {
                Paint(_body, color);
                return;
            }

            foreach (var r in GetComponentsInChildren<Renderer>(true))
            {
                if (r.GetComponentInParent<CustomerPropTint>() == null && r.GetComponentInParent<CharacterVisual>() == null)
                {
                    Paint(r, color);
                }
            }
        }

        private void Paint(Renderer r, Color color)
        {
            r.GetPropertyBlock(_block);
            _block.SetColor(BaseColorId, color);
            _block.SetColor(ColorId, color);
            r.SetPropertyBlock(_block);
        }
    }
}
