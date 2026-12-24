using System;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Kişinin ayakta dururken arada yaptığı küçük hareket (#191).</summary>
    public enum Habit
    {
        None = 0,

        /// <summary>Kravatını düzeltir.</summary>
        Tie = 1,

        /// <summary>Çantasının askısını tutar.</summary>
        Strap = 2,

        /// <summary>Önlüğünü iki eliyle düzeltir.</summary>
        Apron = 3,

        /// <summary>Gözlüğünü tek parmakla iter.</summary>
        Glasses = 4,

        /// <summary>Omzunun üstünden iki yana bakar.</summary>
        LookAround = 5,

        /// <summary>Avucunu açarak kısa bir işaret yapar.</summary>
        Palm = 6,

        /// <summary>Başını kaldırıp bir an durur.</summary>
        RaiseHead = 7,

        /// <summary>Karnını sıvazlar.</summary>
        Belly = 8
    }

    /// <summary>Bir görünüşün duruşu ve alışkanlığı; sayılar CharacterSet'te.</summary>
    [Serializable]
    public struct Manner
    {
        [Tooltip("Gövdenin sürekli eğimi (derece, + öne) ve başın buna karşı kalkması.")]
        public float Lean;
        public float HeadUp;

        [Tooltip("Ağırlık değiştirirken kalçanın yana kayması (m).")]
        [Min(0f)] public float Sway;

        public Habit Habit;

        [Tooltip("Hareketin süresi ve iki hareketin arası (sn).")]
        [Min(0.2f)] public float HabitSeconds;
        [Min(1f)] public float HabitEvery;

        [Tooltip("Yürürken de sürer (çanta askısı).")]
        public bool HabitWalking;

        [Tooltip("Gövdenin önündeki pay (m): göbekli ya da kalın giyinenin eli gövdesine girmez.")]
        [Min(0f)] public float Depth;
    }

    /// <summary>Herkeste ortak yaşam sayıları.</summary>
    [Serializable]
    public struct LifeTimes
    {
        [Tooltip("İki göz kırpma arası en az / en çok ve kırpma süresi (sn).")]
        public Vector2 BlinkEvery;
        [Min(0.02f)] public float Blink;

        [Tooltip("Gözlerin bir noktada kalma süresi (sn, en az / en çok) ve kayması (derece: yana, yukarı).")]
        public Vector2 GlanceEvery;
        public Vector2 GlanceDegrees;

        [Tooltip("Boş dururken başın yeni yöne dönme aralığı (sn) ve en çok dönmesi (derece: yana, yukarı).")]
        public Vector2 LookEvery;
        public Vector2 LookDegrees;

        [Tooltip("Ağırlığın öbür bacağa geçme aralığı (sn).")]
        public Vector2 ShiftEvery;

        public static LifeTimes Default => new LifeTimes
        {
            BlinkEvery = new Vector2(2.2f, 5.5f), Blink = 0.17f, GlanceEvery = new Vector2(0.7f, 2.4f), GlanceDegrees = new Vector2(9f, 4f),
            LookEvery = new Vector2(2.5f, 6f), LookDegrees = new Vector2(24f, 6f), ShiftEvery = new Vector2(3f, 7f)
        };
    }

    /// <summary>
    /// Bir kişinin yaşam ritmi (düz C#, yalnızca görünüş): göz kırpma, bakışın gezinmesi, ağırlık değiştirme ve alışkanlığın
    /// zamanı. Aynı tohum aynı ritmi verir; herkes farklı tohumla başladığı için kimse aynı anda kırpmaz.
    /// </summary>
    public sealed class LifeRhythm
    {
        private readonly System.Random _random;
        private readonly LifeTimes _times;
        private float _blinkIn;
        private float _glanceIn;
        private float _lookIn;
        private float _shiftIn;
        private float _habitIn;
        private float _habitTime = -1f;
        private float _shiftTo;
        private bool _wasStill = true;

        public LifeRhythm(LifeTimes times, int seed)
        {
            _times = times;
            _random = new System.Random(seed);
            _blinkIn = Between(times.BlinkEvery) * (float)_random.NextDouble();
            _shiftTo = _random.NextDouble() < 0.5 ? -1f : 1f;
            _shiftIn = Between(times.ShiftEvery);
            _lookIn = Between(times.LookEvery);
        }

        /// <summary>Göz kapağı: 0 açık, 1 kapalı.</summary>
        public float Lids { get; private set; }

        /// <summary>Gözlerin kayması (derece: yana, aşağı).</summary>
        public Vector2 Glance { get; private set; }

        /// <summary>Boş bakışta başın yönü (derece: yana, aşağı); yumuşatılmamış hedef.</summary>
        public Vector2 Look { get; private set; }

        /// <summary>Ağırlık: -1 sol bacak, 1 sağ bacak.</summary>
        public float Weight { get; private set; }

        /// <summary>Alışkanlığın ağırlığı ve ilerlemesi (0-1).</summary>
        public float HabitWeight { get; private set; }

        public float HabitPhase { get; private set; }

        /// <param name="still">Ayakta, boş ve duruyor.</param>
        /// <param name="free">Elleri boş: alışkanlık başlayabilir; değilse sürüyorsa bırakır.</param>
        public void Tick(float dt, Manner manner, bool still, bool free)
        {
            _blinkIn -= dt;
            if (_blinkIn <= -_times.Blink)
            {
                _blinkIn = Between(_times.BlinkEvery);
            }

            Lids = _blinkIn < 0f ? Mathf.Sin(Mathf.Clamp01(-_blinkIn / _times.Blink) * Mathf.PI) : 0f;
            Lids = Mathf.Clamp01(Lids * 1.35f);

            _glanceIn -= dt;
            if (_glanceIn <= 0f)
            {
                _glanceIn = Between(_times.GlanceEvery);
                Glance = Spread(_times.GlanceDegrees);
            }

            _lookIn -= dt;
            if (_lookIn <= 0f)
            {
                _lookIn = Between(_times.LookEvery);
                // Çoğunlukla önüne döner: baş boş yere gezinmez.
                Look = _random.NextDouble() < 0.4 ? Vector2.zero : Spread(_times.LookDegrees);
            }

            if (still && !_wasStill)
            {
                _shiftIn = 0.35f; // Durunca ağırlığını bir bacağa verir.
                _habitIn = Mathf.Min(_habitIn, 0.5f);
            }

            _wasStill = still;
            _shiftIn -= dt;
            if (_shiftIn <= 0f)
            {
                _shiftIn = Between(_times.ShiftEvery);
                _shiftTo = -_shiftTo;
            }

            Weight = Mathf.Lerp(Weight, still ? _shiftTo : 0f, LimbMath.Ease(2.2f, dt));
            TickHabit(dt, manner, still, free);
        }

        private void TickHabit(float dt, Manner manner, bool still, bool free)
        {
            const float ease = 3.2f;
            var allowed = manner.Habit != Habit.None && free && (still || manner.HabitWalking);
            if (allowed && _habitTime < 0f)
            {
                _habitIn -= dt;
                if (_habitIn <= 0f)
                {
                    _habitTime = 0f;
                }
            }

            var running = _habitTime >= 0f && allowed;
            if (_habitTime >= 0f)
            {
                _habitTime += dt;
                HabitPhase = Mathf.Clamp01(_habitTime / manner.HabitSeconds);
                if (!allowed || (HabitPhase >= 1f && !(manner.HabitWalking && !still)))
                {
                    _habitTime = -1f;
                    _habitIn = manner.HabitEvery * (0.7f + 0.6f * (float)_random.NextDouble());
                    running = false;
                }
            }

            HabitWeight = Mathf.MoveTowards(HabitWeight, running && HabitPhase < 0.86f || running && manner.HabitWalking ? 1f : 0f, dt * ease);
        }

        private float Between(Vector2 range) => Mathf.Lerp(range.x, range.y, (float)_random.NextDouble());

        private Vector2 Spread(Vector2 degrees) =>
            new Vector2(((float)_random.NextDouble() * 2f - 1f) * degrees.x, ((float)_random.NextDouble() * 2f - 1f) * degrees.y);
    }

    /// <summary>Alışkanlıkların el ve baş duruşları (düz C#). Yerler dudağa ve omza göredir; boya uyar.</summary>
    public static class HabitPoses
    {
        /// <param name="mouth">Dudaklar, <paramref name="shoulder"/> sağ omuz (kişiye göre).</param>
        /// <param name="depth">Gövdenin önündeki ek pay (m).</param>
        public static SeatActing Pose(Habit habit, float phase, Vector3 mouth, Vector3 shoulder, float depth, out bool left, out bool right)
        {
            left = right = false;
            var pose = default(SeatActing);
            var beat = Mathf.Sin(phase * Mathf.PI * 6f);
            switch (habit)
            {
                case Habit.Tie:
                    // Parmaklar düğümde; düğüm sağa sola oynar, çene kalkar.
                    right = true;
                    pose.Right = Tip(mouth + new Vector3(0.012f + beat * 0.006f, -0.125f, -0.005f + depth), new Vector3(-0.62f, 0.72f, -0.3f), new Vector3(-0.35f, -0.25f, -0.9f), 0.45f);
                    pose.Nod = -7f;
                    pose.Turn = beat * 4f;
                    break;
                case Habit.Strap:
                    left = right = true;
                    pose.Right = new HandPose(new Vector3(shoulder.x * 0.72f, shoulder.y - 0.2f, shoulder.z + 0.15f + depth), new Vector3(-0.25f, 0.9f, -0.1f), new Vector3(-0.35f, -0.1f, -0.92f), 0.95f);
                    pose.Left = pose.Right.Mirrored();
                    break;
                case Habit.Apron:
                    left = right = true;
                    pose.Right = Slide(shoulder, depth, Mathf.Repeat(phase * 2f, 1f), 0.34f, 0.58f);
                    pose.Left = pose.Right.Mirrored();
                    pose.Lean = 6f;
                    pose.Nod = 12f;
                    break;
                case Habit.Belly:
                    left = right = true;
                    pose.Right = Slide(shoulder, depth, 0.5f + 0.5f * beat, 0.3f, 0.4f);
                    pose.Left = pose.Right.Mirrored();
                    pose.Lean = -3f;
                    break;
                case Habit.Glasses:
                    right = true;
                    var push = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.45f, phase));
                    pose.Right = Tip(mouth + new Vector3(0.004f, 0.062f + push * 0.008f, 0.034f - push * 0.006f), new Vector3(-0.5f, 0.8f, -0.32f), new Vector3(-0.45f, 0.05f, -0.9f), 0.12f);
                    pose.Nod = 5f - push * 6f;
                    break;
                case Habit.LookAround:
                    pose.Turn = Mathf.Sin(phase * Mathf.PI * 2f) * 48f;
                    pose.Nod = 3f;
                    break;
                case Habit.Palm:
                    right = true;
                    var open = Mathf.Sin(Mathf.Clamp01(phase) * Mathf.PI);
                    pose.Right = new HandPose(new Vector3(shoulder.x + 0.05f + open * 0.05f, shoulder.y - 0.32f + open * 0.05f, shoulder.z + 0.24f + open * 0.06f), new Vector3(0.25f, 0.12f, 0.95f), new Vector3(-0.2f, 0.95f, -0.05f), 0.12f);
                    pose.Nod = 3f;
                    break;
                case Habit.RaiseHead:
                    pose.Nod = -13f;
                    pose.Lean = -4f;
                    break;
            }

            return pose;
        }

        /// <summary>Parmak ucu noktada olan el.</summary>
        private static HandPose Tip(Vector3 tip, Vector3 fingers, Vector3 palm, float curl)
        {
            fingers = fingers.normalized;
            return new HandPose(tip - fingers * Mathf.Lerp(CarryPoses.Fingertips, CarryPoses.Knuckles + 0.02f, curl), fingers, palm, curl);
        }

        /// <summary>Avuç gövdenin önünde aşağı kayar.</summary>
        private static HandPose Slide(Vector3 shoulder, float depth, float t, float from, float to)
        {
            var y = shoulder.y - Mathf.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            return new HandPose(new Vector3(0.17f, y + 0.02f, shoulder.z + 0.12f + depth), new Vector3(-0.7f, -0.6f, 0.15f), new Vector3(0.05f, 0f, -1f), 0.08f);
        }
    }
}
