using System.Collections.Generic;
using MrWashee.Characters;
using MrWashee.Combat;
using MrWashee.Customers;
using MrWashee.Player;
using MrWashee.Venue;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MrWashee.Feedback
{
    /// <summary>
    /// Görünen hareketin sesi: adımlar, konuşma balonları, vuruşlar, kart/çip, dolap, düğmeler. Her makine kendi gördüğünden
    /// üretir, ağdan ek veri gitmez.
    /// </summary>
    public sealed class CharacterSounds : MonoBehaviour
    {
        private sealed class Walker
        {
            public CharacterView View;
            public PlayerAvatar Player;
            public Footsteps Steps;
            public CombatBody Body;
            public CombatState State;
            public CustomerSeatPose Seat;
            public SeatAct Act;
        }

        private sealed class Speaker
        {
            public SpeechBubble Bubble;
            public string Text;
            public int Index;
            public int Count;
            public float Next;
            public float Voice;
            public bool Question;
        }

        [SerializeField] private FeedbackConfig _config;
        [SerializeField] private FeedbackView _view;

        [Tooltip("Sahnedeki karakterlerin yeniden arandığı süre (sn).")]
        [SerializeField, Min(0.1f)] private float _scanSeconds = 0.5f;

        private readonly List<Walker> _walkers = new List<Walker>();
        private readonly List<Speaker> _speakers = new List<Speaker>();
        private readonly List<FistsView> _fists = new List<FistsView>();
        private readonly List<RaycastResult> _hits = new List<RaycastResult>();
        private SecretCabinet _cabinet;
        private bool _cabinetOpen;
        private float _nextScan;

        private void OnEnable() => PlayerCombat.PropHitShown += OnPropHit;

        private void OnDisable()
        {
            PlayerCombat.PropHitShown -= OnPropHit;
            foreach (var walker in _walkers)
            {
                Forget(walker);
            }

            _walkers.Clear();
            foreach (var fists in _fists)
            {
                if (fists != null)
                {
                    fists.PunchReleased -= OnPunch;
                }
            }

            _fists.Clear();
        }

        private void Update()
        {
            if (Time.unscaledTime >= _nextScan)
            {
                _nextScan = Time.unscaledTime + _scanSeconds;
                Scan();
            }

            foreach (var walker in _walkers)
            {
                if (walker.View != null)
                {
                    Walk(walker);
                    Fight(walker);
                    Gamble(walker);
                }
            }

            foreach (var speaker in _speakers)
            {
                Talk(speaker);
            }

            if (_cabinet != null && _cabinet.IsOpen != _cabinetOpen)
            {
                _cabinetOpen = _cabinet.IsOpen;
                _view.Sfx.Play("cabinet", _cabinet.transform.position + Vector3.up);
            }

            Click();
        }

        private void Walk(Walker walker)
        {
            var position = walker.View.transform.position;
            if (!walker.Steps.Advance(position, Time.deltaTime, _config.Steps) || walker.View.SitWeight > 0.2f || walker.State == CombatState.Down)
            {
                return;
            }

            var own = walker.Player != null && walker.Player.IsOwner;
            _view.Sfx.Play(position.z > _config.CarpetFromZ ? "step_carpet" : "step_tile", position, 1f, own ? _config.OwnStepVolume : 1f);
        }

        private void Fight(Walker walker)
        {
            if (walker.Body == null || walker.Body.State == walker.State)
            {
                return;
            }

            walker.State = walker.Body.State;
            if (walker.State == CombatState.Down)
            {
                var at = walker.View.transform.position;
                _view.Sfx.Play("whistle", at + Vector3.up);
                _view.Sfx.Play("body_fall", at);
                _view.Emit(Burst.Dust, at + Vector3.up * 0.15f, _config.FallDust);
            }
        }

        private void OnHit(CombatBody body, HitEffect effect)
        {
            var at = body.transform.position + Vector3.up * 1.35f;
            if (effect == HitEffect.Shove)
            {
                _view.Sfx.Play("swing", at);
                return;
            }

            _view.Sfx.Play("punch", at, effect == HitEffect.Knockdown ? 0.82f : 1f);
            _view.Emit(Burst.Stars, at, effect == HitEffect.Knockdown ? _config.HitStars * 2 : _config.HitStars);
        }

        /// <summary>Eşyaya vuruş: itmede yalnızca savurma sesi, yumrukta ve sopada tok bir ses ve toz.</summary>
        private void OnPropHit(Vector3 position, HitKind kind)
        {
            if (kind == HitKind.Push)
            {
                _view.Sfx.Play("swing", position);
                return;
            }

            _view.Sfx.Play("punch", position, 0.7f);
            _view.Emit(Burst.Dust, position + Vector3.up * 0.2f, _config.HitStars);
        }

        private void OnPunch(float charge)
        {
            var camera = Camera.main;
            if (camera != null)
            {
                _view.Sfx.Play("swing", camera.transform.position + camera.transform.forward * 0.4f, 1.1f - 0.25f * Mathf.Clamp01(charge));
            }
        }

        private void Gamble(Walker walker)
        {
            if (walker.Seat == null || walker.Seat.Act == walker.Act)
            {
                return;
            }

            walker.Act = walker.Seat.Act;
            var at = walker.View.transform.position + walker.View.transform.forward * 0.5f + Vector3.up * 0.8f;
            switch (walker.Act)
            {
                case SeatAct.Deal:
                case SeatAct.Reveal:
                    _view.Sfx.Play("card", at);
                    break;
                case SeatAct.Bet:
                    _view.Sfx.Play("chips", at);
                    break;
                case SeatAct.Win:
                    _view.Sfx.Play("win", at);
                    _view.Emit(Burst.Coins, at + Vector3.up * 0.3f, 6);
                    break;
                case SeatAct.Lose:
                    _view.Sfx.Play("lose", at);
                    break;
            }
        }

        private void Talk(Speaker speaker)
        {
            if (speaker.Bubble == null)
            {
                return;
            }

            var text = speaker.Bubble.Shown;
            if (text != speaker.Text)
            {
                speaker.Text = text;
                speaker.Index = 0;
                speaker.Count = string.IsNullOrEmpty(text) ? 0 : Babble.Syllables(text, _config.MaxSyllables);
                speaker.Question = Babble.IsQuestion(text);
                speaker.Next = Time.time;
            }

            if (speaker.Index >= speaker.Count || Time.time < speaker.Next)
            {
                return;
            }

            speaker.Next = Time.time + _config.SyllableSeconds * (speaker.Index % 4 == 3 ? 1.5f : 1f);
            _view.Sfx.Play("babble", speaker.Bubble.transform.position, speaker.Voice * Babble.Melody(speaker.Index, speaker.Count, speaker.Question));
            speaker.Index++;
        }

        /// <summary>Arayüzde herhangi bir düğmeye basılınca; ekranların kendi koduna dokunmadan.</summary>
        private void Click()
        {
            var events = EventSystem.current;
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (events == null || mouse == null || !mouse.leftButton.wasPressedThisFrame || Cursor.lockState == CursorLockMode.Locked)
            {
                return;
            }

            _hits.Clear();
            events.RaycastAll(new PointerEventData(events) { position = mouse.position.ReadValue() }, _hits);
            if (_hits.Count == 0)
            {
                return;
            }

            var target = _hits[0].gameObject.GetComponentInParent<Selectable>();
            if (target != null && target.IsInteractable())
            {
                _view.Sfx.Play("ui_click", Vector3.zero);
            }
        }

        private void Scan()
        {
            _walkers.RemoveAll(w => w.View == null);
            _speakers.RemoveAll(s => s.Bubble == null);
            _fists.RemoveAll(f => f == null);
            foreach (var view in FindObjectsByType<CharacterView>(FindObjectsSortMode.None))
            {
                if (_walkers.Exists(w => w.View == view))
                {
                    continue;
                }

                var walker = new Walker
                {
                    View = view,
                    Player = view.GetComponentInParent<PlayerAvatar>(),
                    Body = view.GetComponent<CombatBody>(),
                    Seat = view.GetComponent<CustomerSeatPose>()
                };
                if (walker.Body != null)
                {
                    walker.State = walker.Body.State;
                    walker.Body.HitShown += OnHit;
                }

                _walkers.Add(walker);
            }

            foreach (var bubble in FindObjectsByType<SpeechBubble>(FindObjectsSortMode.None))
            {
                if (!_speakers.Exists(s => s.Bubble == bubble))
                {
                    var look = bubble.GetComponentInParent<CharacterView>();
                    var seed = look != null ? Animator.StringToHash(look.LookId) : bubble.GetInstanceID();
                    _speakers.Add(new Speaker { Bubble = bubble, Voice = Babble.Voice(seed, _config.VoicePitch.x, _config.VoicePitch.y) });
                }
            }

            foreach (var fists in FindObjectsByType<FistsView>(FindObjectsSortMode.None))
            {
                if (!_fists.Contains(fists))
                {
                    fists.PunchReleased += OnPunch;
                    _fists.Add(fists);
                }
            }

            if (_cabinet == null)
            {
                _cabinet = FindFirstObjectByType<SecretCabinet>();
                _cabinetOpen = _cabinet != null && _cabinet.IsOpen;
            }
        }

        private void Forget(Walker walker)
        {
            if (walker.Body != null)
            {
                walker.Body.HitShown -= OnHit;
            }
        }

#if UNITY_EDITOR
        public void EditorSetup(FeedbackConfig config, FeedbackView view)
        {
            _config = config;
            _view = view;
        }
#endif
    }
}
