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

        [Tooltip("Bardağın karakterin bileğine göre yeri: yana, avuca, parmak yönüne (m).")]
        [SerializeField] private Vector3 _inHand = new Vector3(0f, 0.05f, 0.09f);

        [Tooltip("Taşırken karakterin elleri (x sağ, y yukarı, z öne).")]
        [SerializeField] private SeatActing _carry = new SeatActing
        {
            Right = new HandPose(new Vector3(0.2f, 1.08f, 0.3f), new Vector3(-0.25f, 0.1f, 0.95f), new Vector3(-1f, 0f, -0.2f), 0.6f),
            Left = new HandPose(new Vector3(-0.27f, 0.8f, 0.04f), new Vector3(0f, -1f, 0.15f), new Vector3(1f, 0f, 0f), 0.3f)
        };

        private bool _shown;

        private void Awake() => Show(false);

        private void LateUpdate()
        {
            var carries = _avatar != null && HandItems.Of(_avatar.Id.Value) == HandItems.Drink;
            if (carries != _shown)
            {
                Show(carries);
            }

            if (_shown && _worldDrink != null && _worldDrink.gameObject.activeSelf && _character.TryGetHand(false, out var wrist, out var hand))
            {
                // Bardak elde ama hep dik: içki dökülmez.
                _worldDrink.SetPositionAndRotation(wrist + hand * _inHand + Vector3.down * 0.06f, Quaternion.Euler(0f, transform.eulerAngles.y, 0f));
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
                _character.SetGesture(shown ? _carry : (SeatActing?)null);
            }
        }
    }
}
