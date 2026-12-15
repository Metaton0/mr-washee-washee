namespace MrWashee.Networking
{
    public enum LobbyEscapeAction
    {
        LeaveLobby,
        BackToMainMenu
    }

    /// <summary>Lobi ekranında ESC: lobideysen lobiden çık, değilsen ana menüye dön. Düz C#.</summary>
    public static class LobbyEscape
    {
        public static LobbyEscapeAction Resolve(bool inLobby) =>
            inLobby ? LobbyEscapeAction.LeaveLobby : LobbyEscapeAction.BackToMainMenu;
    }
}
