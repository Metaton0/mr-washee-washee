using System;

namespace MrWashee.UI
{
    /// <summary>Menü eylemini sahne adına çevirir. Düz C#, Unity'siz test edilir.</summary>
    public static class SceneFlow
    {
        public static string SceneFor(MenuAction action, string mainMenu, string lobby, string venuePreview)
        {
            switch (action)
            {
                case MenuAction.BackToMainMenu: return mainMenu;
                case MenuAction.OpenLobby: return lobby;
                case MenuAction.ExploreVenue: return venuePreview;
                case MenuAction.Quit: return string.Empty;
                default: throw new ArgumentOutOfRangeException(nameof(action), action, null);
            }
        }
    }
}
