using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;

namespace MrWashee.Save
{
    /// <summary>Kaydı sırayla en yeni sürüme yükseltir: v1 → v2 → … → <see cref="TargetVersion"/>.</summary>
    public sealed class SaveMigrator
    {
        /// <summary>Üretimdeki migration'lar. <see cref="SaveFormat.CurrentVersion"/> artınca buraya eklenir.</summary>
        private static readonly ISaveMigration[] ProductionMigrations =
        {
            new SaveV1ToV2(), new SaveV2ToV3(), new SaveV3ToV4(), new SaveV4ToV5(), new SaveV5ToV6(), new SaveV6ToV7(),
            new SaveV7ToV8()
        };

        private readonly Dictionary<int, ISaveMigration> _steps = new Dictionary<int, ISaveMigration>();

        public int TargetVersion { get; }

        /// <exception cref="ArgumentException">Aynı sürümden iki migration varsa.</exception>
        public SaveMigrator(int targetVersion, IEnumerable<ISaveMigration> migrations)
        {
            TargetVersion = targetVersion;
            foreach (var migration in migrations ?? new ISaveMigration[0])
            {
                if (_steps.ContainsKey(migration.FromVersion))
                {
                    throw new ArgumentException($"v{migration.FromVersion} için iki migration var.", nameof(migrations));
                }

                _steps[migration.FromVersion] = migration;
            }
        }

        public static SaveMigrator CreateDefault() => new SaveMigrator(SaveFormat.CurrentVersion, ProductionMigrations);

        public bool HasStepFrom(int version) => _steps.ContainsKey(version);

        /// <summary>Kökü yerinde yükseltir.</summary>
        /// <exception cref="InvalidOperationException">Zincirde eksik adım varsa.</exception>
        public void Migrate(JObject root)
        {
            var version = (int)root["saveVersion"];
            while (version < TargetVersion)
            {
                if (!_steps.TryGetValue(version, out var step))
                {
                    throw new InvalidOperationException($"v{version} → v{version + 1} migration'ı yok.");
                }

                step.Migrate(root);
                version++;
                root["saveVersion"] = version;
            }
        }
    }
}
