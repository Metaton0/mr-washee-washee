using UnityEngine;

namespace MrWashee.Save
{
    /// <summary>Kayıt ayarları ([docs/19](../../../../../docs/19-kayit.md)). Sayılar burada, kodda yok.</summary>
    [CreateAssetMenu(fileName = "SaveConfig", menuName = "MrWashee/Save/Save Config")]
    public sealed class SaveConfig : ScriptableObject
    {
        public enum BuildKind
        {
            Demo = 0,
            Full = 1
        }

        [Tooltip("Bu oyunun sürümü. Demo yalnızca demo kaydını açar; tam sürüm ikisini de.")]
        [SerializeField] private BuildKind _build = BuildKind.Demo;

        [Tooltip("Her oyun (runId) için saklanan son gün sayısı (docs/19: 3).")]
        [Min(1)] [SerializeField] private int _keepDaysPerRun = 3;

        [Tooltip("Ağdan kabul edilen en büyük kayıt (bayt). Networking'deki sınırla aynı tutulmalı.")]
        [Min(1)] [SerializeField] private int _maxSaveBytes = 262144;

        public string Build => _build == BuildKind.Full ? SaveBuild.Full : SaveBuild.Demo;

        public int KeepDaysPerRun => _keepDaysPerRun;

        public int MaxSaveBytes => _maxSaveBytes;

        /// <summary>Diskteki kayıt deposu. <paramref name="rootPath"/> genelde <c>Application.persistentDataPath</c>.</summary>
        public SaveStorage CreateStorage(string rootPath) =>
            new SaveStorage(rootPath, new DiskSaveFileSystem(), _keepDaysPerRun, Build);
    }
}
