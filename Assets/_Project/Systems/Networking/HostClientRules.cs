namespace MrWashee.Networking
{
    /// <summary>
    /// Host'un kendi istemcisini tanır. Düz C#. FishNet <c>IsLocalClient</c>'ı ancak kimlik doğrulama bitince doğru verir;
    /// bağlantı başladığı anda host'un istemcisi de yabancı görünür ve oturum onu atardı.
    /// </summary>
    public static class HostClientRules
    {
        /// <summary>FishySteamworks'ün host istemcisine ayırdığı numara (<c>FishySteamworks.CLIENT_HOST_ID</c>, eklentide internal).</summary>
        public const int SteamHostClientId = short.MaxValue;

        /// <param name="isLocalClient">FishNet'in cevabı; bağlantı başlarken henüz <c>false</c> olabilir.</param>
        /// <param name="keyByConnectionId">Yerel deneme (Tugboat): ayrılmış numara yoktur.</param>
        public static bool IsHostOwn(int connectionId, bool isLocalClient, bool keyByConnectionId) =>
            isLocalClient || (!keyByConnectionId && connectionId == SteamHostClientId);
    }
}
