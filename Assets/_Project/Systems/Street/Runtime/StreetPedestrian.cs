using System;
using MrWashee.Characters;
using MrWashee.Shared;
using TMPro;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Bir yayanın görünüşü: yürüyüş <see cref="CharacterView"/>'da konum değişiminden gelir; oturma, sohbet eli ve telefon
    /// buradan. Collider'ı yoktur: oyuncuyu itmez, müşterinin yolunu kesmez. E ile selam verilir (öneri, #191); yalnızca bu
    /// makinede görünür.
    /// </summary>
    public sealed class StreetPedestrian : MonoBehaviour, IInteractable
    {
        private const float SitDegrees = 85f;
        private const float StepSpeed = 1.2f; // Bordür ve basamakta inip çıkma (m/sn).

        [SerializeField] private CharacterView _view;

        [Tooltip("CharacterView'ın oturmayı okuduğu boş uyluklar.")]
        [SerializeField] private Transform[] _thighs = new Transform[0];
        [SerializeField] private Transform _phone;

        private StreetLifeConfig _config;
        private int _generation = -1;
        private bool _phoneOut;
        private float? _ground;
        private TMP_Text _speech;
        private float _speechEnds;
        private Camera _camera;
        private Action<StreetPedestrian> _greeted;

        public string PromptKey => "street.prompt.greet";

        public bool CanInteract(PlayerId actor) => isActiveAndEnabled && !IsSpeaking;

        public void Interact(PlayerId actor) => _greeted?.Invoke(this);

        public bool IsSpeaking => _speech != null && _speech.gameObject.activeSelf;

        /// <summary>Sokaktaki numarası.</summary>
        public int Index { get; private set; }

        public CharacterView View => _view;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(CharacterView view, Transform[] thighs, Transform phone)
        {
            _view = view;
            _thighs = thighs;
            _phone = phone;
        }

        public void Begin(StreetLifeConfig config, int index = 0, Action<StreetPedestrian> greeted = null)
        {
            _config = config;
            Index = index;
            _greeted = greeted;
            _phone.gameObject.SetActive(false);
        }

        private void OnEnable()
        {
            if (_view != null)
            {
                _view.Posed += HoldPhone;
            }
        }

        /// <summary>Başının üstünde söz (Dialogue tablosu).</summary>
        public void Say(string lineKey, float seconds)
        {
            if (_speech == null)
            {
                _speech = Characters.SpeechBubble.Create(transform, _config.SpeechHeight, _config.SpeechSize, _config.SpeechFont, _config.SpeechBubble);
            }

            // Oturanın balonu da başının hemen üstünde.
            _speech.transform.localPosition = Vector3.up * Mathf.Min(_config.SpeechHeight, _view.HeadLocal.y + _config.SpeechAboveHead);
            _speech.text = Loc.Get(LocTables.Dialogue, lineKey);
            _speechEnds = Time.time + seconds;
            _speech.gameObject.SetActive(true);
        }

        private void LateUpdate()
        {
            if (!IsSpeaking)
            {
                return;
            }

            if (Time.time >= _speechEnds)
            {
                _speech.gameObject.SetActive(false);
                return;
            }

            _camera = _camera != null ? _camera : Camera.main;
            if (_camera != null)
            {
                _speech.transform.rotation = Quaternion.LookRotation(_speech.transform.position - _camera.transform.position);
            }
        }

        private void OnDisable()
        {
            if (_speech != null)
            {
                _speech.gameObject.SetActive(false);
            }

            if (_view != null)
            {
                _view.Posed -= HoldPhone;
            }
        }

        /// <summary>Kapıdan yeni çıkan kişi mi (görünüşü değişecek).</summary>
        public bool NeedsLook(Pedestrian p) => p.IsVisible && p.Generation != _generation;

        public void SetLook(Pedestrian p, string look, Color tint)
        {
            _generation = p.Generation;
            _ground = null;
            _view.SetTint(tint);
            _view.SetLook(look);
        }

        public void Apply(Pedestrian p, StreetRect[] floors, Transform space, float time)
        {
            var ground = p.Seated > 0f ? p.Height : StreetGround.HeightAt(floors, p.Position.x, p.Position.y, p.Height);
            _ground = _ground.HasValue ? Mathf.MoveTowards(_ground.Value, ground, StepSpeed * Time.deltaTime) : ground;
            transform.localPosition = new Vector3(p.Position.x, _ground.Value, p.Position.y);
            transform.localRotation = Quaternion.Euler(0f, p.Yaw, 0f);
            foreach (var thigh in _thighs)
            {
                thigh.localRotation = Quaternion.Euler(-SitDegrees * p.Seated, 0f, 0f);
            }

            var head = _view.HeadLocal;
            _view.LookAt(p.Gaze.HasValue
                ? space.TransformPoint(new Vector3(p.Gaze.Value.x, p.Height + head.y, p.Gaze.Value.y))
                : (Vector3?)null);

            var talking = p.State == PedestrianState.Chat && p.Talking;
            _view.SetGesture(talking ? _config.Talk.Pose(time + p.Id) : (SeatActing?)null);

            var phone = p.State == PedestrianState.Phone;
            if (phone != _phoneOut)
            {
                _phoneOut = phone;
                _phone.gameObject.SetActive(phone);
            }

            if (phone)
            {
                var hand = _config.PhoneHand;
                hand.Wrist += new Vector3(0f, head.y, head.z);
                _view.SetHandling(new SeatActing { Left = hand.Mirrored(), Right = hand, Nod = _config.PhoneNod }, false);
            }
            else if (p.Seated > 0.6f)
            {
                _view.SetHandling(new SeatActing { Left = _config.LapHand.Mirrored(), Right = _config.LapHand });
            }
            else
            {
                _view.ClearHandling();
            }
        }

        /// <summary>Telefon elin son pozunda durur; ekran yüze bakar.</summary>
        private void HoldPhone()
        {
            if (!_phoneOut || !_view.TryGetHand(false, out var wrist, out var hand))
            {
                return;
            }

            _phone.SetPositionAndRotation(wrist + hand * _config.PhoneOffset, hand * Quaternion.LookRotation(Vector3.down, Vector3.forward));
        }
    }
}
