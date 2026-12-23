using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>Tezgahın altındaki gizli zil: vidalanmış plastik ördek (#164). E ile basılır, ezilip vaklar.</summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class AlarmBell : NetworkBehaviour, IInteractable
    {
        [SerializeField] private AlarmController _controller;
        [SerializeField] private Transform _duck;
        [SerializeField] private GameObject _marker;
        [SerializeField] private AudioSource _squeak;
        [SerializeField] private string _promptKey = "alarm.prompt.ring";

        [Tooltip("Ezilme: süre (sn), en basık hal (oran).")]
        [SerializeField] private Vector2 _squash = new Vector2(0.45f, 0.45f);

        private float _press = 1f;

        public string PromptKey => _promptKey;

        public void Configure(AlarmController controller, Transform duck, GameObject marker, AudioSource squeak)
        {
            _controller = controller;
            _duck = duck;
            _marker = marker;
            _squeak = squeak;
        }

        public bool CanInteract(PlayerId actor) => _controller != null && _controller.CanRing;

        public void Interact(PlayerId actor)
        {
            if (!IsServerInitialized)
            {
                return;
            }

            _controller.Ring();
            RpcPressed();
        }

        [ObserversRpc]
        private void RpcPressed()
        {
            _press = 0f;
            if (_squeak != null)
            {
                _squeak.Play();
            }
        }

        private void Update()
        {
            if (_marker != null && _controller != null && _marker.activeSelf != _controller.BellWanted)
            {
                _marker.SetActive(_controller.BellWanted);
            }

            if (_press >= 1f || _duck == null)
            {
                return;
            }

            _press = Mathf.Min(1f, _press + Time.deltaTime / Mathf.Max(0.05f, _squash.x));
            var squeeze = Mathf.Sin(Mathf.Pow(_press, 0.5f) * Mathf.PI) * (1f - _squash.y) + Mathf.Sin(_press * 22f) * 0.06f * (1f - _press);
            _duck.localScale = new Vector3(1f + squeeze * 0.35f, 1f - squeeze, 1f + squeeze * 0.35f);
        }
    }
}
