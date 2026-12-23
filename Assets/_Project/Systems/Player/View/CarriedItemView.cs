using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Player
{
    /// <summary>
    /// Karakterin kolları tutulan eşyada (#186): öteki oyuncular taşıyanı elleri boş yana sarkık değil, sandalyenin yanlarında,
    /// sopanın sapında görür. Kendi gölgen de öyle. Yalnızca görünüş; eşyanın yerini <see cref="PlayerGrabber"/> ve ağ taşır.
    /// </summary>
    [DefaultExecutionOrder(-10)] // Eller CharacterView.LateUpdate'te yerleşir.
    public sealed class CarriedItemView : MonoBehaviour
    {
        [SerializeField] private PlayerMovement _movement;
        [SerializeField] private CharacterView _character;

        [Tooltip("Parmakların kapanması: sapta, yanlarda, yakada (0 açık, 1 yumruk).")]
        [SerializeField, Range(0f, 1f)] private float _handleCurl = 1f;
        [SerializeField, Range(0f, 1f)] private float _sideCurl = 0.25f;
        [SerializeField, Range(0f, 1f)] private float _collarCurl = 0.9f;

        private void LateUpdate()
        {
            _character.SetCrouching(_movement.IsCrouched);
            var held = GrabbableBody.HeldBy(_movement.OwnerId);
            if (held == null)
            {
                _character.ClearHandling();
                return;
            }

            var pose = new SeatActing();
            var left = TryHand(held, false, out pose.Left);
            var right = TryHand(held, true, out pose.Right);
            _character.SetHandling(pose, left, right);
        }

        private bool TryHand(GrabbableBody held, bool right, out HandPose hand)
        {
            hand = default;
            var shape = held.Shape;
            if (!HoldRules.TryGetGrip(shape, right, _movement.Config.Hold, out var grip) || !_character.TryGetShoulder(!right, out var shoulder))
            {
                return false;
            }

            var root = _character.transform;
            var world = grip.At(held.ShownPose);
            var curl = shape.Style == HoldStyle.OneHand ? _handleCurl : shape.Style == HoldStyle.Collar ? _collarCurl : _sideCurl;
            hand = CarryPoses.Grip(root.InverseTransformPoint(world.Point), root.InverseTransformDirection(world.Thumb), right, shoulder, curl);
            return true;
        }

#if UNITY_EDITOR
        /// <summary>Kurulum scripti bağlar (Kurulum/Eller).</summary>
        public void EditorSetup(PlayerMovement movement, CharacterView character)
        {
            _movement = movement;
            _character = character;
        }
#endif
    }
}
