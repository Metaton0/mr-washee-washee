using FishNet.Object;
using MetaVoiceChat;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MrWashee.Voice
{
    /// <summary>
    /// Oyuncunun sesli sohbeti (VoiceRig prefab'ında, oyuncunun altında). Yerel oyuncuda: sustur/sağır ayarlarını ve
    /// bas-konuşu (<b>V</b>, docs/21) mikrofon kapısına verir. Uzak oyuncuda: ağızdaki 3D sesin seviyesini ayarlar,
    /// arada kapalı perde/kapı varsa kısar ve boğuklaştırır. Konuşma değişince <see cref="VoiceController.Current"/>'a bildirir.
    /// </summary>
    public sealed class PlayerVoice : MonoBehaviour
    {
        [SerializeField] private VoiceConfig _config;
        [SerializeField] private MetaVc _vc;
        [SerializeField] private VoiceGateFilter _gate;

        [Tooltip("Ağızdaki 3D AudioSource (çıkış).")]
        [SerializeField] private AudioSource _mouth;
        [SerializeField] private AudioLowPassFilter _lowpass;

        [Tooltip("Bas-konuş tuşu (docs/21: V). Ayarlardan yeniden atama ayar ekranı görevinde.")]
        [SerializeField] private InputAction _pushToTalk = new InputAction("PushToTalk", InputActionType.Button, "<Keyboard>/v");

        private NetworkObject _networkObject;
        private PlayerAvatar _avatar;
        private AudioListener _listener;

        private bool IsLocal => _networkObject != null && _networkObject.IsSpawned && _networkObject.IsOwner;

        private PlayerId Id => _avatar != null ? _avatar.Id : new PlayerId(-1);

        private void Awake()
        {
            _networkObject = GetComponentInParent<NetworkObject>();
            _avatar = GetComponentInParent<PlayerAvatar>();
            if (_gate != null)
            {
                _gate.Config = _config;
            }

            if (_mouth != null && _config != null)
            {
                _mouth.spatialBlend = 1f;
                _mouth.rolloffMode = AudioRolloffMode.Custom;
                _mouth.maxDistance = _config.HearingDistance;
                _mouth.SetCustomCurve(AudioSourceCurveType.CustomRolloff,
                    VoiceRolloff.CreateCurve(_config.FullVolumeDistance, _config.HearingDistance));
            }

            if (_vc != null)
            {
                _vc.isSpeaking.OnValueChanged += OnSpeakingChanged;
            }
        }

        private void OnEnable() => _pushToTalk.Enable();

        private void OnDisable()
        {
            _pushToTalk.Disable();
            VoiceController.Current.Forget(Id, IsLocal);
        }

        private void OnDestroy()
        {
            if (_vc != null)
            {
                _vc.isSpeaking.OnValueChanged -= OnSpeakingChanged;
            }
        }

        private void Update()
        {
            if (_vc == null)
            {
                return;
            }

            var service = VoiceController.Current;
            if (IsLocal)
            {
                _vc.isInputMuted.Value = service.IsMicMuted;
                _vc.isDeafened.Value = service.IsDeafened;
                if (_gate != null)
                {
                    _gate.PushToTalk = service.PushToTalk || GameSettings.Current.PushToTalk;
                    _gate.Pressed = _pushToTalk.IsPressed();
                }

                return;
            }

            _vc.isOutputMuted.Value = service.IsPlayerMuted(Id);
            if (_mouth == null || _config == null)
            {
                return;
            }

            var separated = TryGetListener(out var listener) && VoiceBoundary.AnySeparates(listener, _mouth.transform.position);
            _mouth.volume = service.OutputVolume * VoiceOcclusion.Volume(separated, _config.WallVolume);
            if (_lowpass != null)
            {
                _lowpass.cutoffFrequency = VoiceOcclusion.CutoffHz(separated, _config.WallCutoffHz, _config.OpenCutoffHz);
            }
        }

        private bool TryGetListener(out Vector3 position)
        {
            if (_listener == null || !_listener.isActiveAndEnabled)
            {
                _listener = FindFirstObjectByType<AudioListener>();
            }

            position = _listener != null ? _listener.transform.position : default;
            return _listener != null;
        }

        private void OnSpeakingChanged(bool speaking) => VoiceController.Current.ReportSpeaking(Id, speaking, IsLocal);
    }
}
