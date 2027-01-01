using MrWashee.Characters;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Oyuncunun elindeki küçük eşyayı gösterir (<see cref="HandItems"/>): kendi ekranında sağ elinde, başkalarının ekranında
    /// karakterinin sağ elinde. Yalnızca görünüş. Modelleri <c>Kurulum/Bar görünüşü</c> bağlar.
    /// </summary>
    [DefaultExecutionOrder(200)] // Eller CharacterView.LateUpdate'te yerleşir.
    public sealed class HandItemView : MonoBehaviour
    {
        [SerializeField] private PlayerAvatar _avatar;
        [SerializeField] private FistsView _fists;
        [SerializeField] private CharacterView _character;

        [Tooltip("Ekrandaki sağ elin içindeki bardak.")]
        [SerializeField] private GameObject _ownDrink;

        [Tooltip("Karakterin elindeki bardak.")]
        [SerializeField] private Transform _worldDrink;

        [Tooltip("Bardağın gövde yarıçapı, boyu ve elin tabandan yüksekliği (m).")]
        [SerializeField] private GlassShape _glass = new GlassShape(0.048f, 0.146f, 0.07f);

        [Tooltip("Taşınan bardağın karaktere göre yeri (taban; x sağ, y yukarı, z öne).")]
        [SerializeField] private Vector3 _drinkSpot = new Vector3(0.14f, 1.02f, 0.36f);

        [Tooltip("Taşırken karakterin elleri (x sağ, y yukarı, z öne).")]
        [SerializeField] private SeatActing _carry = new SeatActing
        {
            Right = new HandPose(new Vector3(0.2f, 1.08f, 0.3f), new Vector3(-0.25f, 0.1f, 0.95f), new Vector3(-1f, 0f, -0.2f), 0.6f),
            Left = new HandPose(new Vector3(-0.27f, 0.8f, 0.04f), new Vector3(0f, -1f, 0.15f), new Vector3(1f, 0f, 0f), 0.3f)
        };

        [Header("Bırakınca")]
        [Tooltip("Yere bırakılan bardak bu kadar sonra kaybolur (sn).")]
        [SerializeField, Min(0f)] private float _droppedSeconds = 6f;

        [Tooltip("Bardak elden bu hızla öne çıkar (m/sn).")]
        [SerializeField, Min(0f)] private float _dropPush = 1.1f;

        private bool _shown;
        private ToolWorkView _tool;

        private void Awake()
        {
            _tool = GetComponent<ToolWorkView>();
            Show(false);
        }

        private void OnEnable() => HandItems.Dropped += OnDropped;

        private void OnDisable() => HandItems.Dropped -= OnDropped;

        /// <summary>Bardağın bir kopyası elden düşüp yuvarlanır. Yalnızca görünüş; hiçbir şeye çarpıp kırmaz.</summary>
        private void OnDropped(int player)
        {
            if (_avatar == null || _worldDrink == null || player != _avatar.Id.Value)
            {
                return;
            }

            var body = _avatar.transform;
            var turn = Quaternion.LookRotation(body.forward);
            var glass = Instantiate(_worldDrink.gameObject, body.position + turn * _drinkSpot, turn);
            glass.name = "DroppedDrink";
            glass.transform.localScale = _worldDrink.lossyScale;
            glass.SetActive(true);
            var solid = glass.AddComponent<CapsuleCollider>();
            var scale = Mathf.Max(0.0001f, glass.transform.lossyScale.y);
            solid.radius = _glass.Radius / scale;
            solid.height = _glass.Height / scale;
            solid.center = Vector3.up * (_glass.Height * 0.5f / scale);
            var rigid = glass.AddComponent<Rigidbody>();
            rigid.mass = 0.2f;
            foreach (var own in GetComponentsInParent<Collider>())
            {
                Physics.IgnoreCollision(solid, own);
            }

            rigid.linearVelocity = body.forward * _dropPush;
            rigid.angularVelocity = body.right * 3f;
            Destroy(glass, _droppedSeconds);
        }

        private void LateUpdate()
        {
            var carries = _avatar != null && HandItems.Of(_avatar.Id.Value) == HandItems.Drink
                && (_tool == null || !_tool.IsWorking); // Tamir ederken elde anahtar var.
            if (carries != _shown)
            {
                Show(carries);
            }

            if (_shown && _worldDrink != null && _worldDrink.gameObject.activeSelf && _character.TryGetHand(false, out var wrist, out var hand))
            {
                // Bardak avuçta kalır; el dik tuttuğu için içki dökülmez.
                var held = GlassGrip.Glass(wrist, hand, _glass);
                _worldDrink.SetPositionAndRotation(held.position, held.rotation);
            }
        }

        private void Show(bool shown)
        {
            _shown = shown;
            var own = _avatar != null && _avatar.IsOwner;
            if (_fists != null)
            {
                _fists.CarriesItem = shown && own;
            }

            if (_ownDrink != null)
            {
                _ownDrink.SetActive(shown && own);
            }

            if (_worldDrink != null)
            {
                _worldDrink.gameObject.SetActive(shown && !own);
            }

            if (_character != null && !own)
            {
                var carry = _carry;
                carry.Right = GlassGrip.Hand(new Pose(_drinkSpot, Quaternion.AngleAxis(-20f, Vector3.up)), _glass, 1f);
                _character.SetGesture(shown ? carry : (SeatActing?)null);
            }
        }
    }
}
