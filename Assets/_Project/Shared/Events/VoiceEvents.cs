namespace MrWashee.Shared
{
    /// <summary>
    /// Bir oyuncu konuşmaya başladı ya da sustu (bu makinede duyulana göre; oyun durumu değildir). "Konuşuyor"
    /// göstergesi (UI) bunu dinler. Yayıncı: <c>Voice</c>, her makinede yerel.
    /// </summary>
    public readonly struct VoiceSpeakingChanged : IGameEvent
    {
        public PlayerId Player { get; }
        public bool IsSpeaking { get; }

        /// <summary>Konuşan bu makinedeki oyuncu mu (kendi sesim)?</summary>
        public bool IsLocal { get; }

        public VoiceSpeakingChanged(PlayerId player, bool isSpeaking, bool isLocal)
        {
            Player = player;
            IsSpeaking = isSpeaking;
            IsLocal = isLocal;
        }
    }
}
