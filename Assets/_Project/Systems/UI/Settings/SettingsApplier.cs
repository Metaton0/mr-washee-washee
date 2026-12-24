using MrWashee.Audio;
using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>
    /// Kayıtlı ayarları sahne açılınca uygular ve ses sürgülerini mixer'a bağlar. Ana menüde ve mekânda bulunur;
    /// ayarın kendisi (<see cref="Model"/>) sahneler arasında ortaktır.
    /// </summary>
    public sealed class SettingsApplier : MonoBehaviour
    {
        private static SettingsModel _model;

        [SerializeField] private SettingsConfig _config;
        [SerializeField] private MixerVolumeController _mixer;

        public SettingsModel Model => _model ??= new SettingsModel(new PlayerPrefsSettingsStore(), _config.CreateRules());

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetModel() => _model = null;

        private void OnEnable() => Model.VolumeChanged += _mixer.SetVolume;

        private void OnDisable() => Model.VolumeChanged -= _mixer.SetVolume;

        // Mixer'a Awake'te yazılan değer Unity açılışında ezilir; Start'ta yazılır.
        private void Start() => Model.ApplyAll();
    }
}
