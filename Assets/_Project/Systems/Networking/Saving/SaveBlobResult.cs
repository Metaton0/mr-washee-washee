namespace MrWashee.Networking
{
    /// <summary>Kayıt baytı gönderme/alma sonucu.</summary>
    public enum SaveBlobResult
    {
        Sent,
        Stored,
        /// <summary>Gönderecek ya da saklayacak kayıt yok (boş).</summary>
        NoSave,
        /// <summary>Kayıt yapılandırılmış sınırdan büyük.</summary>
        TooLarge,
        /// <summary>Mesaj sürümü bilinmiyor.</summary>
        UnknownVersion,
        /// <summary>Yalnızca host kayıt gönderir.</summary>
        NotHost
    }
}
