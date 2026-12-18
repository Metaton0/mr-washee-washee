using UnityEngine;

namespace MrWashee.Roles
{
    /// <summary>
    /// 5'ten az oyuncuda oyunun nasıl kolaylaştığı (docs/10, öneri). Boş roller doldurulmaz (karar, Ferhat 2026-12-13).
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Roles/Player Scaling Config", fileName = "PlayerScalingConfig")]
    public sealed class PlayerScalingConfig : ScriptableObject
    {
        public const int MaxPlayers = 5;

        [Tooltip("Sıra: 1, 2, 3, 4, 5 oyuncu. docs/10 tablosu.")]
        [SerializeField] private PlayerScaling[] _byPlayerCount =
        {
            new PlayerScaling(0.6f, 0.3f, 0.5f, 1),
            new PlayerScaling(0.75f, 0.45f, 0.65f, 2),
            new PlayerScaling(0.85f, 0.6f, 0.8f, 2),
            new PlayerScaling(0.95f, 0.8f, 0.9f, 3),
            new PlayerScaling(1f, 1f, 1f, 3),
        };

        [Tooltip("Barmen boş bir rolün işini yaparken süre çarpanı (tamir, yakalama, aklama). docs/10, öneri.")]
        [SerializeField, Min(1f)] private float _bartenderStandInTimeMultiplier = 1.5f;

        public float BartenderStandInTimeMultiplier => _bartenderStandInTimeMultiplier;

        /// <summary>Oyuncu sayısının çarpanları. 1'den az 1, 5'ten çok 5 sayılır.</summary>
        public PlayerScaling For(int playerCount)
        {
            var index = Mathf.Clamp(playerCount, 1, MaxPlayers) - 1;
            return _byPlayerCount[Mathf.Min(index, _byPlayerCount.Length - 1)];
        }

        public int RowCount => _byPlayerCount.Length;
    }
}
