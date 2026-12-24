using System;
using System.Linq;
using UnityEngine;

namespace MrWashee.DayCycle
{
    /// <summary>
    /// Rastgele olay havuzu (docs/30, öneri): hangi olay hangi günden sonra, ne sıklıkta. Yeni olay buraya bir satır ve onu dinleyen
    /// sistemde bir etki. Kurulum: <c>MrWashee/Kurulum/Rastgele olaylar</c>.
    /// </summary>
    [CreateAssetMenu(fileName = "RandomEventPool", menuName = "MrWashee/DayCycle/Random Event Pool")]
    public sealed class RandomEventPool : ScriptableObject
    {
        [Serializable]
        public struct Row
        {
            [Tooltip("Sabit metin id (Shared.RandomEventIds ya da var olan bir gün olayı).")]
            public string EventId;

            [Tooltip("Bu günden önce çıkmaz.")]
            [Min(1)] public int FromDay;

            [Tooltip("Ötekilere göre çıkma sıklığı.")]
            [Min(0f)] public float Weight;
        }

        [SerializeField] private Row[] _events = Array.Empty<Row>();

        [Tooltip("Günün 1., 2., … rastgele olayının çıkma şansı. İlki çıkmazsa ikincisine bakılmaz.")]
        [SerializeField] private float[] _chances = { 0.85f, 0.4f };

        [Tooltip("Olayların gelebileceği aralık, açık sürenin oranı.")]
        [SerializeField] private Vector2 _window = new Vector2(0.14f, 0.78f);

        [Tooltip("Aynı günün başka bir olayına en az uzaklık (sn).")]
        [Min(0f)] [SerializeField] private float _gapSeconds = 70f;

        public Row[] Events => _events;

        public RandomEvents Create() =>
            new RandomEvents(_events.Select(e => new RandomEventOption(e.EventId, e.FromDay, e.Weight)), _chances, _window.x, _window.y, _gapSeconds);
    }
}
