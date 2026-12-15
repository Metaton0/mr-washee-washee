namespace MrWashee.Networking
{
    /// <summary>Kayıt baytı mesajının sürümü. Biçim değişirse artırılır; bilinmeyen sürüm reddedilir.</summary>
    public static class SaveBlobProtocol
    {
        public const byte Version = 1;
    }
}
