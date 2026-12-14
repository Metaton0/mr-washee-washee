using System;
using System.Collections.Generic;
using MrWashee.Shared;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>
    /// Kayda katılan sistemleri (<see cref="ISaveable"/>) toplar: kaydederken her birinin durumunu
    /// <c>state.&lt;SaveKey&gt;</c> altına yazar, yüklerken her birine kendi parçasını verir. Sistemlerin içini bilmez.
    /// Kayda yalnızca host yazar (docs/16); bu sınıfı host kullanır.
    /// </summary>
    public sealed class SaveService
    {
        private static readonly JsonSerializer Serializer = JsonSerializer.CreateDefault(new JsonSerializerSettings
        {
            DateParseHandling = DateParseHandling.None,
        });

        private readonly Func<DateTime> _utcNow;
        private readonly List<ISaveable> _systems = new List<ISaveable>();

        /// <param name="utcNow">Saat (testlerde sabit). Boşsa <see cref="DateTime.UtcNow"/>.</param>
        public SaveService(Func<DateTime> utcNow = null)
        {
            _utcNow = utcNow ?? (() => DateTime.UtcNow);
        }

        /// <exception cref="ArgumentException"><c>SaveKey</c> boşsa ya da aynı anahtarla başka sistem kayıtlıysa.</exception>
        public void Register(ISaveable system)
        {
            if (system == null)
            {
                throw new ArgumentNullException(nameof(system));
            }

            if (string.IsNullOrEmpty(system.SaveKey))
            {
                throw new ArgumentException("SaveKey boş olamaz.", nameof(system));
            }

            foreach (var existing in _systems)
            {
                if (string.Equals(existing.SaveKey, system.SaveKey, StringComparison.Ordinal))
                {
                    throw new ArgumentException($"'{system.SaveKey}' anahtarıyla kayıtlı bir sistem zaten var.", nameof(system));
                }
            }

            _systems.Add(system);
        }

        public void Unregister(ISaveable system) => _systems.Remove(system);

        /// <summary>Şu anki durumun kaydını üretir (diske yazmaz; bkz. <see cref="SaveStorage"/>).</summary>
        /// <exception cref="ArgumentException"><c>runId</c>, gün ya da <c>build</c> geçersizse.</exception>
        public SaveFile Capture(SaveMeta meta)
        {
            if (meta == null)
            {
                throw new ArgumentNullException(nameof(meta));
            }

            if (!SaveFormat.IsValidRunId(meta.RunId))
            {
                throw new ArgumentException("runId geçersiz.", nameof(meta));
            }

            if (!SaveFormat.IsValidDay(meta.Day))
            {
                throw new ArgumentException($"Gün 1..{SaveFormat.MaxDay} aralığında olmalı.", nameof(meta));
            }

            if (!SaveBuild.IsKnown(meta.Build))
            {
                throw new ArgumentException("build bilinmiyor.", nameof(meta));
            }

            var state = new JObject();
            foreach (var system in _systems)
            {
                var data = system.Capture();
                state[system.SaveKey] = data == null ? JValue.CreateNull() : JToken.FromObject(data, Serializer);
            }

            return new SaveFile(SaveFormat.CurrentVersion, meta.GameVersion, meta.Build, meta.RunId, meta.Seed, meta.Day,
                _utcNow(), state);
        }

        /// <summary>Kayıttaki durumu sistemlere dağıtır. Kayıtta olmayan sisteme <c>null</c>, tanınmayan anahtar yok sayılır.</summary>
        public void Restore(SaveFile file)
        {
            if (file == null)
            {
                throw new ArgumentNullException(nameof(file));
            }

            var state = file.State;
            foreach (var system in _systems)
            {
                state.TryGetValue(system.SaveKey, StringComparison.Ordinal, out var token);
                system.Restore(token == null || token.Type == JTokenType.Null ? null : token);
            }
        }
    }
}
