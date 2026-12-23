using System;
using System.Collections.Generic;

namespace MrWashee.UI
{
    /// <summary>Tek ipucu: tuş kutucuğu + ne yaptığı.</summary>
    public readonly struct HudHint
    {
        public HudHint(string key, string text)
        {
            Key = key;
            Text = text;
        }

        public string Key { get; }

        public string Text { get; }
    }

    /// <summary>Yerel oyuncunun o anda yapabileceği iş.</summary>
    public enum HudSituation
    {
        None = 0,

        /// <summary>Etkileşimli bir şeye bakıyor.</summary>
        Interact = 1,

        /// <summary>Tutulabilir bir şeye bakıyor.</summary>
        Grab = 2,

        /// <summary>Elinde eşya var: bırak ya da fırlat.</summary>
        Holding = 3,

        /// <summary>Elinde vurulacak eşya var: bırak ya da vur.</summary>
        HoldingMelee = 4
    }

    /// <summary>
    /// Nişangâhın altındaki ipucu (docs/21). Düz C#: neyin yazılacağına karar verir, çizimi <see cref="HudView"/> yapar.
    /// </summary>
    public sealed class HudPrompt
    {
        public const string GrabKey = "player.prompt.grab";
        public const string DropKey = "player.prompt.drop";
        public const string ThrowKey = "player.prompt.throw";
        public const string SwingKey = "player.prompt.swing";

        private const char Separator = '\u00B7';
        private readonly List<HudHint> _hints = new List<HudHint>(2);

        /// <summary>İpucunun üstündeki açıklama; yoksa boş.</summary>
        public string Note { get; private set; } = string.Empty;

        public IReadOnlyList<HudHint> Hints => _hints;

        /// <summary>
        /// Oyunun tuş önceliğiyle aynı sıra: eldeki eşya, sonra tutma, sonra etkileşim (PlayerGrabber E'yi önce kullanır).
        /// </summary>
        public static HudSituation Situation(bool holding, bool holdingMelee, bool canGrab, bool focused)
        {
            if (holding)
            {
                return holdingMelee ? HudSituation.HoldingMelee : HudSituation.Holding;
            }

            return canGrab ? HudSituation.Grab : focused ? HudSituation.Interact : HudSituation.None;
        }

        public void Fill(HudSituation situation, string promptKey, string interactLabel, string punchLabel, Func<string, string> text)
        {
            Note = string.Empty;
            _hints.Clear();
            switch (situation)
            {
                case HudSituation.Interact:
                    Split(text(promptKey), out var note, out var action);
                    Note = note;
                    _hints.Add(new HudHint(interactLabel, action));
                    break;
                case HudSituation.Grab:
                    _hints.Add(new HudHint(interactLabel, text(GrabKey)));
                    break;
                case HudSituation.Holding:
                case HudSituation.HoldingMelee:
                    _hints.Add(new HudHint(interactLabel, text(DropKey)));
                    _hints.Add(new HudHint(punchLabel, text(situation == HudSituation.HoldingMelee ? SwingKey : ThrowKey)));
                    break;
            }
        }

        /// <summary>
        /// Tablodaki metni ayırır: son satır yapılacak iş, öncekiler açıklama. Metnin başındaki "E · " atılır;
        /// tuş adı kutucukta, action'dan yazılır.
        /// </summary>
        public static void Split(string raw, out string note, out string action)
        {
            raw = (raw ?? string.Empty).Trim();
            var line = raw.LastIndexOf('\n');
            note = line < 0 ? string.Empty : raw.Substring(0, line).Trim();
            action = raw.Substring(line + 1).Trim();
            var dot = action.IndexOf(Separator);
            if (dot > 0 && action.Substring(0, dot).Trim().Length == 1)
            {
                action = action.Substring(dot + 1).Trim();
            }
        }
    }
}
