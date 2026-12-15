using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>Bir tick'lik hareket girdisi. Ağda giden veriyle aynı alanlar.</summary>
    public readonly struct MotorInput
    {
        public MotorInput(Vector2 move, bool run, bool crouch, bool jump, float yaw)
        {
            Move = move;
            Run = run;
            Crouch = crouch;
            Jump = jump;
            Yaw = yaw;
        }

        /// <summary>x = sağ/sol, y = ileri/geri; uzunluğu 1'e kırpılır.</summary>
        public Vector2 Move { get; }
        public bool Run { get; }
        public bool Crouch { get; }
        /// <summary>Bu tick'te zıpla tuşuna basıldı (tek seferlik).</summary>
        public bool Jump { get; }
        /// <summary>Bakılan yatay yön (derece).</summary>
        public float Yaw { get; }
    }
}
