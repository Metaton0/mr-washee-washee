using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Shared
{
    /// <summary>
    /// Bir NPC'nin etrafında kısa süre kendiliğinden beliren tek seçenek (docs/21, öneri; ör. "Yakala!"). Yalnızca görünüştür ve
    /// bu makinede yaşar: basılan E her zamanki <see cref="IInteractable"/> yolundan gider, sonucu host belirler.
    /// </summary>
    public sealed class NpcMoment
    {
        private readonly Func<string> _textKey;
        private readonly Func<bool> _canPress;
        private float _seconds;
        private float _endsAt;

        /// <param name="npc">Kimin etrafında.</param>
        /// <param name="textKey">Şu an yazacak metin (<c>UI</c> tablosu); null ise bu oyuncuya gösterilmez.</param>
        /// <param name="canPress">Oyuncu bu kişiye bakıp E'ye basarsa iş olur mu (ör. elinde içki var mı)?</param>
        public NpcMoment(Transform npc, Func<string> textKey, Func<bool> canPress = null)
        {
            Npc = npc;
            _textKey = textKey ?? throw new ArgumentNullException(nameof(textKey));
            _canPress = canPress;
        }

        public Transform Npc { get; }

        /// <summary>Gösterilecek metin; süre bittiyse ya da bu oyuncuyu ilgilendirmiyorsa null.</summary>
        public string TextKey(float now) => IsRunning(now) ? _textKey() : null;

        public bool CanPress => _canPress == null || _canPress();

        public bool IsRunning(float now) => now < _endsAt;

        /// <summary>Kalan sürenin oranı (1 → 0).</summary>
        public float Left(float now) => _seconds > 0f ? Math.Max(0f, Math.Min(1f, (_endsAt - now) / _seconds)) : 0f;

        /// <summary>Başlatır ya da süreyi yeniler.</summary>
        public void Start(float seconds, float now)
        {
            _seconds = Math.Max(0f, seconds);
            _endsAt = now + _seconds;
        }

        public void Stop() => _endsAt = 0f;
    }

    /// <summary>Bu makinedeki <see cref="NpcMoment"/>'ler: sahibi olan sistem ekler, arayüz çizer.</summary>
    public static class NpcMoments
    {
        private static readonly List<NpcMoment> Items = new List<NpcMoment>();

        public static IReadOnlyList<NpcMoment> All => Items;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset() => Items.Clear();

        public static void Add(NpcMoment moment)
        {
            if (moment != null && !Items.Contains(moment))
            {
                Items.Add(moment);
            }
        }

        public static void Remove(NpcMoment moment) => Items.Remove(moment);
    }
}
