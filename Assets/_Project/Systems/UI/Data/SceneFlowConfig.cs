using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Açılış akışındaki sahne adları. Adlar kodda değil burada durur; sahne adı değişirse yalnızca bu dosya değişir.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/UI/Scene Flow Config", fileName = "SceneFlowConfig")]
    public sealed class SceneFlowConfig : ScriptableObject
    {
        [Tooltip("Boot'tan sonra açılan sahne.")]
        [SerializeField] private string _mainMenuScene = "MainMenu";

        [Tooltip("Ana menüde \"Oyna\" ile açılan çok oyunculu lobi.")]
        [SerializeField] private string _lobbyScene = "Lobby";

        [Tooltip("Ana menüde \"Mekânı gez\" ile açılan tek kişilik greybox önizleme.")]
        [SerializeField] private string _venuePreviewScene = "Venue";

        public string MainMenuScene => _mainMenuScene;
        public string LobbyScene => _lobbyScene;
        public string VenuePreviewScene => _venuePreviewScene;

        /// <summary>Menü eyleminin açacağı sahne. <see cref="MenuAction.Quit"/> için boş döner.</summary>
        public string SceneFor(MenuAction action) => SceneFlow.SceneFor(action, _mainMenuScene, _lobbyScene, _venuePreviewScene);
    }
}
