using UnityEngine;

namespace MrWashee.Tables
{
    /// <summary>
    /// Bir hile yöntemi ([docs/11](../../../../../docs/11-npc.md#yöntemler-havuz-her-oyunda-3ü-seçilir)). Görünüşü (işaret
    /// animasyonu) müşteri tarafında <see cref="Id"/>'ye göre seçilir. Yeni yöntem = yeni asset + <c>CheatingConfig</c> havuzu.
    /// </summary>
    [CreateAssetMenu(fileName = "CheatMethod", menuName = "MrWashee/Tables/Cheat Method")]
    public sealed class CheatMethodDefinition : ScriptableObject
    {
        [Tooltip("Sabit metin id (kayıtta ve olaylarda bu durur, değiştirilmez).")]
        [SerializeField] private string _id = "sleeve_card";

        [Tooltip("İki kişi birlikte yapar; ikisi de yakalanmalı (Ortaklı işaret).")]
        [SerializeField] private bool _partnered;

        [Tooltip("Masa başında oyuncu varken işaret aralığı çarpanı (1 = etkisiz; Fiş çalma: daha az yapar).")]
        [Min(1f)] [SerializeField] private float _attendedIntervalMultiplier = 1f;

        [Tooltip("Ne yaptığı (tasarımcı notu, ekranda görünmez).")]
        [TextArea] [SerializeField] private string _designNote;

        public string Id => _id;

        public CheatMethod CreateMethod() => new CheatMethod(_id, _partnered, _attendedIntervalMultiplier);
    }
}
