using System;

namespace MrWashee.Shared
{
    /// <summary>Oyuncunun kişisel ayarları (docs/21).</summary>
    public struct GameSettingsValues
    {
        /// <summary>Fare hassasiyeti çarpanı (1 = <c>PlayerConfig</c>'teki değer).</summary>
        public float LookScale;

        /// <summary>Oyuncu kamerasının görüş açısı; 0 ise kameranın kendi değeri kalır.</summary>
        public float FieldOfView;

        /// <summary>Konuşma balonu yazısının boyu (1 = tasarım boyu).</summary>
        public float SubtitleScale;

        /// <summary>Kamera sarsıntısının gücü (0 = yok, 1 = tam).</summary>
        public float ShakeScale;

        /// <summary>Bas-konuş açık mı? Kapalıysa açık mikrofon (docs/15).</summary>
        public bool PushToTalk;

        public static GameSettingsValues Default => new GameSettingsValues { LookScale = 1f, SubtitleScale = 1f, ShakeScale = 1f };
    }

    /// <summary>
    /// Bu makinedeki oyuncunun ayarları. Ayar ekranı yazar; <c>Player</c>, <c>Voice</c>, <c>Combat</c> ve
    /// <c>Characters</c> okur. Yalnızca görünüm ve girdiyi etkiler; oyun durumuna dokunmaz.
    /// </summary>
    public static class GameSettings
    {
        /// <summary>Bir ayar değişti; dinleyen kendi değerini yeniden okur.</summary>
        public static event Action Changed;

        public static GameSettingsValues Current { get; private set; } = GameSettingsValues.Default;

        public static void Apply(GameSettingsValues values)
        {
            Current = values;
            Changed?.Invoke();
        }
    }
}
