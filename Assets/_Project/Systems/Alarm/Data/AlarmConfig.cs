using UnityEngine;

namespace MrWashee.Alarm
{
    /// <summary>Alarmın ayarları (#164, öneri; docs/04 "Alarm"). Şüphe miktarları <c>SuspicionConfig</c>'te.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Alarm Config", fileName = "AlarmConfig")]
    public sealed class AlarmConfig : ScriptableObject
    {
        [Header("Süre")]
        [Tooltip("Zilden sonraki süre (sn), tam ekipte.")]
        [SerializeField, Min(1f)] private float _countdownSeconds = 15f;

        [Tooltip("Tam ekip kaç oyuncu; eksik her oyuncu için eklenen süre (sn). Tek kişi de yetişebilmeli.")]
        [SerializeField, Min(1)] private int _fullTeam = 3;
        [SerializeField, Min(0f)] private float _extraSecondsPerMissingPlayer = 6f;

        [Tooltip("Alarm bittikten sonra zilin yeniden çalışması (sn).")]
        [SerializeField, Min(0f)] private float _cooldownSeconds = 6f;

        [Header("Arkaya bakan polis")]
        [Tooltip("Tezgaha geldikten kaç saniye sonra ister.")]
        [SerializeField, Min(0f)] private float _askDelaySeconds = 2.5f;

        [Tooltip("Zil çalmazsa tezgahta kaç saniye bekleyip yürür.")]
        [SerializeField, Min(0f)] private float _patienceSeconds = 9f;

        [Tooltip("Her durakta kaç saniye bakar.")]
        [SerializeField, Min(0.1f)] private float _lookSeconds = 2f;

        [Header("Boşuna basılan zil")]
        [Tooltip("Masadaki her müşterinin kaybettiği mutluluk.")]
        [SerializeField, Min(0f)] private float _falseAlarmMoodLoss = 12f;

        [Header("Polisin cümleleri (Customers tablosu)")]
        [SerializeField] private string _askLine = "cop.inspect.ask";
        [SerializeField] private string[] _exposedLines = { "cop.inspect.exposed.1", "cop.inspect.exposed.2", "cop.inspect.exposed.3" };
        [SerializeField] private string[] _hiddenLines = { "cop.inspect.hidden.1", "cop.inspect.hidden.2", "cop.inspect.hidden.3" };
        [Tooltip("Kapalı dolaba bakınca (oda bulunmadı) ve zil çalmadığı için arkadaki müziği duyunca.")]
        [SerializeField] private string _shelfLine = "cop.inspect.shelf";
        [SerializeField] private string _heardLine = "cop.inspect.heard";
        [SerializeField] private string _cleanLine = "cop.inspect.clean";
        [SerializeField] private string _caughtLine = "cop.inspect.caught";

        [Header("Görünüş")]
        [Tooltip("Örtünün inişi ve kalkışı (sn).")]
        [SerializeField] private Vector2 _coverSeconds = new Vector2(0.55f, 0.8f);

        [Tooltip("Kırmızı ışığın yanıp sönmesi (tur/sn) ve en düşük parlaklık oranı.")]
        [SerializeField] private Vector2 _pulse = new Vector2(1.1f, 0.25f);

        [Tooltip("Müziğin kesilmesi ve geri gelmesi (sn).")]
        [SerializeField] private Vector2 _musicFade = new Vector2(0.25f, 2.5f);

        public string AskLine => _askLine;
        public string CleanLine => _cleanLine;
        public string ShelfLine => _shelfLine;
        public string HeardLine => _heardLine;
        public string CaughtLine => _caughtLine;
        public string ExposedLine(int i) => Pick(_exposedLines, i);
        public string HiddenLine(int i) => Pick(_hiddenLines, i);
        public Vector2 CoverSeconds => _coverSeconds;
        public Vector2 Pulse => _pulse;
        public Vector2 MusicFade => _musicFade;

        public AlarmRules CreateRules() => new AlarmRules(_countdownSeconds, _fullTeam, _extraSecondsPerMissingPlayer, _cooldownSeconds,
            _askDelaySeconds, _patienceSeconds, _lookSeconds, _falseAlarmMoodLoss);

        private static string Pick(string[] lines, int i) => lines == null || lines.Length == 0 ? string.Empty : lines[i % lines.Length];
    }
}
