using FishNet.Object;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Upgrades
{
    /// <summary>
    /// Gazinoda bir dekor parçasının yeri (greybox). Parça alınmadıysa görünmez. Alınınca yarı saydam "hayalet" ve
    /// "E · Yerleştir" ipucu çıkar; hile tespitçisi (boşsa herkes) E'ye basınca <see cref="DecorConfig"/> süresi kadar
    /// yerleştirilir, sonra gerçek parça görünür ve yeni müşterilerin baz mutluluğu artar (docs/10). Karar host'ta
    /// (<see cref="UpgradesController.TryPlaceDecor"/>); görünüş herkeste controller'ın eşitlenmiş listesinden.
    /// </summary>
    [RequireComponent(typeof(NetworkObject))]
    public sealed class DecorSpot : NetworkBehaviour, IInteractable
    {
        public const string PromptPlace = "upgrades.decor.place";
        public const string PromptPlacing = "upgrades.decor.placing";

        [Tooltip("Geliştirme id'si (UpgradeIds: decor_lamp, decor_rug, decor_painting).")]
        [SerializeField] private string _upgradeId = "";

        [SerializeField] private UpgradesController _controller;

        [Tooltip("Alınmış, yerleştirilmemiş parça (yarı saydam).")]
        [SerializeField] private GameObject _ghost;

        [Tooltip("Yerleşmiş parça.")]
        [SerializeField] private GameObject _placed;

        [Tooltip("Bakınca vurulan çarpıştırıcı; yalnızca yerleştirilebilirken açık.")]
        [SerializeField] private Collider _lookCollider;

        public string UpgradeId => _upgradeId;

        public string PromptKey => _controller != null && _controller.IsDecorPlacing(_upgradeId) ? PromptPlacing : PromptPlace;

        public bool CanInteract(PlayerId actor) => _controller != null && _controller.CanPlaceDecor(_upgradeId, actor);

        public void Interact(PlayerId actor)
        {
            if (IsServerInitialized && _controller != null)
            {
                _controller.TryPlaceDecor(_upgradeId, actor);
            }
        }

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }

            var owned = _controller.Owns(_upgradeId);
            var placed = _controller.IsDecorPlaced(_upgradeId);
            SetActive(_placed, placed);
            SetActive(_ghost, owned && !placed);
            if (_lookCollider != null && _lookCollider.enabled != (owned && !placed))
            {
                _lookCollider.enabled = owned && !placed;
            }
        }

        private static void SetActive(GameObject go, bool active)
        {
            if (go != null && go.activeSelf != active)
            {
                go.SetActive(active);
            }
        }
    }
}
