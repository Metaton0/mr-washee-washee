using System;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Masada oynayanın hareketleri (#159): bir <see cref="SeatMoment"/>'i üst gövde duruşuna çevirir. Ölçüler masa üstüne
    /// (<c>top</c>) ve başa (<c>head</c>) göredir; kişi x sağ, z masaya bakar.
    /// </summary>
    [Serializable]
    public sealed class SeatMoves
    {
        [Tooltip("Boşta sağ/sol el (y masa üstünden).")]
        [SerializeField] private HandPose _rest = new HandPose(new Vector3(0.16f, 0.035f, 0.31f), new Vector3(-0.45f, -0.12f, 0.9f), Vector3.down, 0.22f);

        [Tooltip("Kartları tutan sol el (y masa üstünden).")]
        [SerializeField] private HandPose _hold = new HandPose(new Vector3(-0.1f, 0.1f, 0.27f), new Vector3(0.35f, 0.75f, 0.45f), new Vector3(0.55f, 0.1f, -0.8f), 0.55f);

        [Tooltip("Çenede düşünen sağ el (başa göre).")]
        [SerializeField] private HandPose _chin = new HandPose(new Vector3(0.07f, -0.17f, 0.17f), new Vector3(-0.35f, 0.75f, -0.35f), new Vector3(-0.3f, -0.1f, -0.9f), 0.7f);

        [Tooltip("Çip yığınına uzanan ve ortaya süren sağ el (y masa üstünden).")]
        [SerializeField] private HandPose _pick = new HandPose(new Vector3(0.16f, 0.07f, 0.36f), new Vector3(-0.1f, -0.45f, 0.85f), new Vector3(0f, -0.85f, -0.45f), 0.55f);

        [SerializeField] private HandPose _push = new HandPose(new Vector3(0.05f, 0.06f, 0.5f), new Vector3(0f, -0.2f, 0.95f), Vector3.down, 0.1f);

        [Tooltip("Havada yumruk (başa göre).")]
        [SerializeField] private HandPose _cheer = new HandPose(new Vector3(0.24f, 0.16f, 0.1f), new Vector3(-0.1f, 1f, 0.05f), new Vector3(-1f, 0f, -0.35f), 1f);

        [Tooltip("Alna vuran el (başa göre).")]
        [SerializeField] private HandPose _face = new HandPose(new Vector3(0.13f, 0.02f, 0.2f), new Vector3(-0.6f, 0.75f, -0.2f), new Vector3(-0.25f, 0f, -0.95f), 0.1f);

        [Tooltip("Omuz silken el (y masa üstünden).")]
        [SerializeField] private HandPose _shrug = new HandPose(new Vector3(0.3f, 0.17f, 0.22f), new Vector3(0.75f, 0.1f, 0.6f), new Vector3(-0.2f, 1f, 0f), 0.15f);

        [Tooltip("Bardağı kavrayan sağ el (bardağın tabanına göre) ve ağza götüren el (başa göre).")]
        [SerializeField] private HandPose _sipGrab = new HandPose(new Vector3(0.09f, 0.06f, -0.06f), new Vector3(-0.35f, 0.05f, 0.93f), new Vector3(-0.95f, 0f, -0.3f), 0.55f);
        [SerializeField] private HandPose _sipMouth = new HandPose(new Vector3(0.1f, -0.035f, 0.14f), new Vector3(-0.5f, 0.2f, 0.84f), new Vector3(-0.85f, 0.1f, -0.5f), 0.55f);

        [Tooltip("İçerken başın geriye yatması ve gövdenin eğimi (derece).")]
        [SerializeField] private float _sipNod = -12f;
        [SerializeField] private float _sipLean = 3f;

        [Tooltip("Gövdenin eğilmesi (derece): boşta, düşünürken, sevinirken, üzülürken.")]
        [SerializeField] private float _restLean = 9f;
        [SerializeField] private float _thinkLean = 13f;
        [SerializeField] private float _winLean = -7f;
        [SerializeField] private float _loseLean = 17f;

        [Tooltip("Karta bakarken başın eğilmesi (derece).")]
        [SerializeField] private float _cardNod = 5f;

        [Tooltip("Yumruk sallama yüksekliği (m) ve hareket boyunca kaç kez.")]
        [SerializeField] private float _pumpHeight = 0.09f;
        [SerializeField] private float _pumps = 4f;

        /// <summary>Düşünme çeşidi sayısı: çenede el, masaya parmak vurma.</summary>
        public const int ThinkVariants = 2;

        /// <summary>Üzülme çeşidi sayısı: alna vurma, masaya yumruk, omuz silkme.</summary>
        public const int LoseVariants = 3;

        /// <param name="holds">Kartları elinde tutabilir mi (yemek yiyen tutmaz).</param>
        public SeatActing Pose(SeatMoment moment, float top, Vector3 head, bool holds)
        {
            var t = Mathf.Clamp01(moment.Progress);
            var rest = OnTable(_rest, top);
            var hold = holds ? OnTable(_hold, top) : rest.Mirrored();
            var pose = new SeatActing { Left = rest.Mirrored(), Right = rest, Lean = _restLean };
            switch (moment.Act)
            {
                case SeatAct.Deal:
                    pose.Left = t > 0.6f ? hold : pose.Left;
                    pose.Nod = t > 0.6f ? _cardNod : 0f;
                    break;
                case SeatAct.Watch:
                    pose.Left = moment.HasCards ? hold : pose.Left;
                    break;
                case SeatAct.Think:
                    pose.Left = hold;
                    pose.Lean = _thinkLean;
                    pose.Nod = _cardNod;
                    if (moment.Variant % ThinkVariants == 0)
                    {
                        pose.Right = AtHead(_chin, head);
                        pose.Turn = 7f;
                    }
                    else
                    {
                        // Parmaklar masada tıkırdar.
                        pose.Right.Curl = 0.25f + 0.2f * Mathf.Sin(t * Mathf.PI * 14f);
                    }

                    break;
                case SeatAct.Bet:
                    pose.Left = hold;
                    pose.Right = t < 0.3f ? OnTable(_pick, top) : t < 0.75f ? OnTable(_push, top) : rest;
                    pose.Lean = t < 0.75f ? _thinkLean + 3f : _restLean;
                    break;
                case SeatAct.Reveal:
                    pose.Left = t < 0.6f ? OnTable(_push, top).Mirrored() : pose.Left;
                    break;
                case SeatAct.Win:
                    Win(ref pose, t, top, head);
                    break;
                case SeatAct.Lose:
                    Lose(ref pose, moment.Variant % LoseVariants, t, top, head);
                    break;
            }

            return pose;
        }

        private void Win(ref SeatActing pose, float t, float top, Vector3 head)
        {
            const float cheerShare = 0.55f;
            if (t < cheerShare)
            {
                var up = AtHead(_cheer, head).Moved(Vector3.up * (Mathf.Abs(Mathf.Sin(t / cheerShare * Mathf.PI * _pumps)) * _pumpHeight));
                pose.Right = up;
                pose.Left = up.Mirrored();
                pose.Lean = _winLean;
                pose.Nod = -10f;
                return;
            }

            // Çipleri kendine çeker: uzanır, sonra toplar.
            var reach = OnTable(_push, top);
            reach.Wrist.x = 0.12f;
            pose.Right = t < 0.75f ? reach : pose.Right;
            pose.Left = t < 0.75f ? reach.Mirrored() : pose.Left;
            pose.Lean = t < 0.75f ? _loseLean : _restLean;
        }

        private void Lose(ref SeatActing pose, int variant, float t, float top, Vector3 head)
        {
            if (t > 0.8f)
            {
                return;
            }

            switch (variant)
            {
                case 0:
                    pose.Right = AtHead(_face, head);
                    pose.Lean = _loseLean;
                    pose.Nod = 14f;
                    pose.Turn = Mathf.Sin(t * Mathf.PI * 6f) * 8f;
                    break;
                case 1:
                    var fist = pose.Right;
                    fist.Curl = 1f;
                    fist.Wrist.y += t < 0.15f || (t > 0.3f && t < 0.42f) ? 0.16f : 0.02f;
                    pose.Right = fist;
                    pose.Left = fist.Mirrored();
                    pose.Lean = _loseLean;
                    pose.Nod = 6f;
                    break;
                default:
                    pose.Right = OnTable(_shrug, top);
                    pose.Left = pose.Right.Mirrored();
                    pose.Lean = 2f;
                    pose.Turn = Mathf.Sin(t * Mathf.PI * 5f) * 12f;
                    break;
            }
        }

        /// <summary>
        /// Yudum: sağ el bardağa uzanır, ağza götürür, içer, bırakıp önceki hareketine döner. <paramref name="phase"/> 0-1;
        /// içme bölümü <see cref="SeatSips.DrinkStart"/>-<see cref="SeatSips.DrinkEnd"/>.
        /// </summary>
        public SeatActing Sip(SeatActing pose, float phase, Vector3 glass, Vector3 head)
        {
            const float reachEnd = 0.2f, lowerEnd = 0.88f;
            var grab = _sipGrab.Moved(glass);
            var mouth = AtHead(_sipMouth, head);
            pose.Right = phase < reachEnd ? HandPose.Lerp(pose.Right, grab, Smooth(phase, 0f, reachEnd))
                : phase < SeatSips.DrinkEnd ? HandPose.Lerp(grab, mouth, Smooth(phase, reachEnd, SeatSips.DrinkStart))
                : phase < lowerEnd ? HandPose.Lerp(mouth, grab, Smooth(phase, SeatSips.DrinkEnd, lowerEnd))
                : HandPose.Lerp(grab, pose.Right, Smooth(phase, lowerEnd, 1f));
            var drink = Drinking(phase);
            pose.Nod = Mathf.Lerp(pose.Nod, _sipNod, drink);
            pose.Lean = Mathf.Lerp(pose.Lean, _sipLean, drink);
            pose.Turn *= 1f - drink;
            return pose;
        }

        /// <summary>İçme ağırlığı (0-1): bardak bu kadar ağza yatar.</summary>
        public static float Drinking(float phase) =>
            Smooth(phase, SeatSips.DrinkStart - 0.06f, SeatSips.DrinkStart + 0.06f) * (1f - Smooth(phase, SeatSips.DrinkEnd - 0.05f, SeatSips.DrinkEnd + 0.05f));

        /// <summary>Bardak elde mi (0 masada, 1 elde).</summary>
        public static float Gripped(float phase) => Smooth(phase, 0.17f, 0.23f) * (1f - Smooth(phase, 0.85f, 0.9f));

        private static float Smooth(float value, float from, float to) => Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(from, to, value));

        private static HandPose OnTable(HandPose pose, float top) => pose.Moved(Vector3.up * top);

        private static HandPose AtHead(HandPose pose, Vector3 head) => pose.Moved(head);
    }
}
