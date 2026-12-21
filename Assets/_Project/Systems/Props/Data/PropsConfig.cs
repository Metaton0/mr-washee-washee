using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>Enkaz ve çarpma bildirimi ayarları ([docs/13](../../../../../docs/13-kavga-fizik.md#kırılabilir-eşyalar)).</summary>
    [CreateAssetMenu(fileName = "PropsConfig", menuName = "MrWashee/Props/Props Config")]
    public sealed class PropsConfig : ScriptableObject
    {
        [Header("Enkaz (her makinede yerel)")]
        [Tooltip("Enkaz kaç sn sonra kaybolur.")]
        [Min(0f)] [SerializeField] private float _debrisLifetimeSeconds = 6f;

        [Tooltip("Kaybolurken küçülme süresi (sn), ömrün sonunda.")]
        [Min(0f)] [SerializeField] private float _debrisShrinkSeconds = 0.5f;

        [Tooltip("Aynı anda en fazla enkaz parçası.")]
        [Min(1)] [SerializeField] private int _maxDebrisPieces = 40;

        [Tooltip("Parçaların çarpma yönünde fırlama hızı (m/sn).")]
        [Min(0f)] [SerializeField] private float _debrisScatterSpeed = 2.5f;

        [Header("Çarpma bildirimi")]
        [Tooltip("İstemcinin bildirdiği çarpma hızı en çok bu kadar kabul edilir (m/sn).")]
        [Min(0f)] [SerializeField] private float _maxReportedImpactSpeed = 20f;

        [Tooltip("İstemcinin bildirdiği çarpmada çarpan cisim eşyaya en çok bu kadar uzak olabilir (m, host'un gördüğü konum).")]
        [Min(0f)] [SerializeField] private float _maxReportDistance = 3f;

        [Tooltip("Bir istemci bu pencerede en çok bu kadar çarpma bildirebilir (sahte bildirimle art arda kırdırmayı sınırlar).")]
        [Min(0)] [SerializeField] private int _maxReportsPerWindow = 6;

        [Tooltip("Bildirim bütçesinin penceresi (sn).")]
        [Min(0.1f)] [SerializeField] private float _reportWindowSeconds = 1f;

        [Header("Ödül ekranı (docs/27)")]
        [Tooltip("Eşya kırılınca bu kadar saniye içinde çarpan cismi (ya da eşyanın kendisini) tutan/fırlatan/vuran oyuncu 'kırdı' sayılır.")]
        [Min(0f)] [SerializeField] private float _attributionWindowSeconds = 4f;

        public float DebrisLifetimeSeconds => _debrisLifetimeSeconds;

        public float DebrisShrinkSeconds => _debrisShrinkSeconds;

        public int MaxDebrisPieces => _maxDebrisPieces;

        public float DebrisScatterSpeed => _debrisScatterSpeed;

        public float MaxReportedImpactSpeed => _maxReportedImpactSpeed;

        public float MaxReportDistance => _maxReportDistance;

        public int MaxReportsPerWindow => _maxReportsPerWindow;

        public float ReportWindowSeconds => _reportWindowSeconds;

        public float AttributionWindowSeconds => _attributionWindowSeconds;
    }
}
