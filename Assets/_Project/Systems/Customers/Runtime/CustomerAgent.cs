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
        private readonly SyncVar<bool> _seated = new SyncVar<bool>(false);
        private readonly SyncVar<Vector3> _table = new SyncVar<Vector3>(Vector3.zero);
        private CustomerSeatPose _seatPose;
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
        private Vector3 _scootOffset;
        private float _scoot;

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

            _drinks.OnChange += (_, next, __) => _seatPose.SetDrinks(next);
            _seated.OnChange += (_, next, __) => _seatPose.SetSeated(next, _table.Value, Eats);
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
        }

        private void ApplyPeek(bool peeking)
        {
            if (_signs != null)
            {
                _signs.SetPeeking(peeking);
            }
        }

        private bool Eats => _view != null && _view.Eats;

        private ISeatFurniture _chair;

        /// <summary>Yürürken itilen sandalye oturanın altına gelir; yakında boş sandalye yoksa olduğu gibi kalır.</summary>
        private void PullChair()
        {
            var chairs = new System.Collections.Generic.HashSet<ISeatFurniture>();
            foreach (var hit in Physics.OverlapSphere(transform.position, _chairReach, ~0, QueryTriggerInteraction.Ignore))
            {
                var chair = hit.GetComponentInParent<ISeatFurniture>();
                if (chair != null)
                {
                    chairs.Add(chair);
                }
            }

            _chair = SeatFurniture.Nearest(chairs, transform.position, _chairReach);
            _chair?.PullUnder(transform);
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
        /// Host: koltuğa vardı ve oyunda (<paramref name="seated"/>) ya da kalktı. Otururken masaya (<paramref name="table"/>)
        /// döner; oturma pozu ve oyun görünüşü herkeste <see cref="CustomerSeatPose"/>'tan.
        /// </summary>
        public void SetSeated(bool seated, Vector3 table)
        {
            if (seated)
            {
                var look = table - transform.position;
                look.y = 0f;
                if (look.sqrMagnitude > 0.0001f)
                {
                    transform.rotation = Quaternion.LookRotation(look);
                }

                if (_agent.enabled && !_fallbackMove && _scoot <= 0f)
                {
                    var sit = SitDistance(look, _tableHalfSize, _sitGap);
                    _scootOffset = look.normalized * Mathf.Max(0f, look.magnitude - sit);
                }
            }

            if (_agent.enabled)
            {
                _agent.updateRotation = !seated;
            }

            if (_seated.Value == seated)
            {
                return;
            }

            if (IsServerInitialized)
            {
                if (seated)
                {
                    PullChair();
                }
                else
                {
                    _chair?.StandUp();
                    _chair = null;
                }

                _table.Value = table;
                _seated.Value = seated;
            }

            _seatPose.SetSeated(seated, table, Eats);
        }

        /// <summary>Oturanın masa merkezine uzaklığı: masanın o yandaki kenarı + boşluk.</summary>
        public static float SitDistance(Vector3 toTable, Vector2 halfSize, float gap) =>
            (Mathf.Abs(toTable.x) > Mathf.Abs(toTable.z) ? halfSize.x : halfSize.y) + gap;

        private void Update() => Scoot(Time.deltaTime);

        /// <summary>
        /// Host: oturan masaya yanaşır. Koltuk NavMesh'te masadan uzaktır (masa engeldir); ajan yerinde kalır, gövde kayar.
        /// </summary>
        private void Scoot(float deltaTime)
        {
            if (!_agent.enabled || !_agent.isOnNavMesh || (_scoot <= 0f && !_seated.Value))
            {
                return;
            }

            _scoot = Mathf.MoveTowards(_scoot, _seated.Value ? 1f : 0f, deltaTime / _scootSeconds);
            _agent.updatePosition = _scoot <= 0f;
            transform.position = _agent.nextPosition + _scootOffset * Mathf.SmoothStep(0f, 1f, _scoot)
                + transform.forward * _seatPose.CrawlOffset;
        }

        public override void OnStartClient()
        {
            base.OnStartClient();
            ApplyLook(_look.Value);
            ApplyColor(_color.Value);
            _seatPose.SetSeated(_seated.Value, _table.Value, Eats);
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
            SetSeated(false, default);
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

            MoveTo(destination);
        }

        public void MoveTo(Vector3 destination)
        {
            _destination = destination;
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
