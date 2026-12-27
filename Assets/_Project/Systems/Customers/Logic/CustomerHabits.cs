using System;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Müşterinin beklerken ve oynarken alışkanlıkları (öneri, oyun testi notları): yıkama sürerken oturması, boş makineyi
    /// oturarak beklemesi, masada tek başına kalmaması, yanlışlıkla gazinoya girince ne yaptığı. Sayılar
    /// <c>CustomerFlowConfig</c>'te; <c>default</c> değer bunların hepsini kapatır.
    /// </summary>
    [Serializable]
    public struct CustomerHabits
    {
        [Header("Yıkama sürerken")]
        [Tooltip("Makineyi doldurup çalıştırma süresi (sn); sonra oturacak yer bakar.")]
        [Min(0f)] public float LoadSeconds;

        [Tooltip("Yıkamanın bitmesine bu kadar kala kalkıp makinesine döner (sn).")]
        [Min(0f)] public float UnloadSeconds;

        [Tooltip("Bekleme sandalyesine oturanların oranı; sandalye yoksa makinesinin önünde kalır.")]
        [Range(0f, 1f)] public float ChairShare;

        [Tooltip("Makinesinin önünde yere oturanların oranı. Kalanlar ayakta bekler.")]
        [Range(0f, 1f)] public float FloorShare;

        [Tooltip("Boş makine bekleyenlere kalsın diye yıkaması sürenlerin oturmadığı sandalye sayısı.")]
        [Min(0)] public int SparedChairs;

        [Header("Boş makine beklerken")]
        [Tooltip("Oturarak bekleyen, sırada bekleyene göre bu oranda sıkılır.")]
        [Range(0f, 1f)] public float SeatedWaitMoodFactor;

        [Header("Masada tek başına")]
        [Tooltip("Masada kimse yokken bu kadar oturur, sonra bara geçer ya da başka masaya katılır (sn). 0 = kapalı.")]
        [Min(0f)] public float AloneSeconds;

        [Tooltip("Masaya biri gelince bardan bu kadar sonra kalkar (sn).")]
        [Min(0f)] public float CompanySeconds;

        [Header("Yanlışlıkla gazinoya girince")]
        [Tooltip("Perdenin arkasında şaşkın şaşkın bakınma süresi (sn). 0 = girmeden dükkanı terk eder.")]
        [Min(0f)] public float ExploreSeconds;
    }

    /// <summary>Müşterinin kendi kendine yaptığı şey; Unity tarafı cümlesini söyletir.</summary>
    public enum CustomerMoment
    {
        /// <summary>Boş makine yok: oturup bekliyor.</summary>
        WaitsForMachine = 0,

        /// <summary>Beklediği makine boşaldı.</summary>
        GotMachine = 1,

        /// <summary>Perdenin arkasını gördü.</summary>
        Surprised = 2,

        /// <summary>Gördüğünü beğendi, masaya oturuyor.</summary>
        StaysToPlay = 3,

        /// <summary>Çamaşırını yıkatmaya geri döndü.</summary>
        BackToCounter = 4,

        /// <summary>Masada kimse yok, barda.</summary>
        AloneAtBar = 5,

        /// <summary>Oynayacak biri bulundu, masaya geçiyor.</summary>
        FoundCompany = 6,

        /// <summary>Yanlış yere yollandı, dükkandan çıkıyor.</summary>
        Offended = 7,

        /// <summary>Sabrı bitti, dükkandan çıkıyor.</summary>
        GaveUp = 8,

        /// <summary>Hileci ama kanıtsız suçlandı: inkar eder.</summary>
        DeniesCheating = 9,

        /// <summary>Masumken hileci dendi, kırılıp çıkıyor.</summary>
        FalselyAccused = 10,

        /// <summary>Hile yaparken yakalandı, kalkıyor.</summary>
        CaughtCheating = 11
    }
}
