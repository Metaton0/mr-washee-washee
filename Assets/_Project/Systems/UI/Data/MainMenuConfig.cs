using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Ana menü ayarları. Sayılar kodda değil burada.</summary>
    [CreateAssetMenu(menuName = "MrWashee/UI/Main Menu Config", fileName = "MainMenuConfig")]
    public sealed class MainMenuConfig : ScriptableObject
    {
        [Tooltip("\"Devam et\" listesinde gösterilen en fazla oyun (en yeni önce).")]
        [Min(1)] [SerializeField] private int _maxContinueEntries = 5;

        public int MaxContinueEntries => _maxContinueEntries;
    }
}
