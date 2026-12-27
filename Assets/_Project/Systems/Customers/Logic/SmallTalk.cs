using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>Ayaktaki müşterinin neyden söz edeceği: yalnızca görünen durumundan, tipinden değil (polis ya da şifreli ele verilmez).</summary>
    public enum TalkTopic
    {
        None = 0,
        Waiting = 1,
        Impatient = 2,
        Walking = 3,
        AtMachine = 4,
        LeavingHappy = 5,
        LeavingUpset = 6,
        AtBar = 7
    }

    /// <summary>
    /// Oyuncunun ayaktaki müşteriyle iki çift laf etmesi (#191, öneri): konu, sıradaki cümle, cümlenin ekranda kalma süresi ve
    /// kişi başına bir kez verilen keyif. Düz C#, yalnızca host.
    /// </summary>
    public sealed class SmallTalk
    {
        private readonly Dictionary<int, float> _speaking = new Dictionary<int, float>();
        private readonly HashSet<int> _cheered = new HashSet<int>();
        private readonly Dictionary<int, int> _lastLine = new Dictionary<int, int>();
        private readonly List<int> _keys = new List<int>();

        /// <param name="upsetBelow">Keyfi bunun altında olan müşteri söylenir.</param>
        public static TalkTopic TopicFor(Customer customer, bool atCounter, float upsetBelow)
        {
            switch (customer.State)
            {
                case CustomerState.InQueue:
                    // Tezgahtakinin cümlesi tezgahın balonundadır (Entry); E orada yönlendirmedir.
                    return atCounter ? TalkTopic.None : customer.Mood < upsetBelow ? TalkTopic.Impatient : TalkTopic.Waiting;
                case CustomerState.Lingering:
                    return TalkTopic.Impatient;
                case CustomerState.ToDestination:
                    return TalkTopic.Walking;
                case CustomerState.AtDestination:
                    return customer.MachineSlot >= 0 ? TalkTopic.AtMachine : customer.StoolSlot >= 0 ? TalkTopic.AtBar : TalkTopic.None;
                case CustomerState.WaitingForMachine:
                    return customer.Mood < upsetBelow ? TalkTopic.Impatient : TalkTopic.Waiting;
                case CustomerState.Leaving:
                    return customer.Mood < upsetBelow ? TalkTopic.LeavingUpset : TalkTopic.LeavingHappy;
                default:
                    return TalkTopic.None;
            }
        }

        public bool IsSpeaking(int customerId) => _speaking.ContainsKey(customerId);

        /// <summary>Konuşmayı başlatır; söylenecek cümlenin sırası döner (aynı kişi aynı cümleyi üst üste söylemez).</summary>
        /// <param name="firstTime">Bu kişiyle ilk konuşma mı (keyif bir kez artar)?</param>
        public int Begin(int customerId, int lineCount, float seconds, Random random, out bool firstTime)
        {
            var line = lineCount > 1 ? random.Next(lineCount) : 0;
            if (lineCount > 1 && _lastLine.TryGetValue(customerId, out var last) && last == line)
            {
                line = (line + 1) % lineCount;
            }

            _lastLine[customerId] = line;
            _speaking[customerId] = seconds;
            firstTime = _cheered.Add(customerId);
            return line;
        }

        /// <summary>Süresi dolan cümleleri <paramref name="ended"/>'e yazar.</summary>
        public void Tick(float deltaTime, List<int> ended)
        {
            ended.Clear();
            _keys.Clear();
            _keys.AddRange(_speaking.Keys);
            foreach (var id in _keys)
            {
                var left = _speaking[id] - deltaTime;
                if (left > 0f)
                {
                    _speaking[id] = left;
                    continue;
                }

                _speaking.Remove(id);
                ended.Add(id);
            }
        }

        /// <summary>Sözü yarıda keser.</summary>
        public void Stop(int customerId) => _speaking.Remove(customerId);

        public void Forget(int customerId)
        {
            _speaking.Remove(customerId);
            _lastLine.Remove(customerId);
            _cheered.Remove(customerId);
        }
    }
}
