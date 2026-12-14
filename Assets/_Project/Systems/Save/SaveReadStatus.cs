namespace MrWashee.Save
{
    /// <summary>Bir kaydı okumanın sonucu.</summary>
    public enum SaveReadStatus
    {
        Ok = 0,

        /// <summary>Bu <c>runId</c> için kayıt yok.</summary>
        NotFound = 1,

        /// <summary>JSON okunamadı ya da <c>checksum</c> tutmuyor (yarım yazma, elle düzenleme).</summary>
        Corrupt = 2,

        /// <summary>Kayıt bu oyunun bildiğinden yeni bir <c>saveVersion</c> ile yazılmış.</summary>
        TooNew = 3,

        /// <summary>Tam sürüm kaydı demoda açılamaz.</summary>
        WrongBuild = 4,

        /// <summary>Kök alanlardan biri geçersiz (ör. <c>runId</c> GUID değil, <c>day</c> 1'den küçük).</summary>
        Invalid = 5,

        /// <summary>Ağdan gelen kayıt boyut sınırını aşıyor.</summary>
        TooLarge = 6,

        /// <summary>Kayıt geçerli ama diske yazılamadı (disk dolu, izin yok…).</summary>
        WriteFailed = 7
    }
}
