using System.Collections.Generic;

namespace MrWashee.Props
{
    /// <summary>
    /// Bağlantı başına çarpma bildirimi bütçesi, düz C#: bir istemci kayan bir pencerede en çok N bildirim yapabilir.
    /// Sahte bildirimle eşyaları art arda kırdırmayı sınırlar.
    /// </summary>
    public sealed class ImpactReportBudget
    {
        private readonly int _maxReports;
        private readonly float _windowSeconds;
        private readonly Dictionary<int, Queue<float>> _reports = new Dictionary<int, Queue<float>>();

        /// <param name="maxReports">Pencerede kabul edilen en çok bildirim.</param>
        /// <param name="windowSeconds">Pencere süresi (sn).</param>
        public ImpactReportBudget(int maxReports, float windowSeconds)
        {
            _maxReports = maxReports < 0 ? 0 : maxReports;
            _windowSeconds = windowSeconds > 0f ? windowSeconds : 0f;
        }

        /// <summary>Bildirimi bütçeden düşer; bütçe dolmuşsa <c>false</c>.</summary>
        public bool TryConsume(int clientId, float now)
        {
            if (!_reports.TryGetValue(clientId, out var times))
            {
                times = new Queue<float>();
                _reports[clientId] = times;
            }

            while (times.Count > 0 && now - times.Peek() >= _windowSeconds)
            {
                times.Dequeue();
            }

            if (times.Count >= _maxReports)
            {
                return false;
            }

            times.Enqueue(now);
            return true;
        }

        /// <summary>Bağlantı kapanınca ya da oturum bitince kaydı siler.</summary>
        public void Forget(int clientId) => _reports.Remove(clientId);
    }
}
