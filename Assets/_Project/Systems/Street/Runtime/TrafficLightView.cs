using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>Trafik ışığının üç gözü: yanan parlar, ötekiler sönük kalır.</summary>
    public sealed class TrafficLightView : MonoBehaviour
    {
        [Tooltip("Hangi yolun ışığı: main ya da side.")]
        [SerializeField] private string _signal = SignalPlan.Main;
        [SerializeField] private GlowSlot _red;
        [SerializeField] private GlowSlot _amber;
        [SerializeField] private GlowSlot _green;
        [ColorUsage(false, true)][SerializeField] private Color _redGlow = Color.red;
        [ColorUsage(false, true)][SerializeField] private Color _amberGlow = Color.yellow;
        [ColorUsage(false, true)][SerializeField] private Color _greenGlow = Color.green;

        private SignalColor? _shown;

        /// <summary>Kurulum scripti bağlar; parlaklıklar malzemelerden gelir.</summary>
        public void Configure(string signal, GlowSlot red, GlowSlot amber, GlowSlot green, Color redGlow, Color amberGlow, Color greenGlow)
        {
            _signal = signal;
            _red = red;
            _amber = amber;
            _green = green;
            _redGlow = redGlow;
            _amberGlow = amberGlow;
            _greenGlow = greenGlow;
        }

        public void Show(SignalPlan plan, float off)
        {
            var color = plan.Color(_signal);
            if (_shown == color)
            {
                return;
            }

            _shown = color;
            _red.Set(_redGlow * (color == SignalColor.Red ? 1f : off));
            _amber.Set(_amberGlow * (color == SignalColor.Amber ? 1f : off));
            _green.Set(_greenGlow * (color == SignalColor.Green ? 1f : off));
        }
    }
}
