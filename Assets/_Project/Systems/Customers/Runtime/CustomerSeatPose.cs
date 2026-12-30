using System.Collections.Generic;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Masada oturan müşterinin görünüşü: aynı masadakiler birlikte bir el oynar (<see cref="CardTable"/>). Kart dağıtılır,
    /// elde tutulur, sırası gelen düşünüp çip sürer, kartlar açılır, biri sevinir (#159). Hareketleri <see cref="SeatMoves"/>
    /// kurar, <see cref="CharacterView"/> oynatır; model yoksa greybox parçalar sabit oturur. Yalnızca görünüş: oyun durumu
    /// değişmez, her makine kendi başına oynatır. <see cref="CustomerAgent"/> ekler ve oturma bilgisini (host'tan) verir.
    /// </summary>
    [DefaultExecutionOrder(200)] // Eller CharacterView.LateUpdate'te yerleşir; kart ondan sonra ele konur.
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

        [Header("Oyun (el)")]
        [Tooltip("Bir elin bölümlerinin süreleri (sn).")]
        [SerializeField] private CardRoundTimes _round = new CardRoundTimes
        {
            Deal = 1.8f, Think = 2.4f, Bet = 1.3f, Reveal = 1.4f, Result = 3.2f, Rest = 1.6f
        };

        [SerializeField] private SeatMoves _moves = new SeatMoves();

        [Header("Alarm (#164)")]
        [SerializeField] private PanicMoves _panicMoves = new PanicMoves();

        [Tooltip("Çamaşır katlıyormuş gibi yapanın elindeki tişört (Alarm kurulumu bağlar).")]
        [SerializeField] private GameObject _shirtModel;

        [Tooltip("Açılan kartların ve çip yığınının yeri (x sağ, z öne; y masa üstünden, m).")]
        [SerializeField] private Vector3 _cardSpot = new Vector3(-0.14f, 0.005f, 0.46f);
        [SerializeField] private Vector3 _chipSpot = new Vector3(0.23f, 0f, 0.44f);

        [Tooltip("Sürülen çipin masa merkezine uzaklığı (m).")]
        [SerializeField, Min(0f)] private float _potRadius = 0.16f;

        [Tooltip("Eldeki kartların bileğe göre yeri: yana, avuca, parmak yönüne (m).")]
        [SerializeField] private Vector3 _cardInHand = new Vector3(0f, 0.035f, 0.14f);

        [Tooltip("Sürülen çip yığınının boyu (kendi yığınına göre).")]
        [SerializeField, Range(0.1f, 1f)] private float _betHeight = 0.4f;

        [Header("Masadaki modeller (boşsa renkli kutu; Venue/Editor/DeviceSetup bağlar)")]
        [SerializeField] private GameObject _cardModel;
        [SerializeField] private GameObject _chipsModel;

        [Tooltip("Yemeye gelen müşterinin önündeki tabak.")]
        [SerializeField] private GameObject _plateModel;

        [Tooltip("Tabağın yeri (x sağ, z öne; y masa üstünden, m).")]
        [SerializeField] private Vector3 _plateSpot = new Vector3(-0.17f, 0f, 0.42f);

        [Tooltip("Yiyenin elindeki börek ve kağıdı.")]
        [SerializeField] private GameObject _foodModel;
        [SerializeField] private GameObject _foodPaperModel;

        [Tooltip("Çip, kart ve tabak oturduktan bu kadar sonra görünür (sn): masaya yanaşırken gövdeyle birlikte havada gelmesinler.")]
        [SerializeField, Min(0f)] private float _propsDelay = 0.45f;

        [Header("İçki")]
        [SerializeField] private SipTimes _sipTimes = new SipTimes { FirstDelay = 1.2f, Gap = 6f, Sip = 3.8f, SipsPerGlass = 4 };

        [Tooltip("Bardak ve içindeki içki (Kurulum/Bar görünüşü bağlar).")]
        [SerializeField] private GameObject _glassModel;
        [SerializeField] private GameObject _drinkModel;

        [Tooltip("Bardağın masadaki yeri (x sağ, z öne; y masa üstünden, m).")]
        [SerializeField] private Vector3 _glassSpot = new Vector3(0.34f, 0f, 0.36f);

        [Tooltip("Bardağın gövde yarıçapı, boyu ve elin tabandan yüksekliği (m); modelin kulbunu -x'e çeviren dönüş (derece).")]
        [SerializeField] private GlassShape _glassShape = new GlassShape(0.048f, 0.146f, 0.07f);
        [SerializeField] private float _glassTurn;

        [Tooltip("İçerken bardağın yatması: doluyken ve boşalırken (derece).")]
        [SerializeField] private Vector2 _glassTilt = new Vector2(28f, 72f);

        private SeatSips _sips;
        private Transform _glass;
        private Transform _drink;

        [Header("Oturarak bekleme (öneri)")]
        [Tooltip("Bar taburesinde pelvisin inişi ve kalça ekleminin yüksekliği (m).")]
        [SerializeField, Min(0f)] private float _stoolDrop = 0.1f;
        [SerializeField, Min(0f)] private float _stoolHip = 0.84f;

        [Tooltip("Yerde otururken kalça ekleminin yüksekliği (m).")]
        [SerializeField, Min(0f)] private float _floorHip = 0.13f;

        [Tooltip("Bar tezgahının üstü (m) ve bardağın yeri (x sağ, z öne; y tezgahtan).")]
        [SerializeField, Min(0f)] private float _barTop = 1.11f;
        [SerializeField] private Vector3 _barGlassSpot = new Vector3(0.2f, 0f, 0.54f);

        [Tooltip("Barda biten bardağın yenilenme süresi (sn).")]
        [SerializeField, Min(0f)] private float _refillSeconds = 5f;

        private StandAct _rest;
        private SeatSips _barSips;
        private int _barGlasses;
        private float _emptySeconds;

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
        private GameObject _plate;
        private Transform _food;
        private Transform _pastry;
        private Transform _bet;
        private CharacterView _view;
        private CardTable _table;
        private Vector3Int _tableKey;
        private Vector3 _center;
        private bool _eats;
        private float _top;
        private float _propsAt;

        // Aynı masadakiler aynı eli paylaşır (bu makinede). Anahtar: masanın yuvarlanmış yeri.
        private static readonly Dictionary<Vector3Int, CardTable> Tables = new Dictionary<Vector3Int, CardTable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetTables() => Tables.Clear();

        public bool IsSeated => _seated;

        private PanicAct _panic;
        private float _crawl;
        private Transform _shirt;

        /// <summary>Masanın altına girerken gövdenin öne kayması (m); host konuma ekler.</summary>
        public float CrawlOffset => Mathf.SmoothStep(0f, 1f, _crawl) * _panicMoves.CrawlForward;

        /// <summary>Masadaki o anki hareketi (ses ve parçacık bunu izler).</summary>
        public SeatAct Act { get; private set; }

        /// <summary>Alarm tepkisi; <see cref="PanicAct.None"/> oyuna döndürür.</summary>
        public void SetPanic(PanicAct act)
        {
            _panic = act;
            if (_shirt != null)
            {
                _shirt.gameObject.SetActive(act == PanicAct.Fold);
            }
        }

        private void TickCrawl()
        {
            var want = _seated && _panic == PanicAct.Hide ? 1f : 0f;
            if (Mathf.Approximately(_crawl, want))
            {
                return;
            }

            _crawl = Mathf.MoveTowards(_crawl, want, Time.deltaTime / _panicMoves.CrawlSeconds);
            if (_found && _seated)
            {
                _pelvis.localPosition = _pelvisPos + Vector3.down * Mathf.Lerp(_pelvisDrop, _panicMoves.CrawlDrop, Mathf.SmoothStep(0f, 1f, _crawl));
            }
        }

        /// <returns>Alarm varken masadaki oyun yerine bu çizilir.</returns>
        private bool PlayPanic()
        {
            var playing = _panic == PanicAct.None;
            _chips.gameObject.SetActive(playing);
            if (!playing && _glass != null)
            {
                _glass.gameObject.SetActive(false);
            }

            if (_plate != null)
            {
                _plate.SetActive(playing && _eats);
            }

            if (playing)
            {
                return false;
            }

            _cardA.gameObject.SetActive(false);
            _cardB.gameObject.SetActive(false);
            _bet.gameObject.SetActive(false);
            PlaceFood(false);
            if (_view != null)
            {
                _view.SetActing(_panicMoves.Pose(_panic, _top, _view.HeadLocal, Time.time));
                _view.LookAt(null);
            }

            if (_panic == PanicAct.Fold && _shirtModel != null)
            {
                if (_shirt == null)
                {
                    _shirt = Model(_shirtModel, "Shirt");
                }

                _shirt.gameObject.SetActive(true);
                var fold = _panicMoves.FoldPhase(Time.time);
                _shirt.localPosition = _panicMoves.FoldPoint(_top, Time.time);
                // Açıkken göğüs hizasında dik durur, katlanınca masaya yatar.
                _shirt.localRotation = Quaternion.Euler(Mathf.Lerp(20f, 80f, fold), 180f, 0f);
                _shirt.localScale = new Vector3(Mathf.Lerp(1f, 0.45f, fold), Mathf.Lerp(1f, 0.6f, fold), Mathf.Lerp(1f, 2.2f, fold));
            }

            return true;
        }

        /// <summary>Bugün aldığı içki sayısı (host'tan); artınca önüne dolu bardak gelir ve içmeye başlar.</summary>
        public void SetDrinks(int count)
        {
            _sips = _sips ?? new SeatSips(_sipTimes);
            _sips.SetServed(count);
        }

        /// <summary>Börek yiyenin elinde; her lokmada kısalır.</summary>
        private void PlaceFood(bool shown)
        {
            if (_food == null)
            {
                if (!shown || _foodModel == null || _foodPaperModel == null)
                {
                    return;
                }

                _food = Model(_foodPaperModel, "Food");
                _pastry = Model(_foodModel, "Pastry");
                _pastry.SetParent(_food, false);
            }

            shown = shown && _view != null && _view.TryGetFood(out _);
            _food.gameObject.SetActive(shown);
            if (shown && _view.TryGetFood(out var place))
            {
                _food.SetPositionAndRotation(place.position, place.rotation);
                _pastry.localScale = new Vector3(1f, _view.FoodLeft, 1f);
            }
        }

        private Vector3 GlassSpot => (_rest == StandAct.SitStool ? _barGlassSpot : _glassSpot) + Vector3.up * _top;

        /// <summary>
        /// Masada değil, bekleme sandalyesinde, yerde ya da bar taburesinde oturur; başka iş oturmayı bitirir. Barda önünde
        /// bardağı durur, bitince yenilenir (yalnızca görünüş; geliri Bar yazar).
        /// </summary>
        public void SetRest(StandAct act)
        {
            var rest = act.Sits() ? act : StandAct.None;
            if (rest == _rest)
            {
                return;
            }

            _rest = rest;
            ApplyPose();
            if (_view != null)
            {
                _view.SetActing(null);
                _view.LookAt(null);
                _view.SetSeatHip(rest == StandAct.SitStool ? _stoolHip : rest == StandAct.SitFloor ? _floorHip : (float?)null, rest == StandAct.SitFloor);
            }

            if (rest != StandAct.SitStool)
            {
                if (_props != null && !_seated)
                {
                    _props.SetActive(false);
                }

                return;
            }

            _top = _barTop;
            EnsureProps();
            _barSips = new SeatSips(_sipTimes);
            _barGlasses = 1;
            _barSips.SetServed(_barGlasses);
            _emptySeconds = 0f;
            _propsAt = Time.time + _propsDelay;
            _props.SetActive(false);
        }

        /// <summary>Taburede: bardağı önünde, ara ara içer.</summary>
        private void PlayBar()
        {
            _props.SetActive(Time.time >= _propsAt);
            foreach (var part in new[] { _cardA, _cardB, _chips, _bet })
            {
                part.gameObject.SetActive(false);
            }

            if (_plate != null)
            {
                _plate.SetActive(false);
            }

            _barSips.Tick(Time.deltaTime, true);
            _emptySeconds = _barSips.IsSipping || _barSips.Level > 0.02f ? 0f : _emptySeconds + Time.deltaTime;
            if (_emptySeconds > _refillSeconds)
            {
                _emptySeconds = 0f;
                _barSips.SetServed(++_barGlasses);
            }

            if (_view != null)
            {
                var pose = _moves.Pose(new SeatMoment(SeatAct.Rest, 0f, null, 0, false, false), _top, _view.HeadLocal, false);
                var sipping = _barSips.IsSipping && _glassModel != null;
                var tilt = sipping ? Mathf.Lerp(_glassTilt.y, _glassTilt.x, _barSips.Level) : 0f;
                _view.SetActing(sipping ? _moves.Sip(pose, _barSips.Phase, GlassSpot, _view.MouthLocal, _glassShape, tilt) : pose, sipping);
            }

            PlaceGlass(_barSips);
        }

        private void PlaceGlass(SeatSips sips)
        {
            var has = sips != null && sips.HasGlass && _glassModel != null && _drinkModel != null;
            if (_glass == null)
            {
                if (!has)
                {
                    return;
                }

                _glass = Model(_glassModel, "Glass");
                _drink = Model(_drinkModel, "Drink");
                _drink.SetParent(_glass, false);
                foreach (Transform model in _glass)
                {
                    model.localRotation = Quaternion.Euler(0f, _glassTurn, 0f) * model.localRotation;
                }
            }

            _glass.gameObject.SetActive(has);
            if (!has)
            {
                return;
            }

            var level = sips.Level;
            _drink.gameObject.SetActive(level > 0.02f);
            _drink.localScale = new Vector3(1f, Mathf.Max(0.02f, level), 1f);
            var table = _moves.GlassOnTable(GlassSpot);
            var place = new Pose(transform.TransformPoint(table.position), transform.rotation * table.rotation);
            if (sips.IsSipping && _view != null && _view.TryGetHand(false, out var wrist, out var hand))
            {
                // Bardak elin gerçekten vardığı yerde durur: kol yetişemese de avuçtan ayrılmaz.
                var held = GlassGrip.Glass(wrist, hand, _glassShape);
                var grip = SeatMoves.Gripped(sips.Phase);
                place = new Pose(Vector3.Lerp(place.position, held.position, grip), Quaternion.Slerp(place.rotation, held.rotation, grip));
            }

            _glass.SetPositionAndRotation(place.position, place.rotation);
        }

        private void Awake()
        {
            _view = GetComponent<CharacterView>();
            FindBones();
        }

        private void OnDestroy() => LeaveTable();

        /// <param name="table">Masanın merkezi (dünya).</param>
        /// <param name="eats">Yemeye gelen müşteri: önüne tabak konur.</param>
        public void SetSeated(bool seated, Vector3 table, bool eats = false)
        {
            if (_seated == seated)
            {
                return;
            }

            _seated = seated;
            ApplyPose();
            if (seated)
            {
                _eats = eats;
                _center = table;
                _top = MeasureTop(TableCenter);
                EnsureProps();
                _chips.localPosition = _chipSpot + Vector3.up * _top;
                JoinTable();
                if (eats && _plate == null && _plateModel != null)
                {
                    _plate = Instantiate(_plateModel, _props.transform, false);
                    _plate.name = "Plate";
                    _plate.transform.localPosition = _plateSpot + Vector3.up * _top;
                }

                if (_plate != null)
                {
                    _plate.SetActive(eats);
                }
            }
            else
            {
                LeaveTable();
            }

            if (_props != null)
            {
                _propsAt = Time.time + _propsDelay;
                _props.SetActive(false);
            }
        }

        private static readonly Collider[] Hits = new Collider[8];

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

            var sits = _seated || _rest != StandAct.None;
            var atTable = _seated || _rest == StandAct.SitStool; // Dizinde duran eli CustomerHands koyar.
            _pelvis.localPosition = sits ? _pelvisPos + Vector3.down * (_seated || _rest != StandAct.SitStool ? _pelvisDrop : _stoolDrop) : _pelvisPos;
            Rotate(_legL, _legLRot, _legPitch, sits);
            Rotate(_legR, _legRRot, _legPitch, sits);
            Rotate(_armL, _armLRot, _armPitch, atTable);
            Rotate(_armR, _armRRot, _armPitch, atTable);
        }

        private static void Rotate(Transform bone, Quaternion rest, float pitch, bool on)
        {
            if (bone != null)
            {
                bone.localRotation = on ? rest * Quaternion.Euler(pitch, 0f, 0f) : rest;
            }
        }

        private Vector3 TableCenter => new Vector3(_center.x, transform.position.y, _center.z);

        private void JoinTable()
        {
            LeaveTable();
            var center = TableCenter;
            _tableKey = Vector3Int.RoundToInt(center * 2f);
            if (!Tables.TryGetValue(_tableKey, out _table))
            {
                _table = new CardTable(_round, new System.Random(_tableKey.GetHashCode() ^ System.Environment.TickCount));
                Tables[_tableKey] = _table;
            }

            var side = transform.position - center;
            _table.Join(this, Mathf.Atan2(side.x, side.z));
        }

        private void LeaveTable()
        {
            if (_table == null)
            {
                return;
            }

            _table.Leave(this);
            if (_table.MemberCount == 0)
            {
                Tables.Remove(_tableKey);
            }

            _table = null;
            if (_view != null)
            {
                _view.SetActing(null);
                _view.LookAt(null);
            }
        }

        /// <summary>Masa üstünün yüksekliği; eşya seviyesine göre değişir (plastik, ahşap, cozy).</summary>
        private float MeasureTop(Vector3 center)
        {
            var count = Physics.OverlapSphereNonAlloc(center + Vector3.up * (_tableHeight - 0.05f), 0.15f, Hits, ~0, QueryTriggerInteraction.Ignore);
            for (var i = 0; i < count; i++)
            {
                var root = Hits[i].attachedRigidbody != null ? Hits[i].attachedRigidbody.transform : Hits[i].transform;
                foreach (var r in root.GetComponentsInChildren<Renderer>())
                {
                    var bounds = r.bounds;
                    if (r.enabled && bounds.size.x > 1f && Mathf.Abs(bounds.max.y - _tableHeight) < 0.1f)
                    {
                        return bounds.max.y - transform.position.y;
                    }
                }
            }

            return _tableHeight;
        }

        private void LateUpdate()
        {
            TickCrawl();
            if (_rest == StandAct.SitStool && !_seated)
            {
                PlayBar();
                return;
            }

            if (!_seated || _props == null || _table == null)
            {
                return;
            }

            _props.SetActive(Time.time >= _propsAt);
            if (PlayPanic())
            {
                return;
            }

            var moment = _table.At(this, Time.timeAsDouble);
            Act = moment.Act;
            var holds = !_eats && moment.HasCards && moment.Act != SeatAct.Reveal && moment.Act != SeatAct.Win && moment.Act != SeatAct.Lose;
            _sips?.Tick(Time.deltaTime, moment.Act == SeatAct.Rest || moment.Act == SeatAct.Watch);
            if (_view != null)
            {
                var pose = _moves.Pose(moment, _top, _view.HeadLocal, !_eats);
                var sipping = _sips != null && _sips.IsSipping && _glassModel != null;
                var tilt = sipping ? Mathf.Lerp(_glassTilt.y, _glassTilt.x, _sips.Level) : 0f;
                _view.SetActing(sipping ? _moves.Sip(pose, _sips.Phase, GlassSpot, _view.MouthLocal, _glassShape, tilt) : pose, sipping);
                _view.LookAt(sipping && SeatMoves.Drinking(_sips.Phase) > 0.1f ? null : GazePoint(moment));
            }

            PlaceCards(moment, holds);
            PlaceBet(moment);
            PlaceGlass(_sips);
            PlaceFood(_eats);
        }

        private Vector3? GazePoint(SeatMoment moment)
        {
            if (moment.Act == SeatAct.Lose && moment.Focus is CustomerSeatPose winner && winner != null)
            {
                return winner.HeadPoint;
            }

            if (moment.Act == SeatAct.Watch && moment.Focus is CustomerSeatPose active && active != null)
            {
                return active.HeadPoint;
            }

            // Kartına, açılan kartlara ya da ortadaki çiplere.
            return moment.Act == SeatAct.Win ? (Vector3?)null : TableCenter + Vector3.up * _top;
        }

        private Vector3 HeadPoint => _view != null ? transform.TransformPoint(_view.HeadLocal) : transform.position + Vector3.up * 1.2f;

        private void PlaceCards(SeatMoment moment, bool holds)
        {
            var shown = moment.HasCards && !(moment.Act == SeatAct.Deal && moment.Progress < 0.1f);
            _cardA.gameObject.SetActive(shown);
            _cardB.gameObject.SetActive(shown);
            if (!shown)
            {
                return;
            }

            var step = LimbMath.Ease(10f, Time.deltaTime);
            var spot = _cardSpot + Vector3.up * _top;
            var faceUp = moment.Act == SeatAct.Win || moment.Act == SeatAct.Lose || (moment.Act == SeatAct.Reveal && moment.Progress > 0.35f);
            if (moment.Act == SeatAct.Deal && moment.Progress < 0.75f)
            {
                // Desteden önüne kayar.
                var slide = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.1f, 0.5f, moment.Progress));
                var from = new Vector3(0f, spot.y, Vector3.Distance(TableCenter, transform.position));
                Lay(_cardA, Vector3.Lerp(from, spot + new Vector3(-0.05f, 0f, 0f), slide), slide * 360f - 8f, false, 1f);
                Lay(_cardB, Vector3.Lerp(from, spot + new Vector3(0.05f, 0.003f, 0.01f), slide), slide * 360f + 8f, false, 1f);
                return;
            }

            if (holds && _view != null && _view.TryGetHand(true, out var wrist, out var hand))
            {
                var point = wrist + hand * _cardInHand;
                var head = HeadPoint;
                Hold(_cardA, point, head, 9f, 0f, step);
                Hold(_cardB, point, head, -11f, 0.004f, step);
                return;
            }

            Lay(_cardA, spot + new Vector3(-0.055f, 0f, 0f), -8f, faceUp, step);
            Lay(_cardB, spot + new Vector3(0.055f, 0.003f, 0.01f), 8f, faceUp, step);
        }

        /// <summary>Elde: yüzü oyuncuya, sırtı masaya bakar.</summary>
        private static void Hold(Transform card, Vector3 point, Vector3 head, float fan, float behind, float step)
        {
            var toHead = (head - point).normalized;
            var up = Vector3.ProjectOnPlane(Vector3.up, toHead).normalized;
            // Kartın +y'si sırtı: başa ters bakar.
            var rotation = Quaternion.AngleAxis(fan, toHead) * Quaternion.LookRotation(up, -toHead);
            card.SetPositionAndRotation(Vector3.Lerp(card.position, point + rotation * new Vector3(0f, behind, 0.03f), step * 2f),
                Quaternion.Slerp(card.rotation, rotation, step * 2f));
        }

        private static void Lay(Transform card, Vector3 local, float yaw, bool faceUp, float step)
        {
            card.localPosition = Vector3.Lerp(card.localPosition, local, step);
            card.localRotation = Quaternion.Slerp(card.localRotation, Quaternion.Euler(0f, yaw, faceUp ? 180f : 0f), step);
        }

        private void PlaceBet(SeatMoment moment)
        {
            _bet.gameObject.SetActive(moment.HasBet);
            if (!moment.HasBet)
            {
                _chips.localScale = Vector3.one;
                return;
            }

            _chips.localScale = new Vector3(1f, 1f - _betHeight * 0.6f, 1f);
            var from = _chips.position;
            var pot = TableCenter - transform.forward * _potRadius + Vector3.up * _top;
            var progress = moment.Act == SeatAct.Bet ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.7f, moment.Progress)) : 1f;
            var point = Vector3.Lerp(from, pot, progress);
            var toWinner = moment.Act == SeatAct.Win || moment.Act == SeatAct.Lose ? Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.6f, 0.95f, moment.Progress)) : 0f;
            if (toWinner > 0f)
            {
                // Kazanan toplar; kasa kazandıysa ortada kaybolur.
                var winner = moment.Act == SeatAct.Win ? this : moment.Focus as CustomerSeatPose;
                point = Vector3.Lerp(point, winner != null ? winner._chips.position : TableCenter + Vector3.up * _top, toWinner);
            }

            _bet.SetPositionAndRotation(point, transform.rotation);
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
            if (_cardModel != null && _chipsModel != null)
            {
                _cardA = Model(_cardModel, "CardA");
                _cardB = Model(_cardModel, "CardB");
                _chips = Model(_chipsModel, "Chips");
                _bet = Model(_chipsModel, "Bet");
            }
            else
            {
                _cardA = Box("CardA", new Vector3(0.09f, 0.004f, 0.13f), new Color(0.95f, 0.95f, 0.92f));
                _cardB = Box("CardB", new Vector3(0.09f, 0.004f, 0.13f), new Color(0.75f, 0.15f, 0.15f));
                _chips = Box("Chips", new Vector3(0.07f, 0.04f, 0.07f), new Color(0.15f, 0.45f, 0.25f));
                _bet = Box("Bet", new Vector3(0.07f, 0.04f, 0.07f), new Color(0.15f, 0.45f, 0.25f));
            }

            _bet.localScale = new Vector3(1f, _betHeight, 1f);
        }

        private Transform Box(string partName, Vector3 size, Color color)
        {
            var pivot = new GameObject(partName).transform;
            pivot.SetParent(_props.transform, false);
            Prop(PrimitiveType.Cube, "Mesh", Vector3.up * (size.y * 0.5f), size, color, pivot);
            return pivot;
        }

        private Transform Model(GameObject model, string partName)
        {
            // Dönüş ve ölçek üst nesnede: FBX kökünün kendi dönüşü bozulmaz.
            var pivot = new GameObject(partName).transform;
            pivot.SetParent(_props.transform, false);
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
