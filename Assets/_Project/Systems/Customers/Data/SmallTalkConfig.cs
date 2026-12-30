using System;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>Müşteriyle konuşmanın sayıları ve cümleleri (#191, öneri). Cümleler <c>Customers</c> tablosundan.</summary>
    [CreateAssetMenu(menuName = "MrWashee/Customers/Small Talk Config", fileName = "SmallTalkConfig")]
    public sealed class SmallTalkConfig : ScriptableObject
    {
        [Tooltip("İlk konuşmada müşterinin keyfine eklenen (kişi başına bir kez).")]
        [SerializeField, Range(0f, 30f)] private float _moodGain = 8f;

        [Tooltip("Keyfi bunun altında olan müşteri söylenir.")]
        [SerializeField, Range(0f, 100f)] private float _upsetBelow = 30f;

        [Tooltip("Cümlenin ekranda kalma süresi (sn).")]
        [SerializeField, Min(0.5f)] private float _lineSeconds = 4f;

        [SerializeField] private string[] _waiting = Array.Empty<string>();
        [SerializeField] private string[] _impatient = Array.Empty<string>();
        [SerializeField] private string[] _walking = Array.Empty<string>();
        [SerializeField] private string[] _atMachine = Array.Empty<string>();
        [SerializeField] private string[] _leavingHappy = Array.Empty<string>();
        [SerializeField] private string[] _leavingUpset = Array.Empty<string>();
        [SerializeField] private string[] _atBar = Array.Empty<string>();

        public float MoodGain => _moodGain;

        public float UpsetBelow => _upsetBelow;

        public float LineSeconds => _lineSeconds;

        public string[] LinesFor(TalkTopic topic) => topic switch
        {
            TalkTopic.Waiting => _waiting,
            TalkTopic.Impatient => _impatient,
            TalkTopic.Walking => _walking,
            TalkTopic.AtMachine => _atMachine,
            TalkTopic.LeavingHappy => _leavingHappy,
            TalkTopic.LeavingUpset => _leavingUpset,
            TalkTopic.AtBar => _atBar,
            _ => Array.Empty<string>()
        };
    }
}
