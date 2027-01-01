using System;
using System.Collections.Generic;
using MrWashee.Player;
using MrWashee.Shared;
using UnityEngine;
using Object = UnityEngine.Object;

namespace MrWashee.UI
{
    /// <summary>
    /// Yerel oyuncunun gördüğü rulet çarkları: E ile açılan seçenek listesi (<see cref="ChoiceMenu"/>) ve kendiliğinden beliren
    /// kısa anlar (<see cref="NpcMoment"/>). Yalnızca çizer; <see cref="HudView"/> her karede çağırır.
    /// </summary>
    public sealed class ChoiceWheels
    {
        private sealed class Shown
        {
            public ChoiceWheelView View;
            public string TextKey;
            public bool Pressable;
            public bool Seen;
        }

        private readonly ChoiceWheelConfig _config;
        private readonly List<ChoiceWheelView> _views = new List<ChoiceWheelView>();
        private readonly Dictionary<NpcMoment, Shown> _moments = new Dictionary<NpcMoment, Shown>();
        private readonly List<NpcMoment> _ended = new List<NpcMoment>();
        private readonly WheelOption[] _options = new WheelOption[WheelLayout.Capacity];
        private ChoiceMenu _menu;
        private ChoiceWheelView _menuView;
        private Transform _asked;
        private int _round;
        private bool _dirty;
        private Camera _eye;

        public ChoiceWheels(ChoiceWheelConfig config) => _config = config;

        /// <summary>Bakılan kişinin etrafında basılabilir bir an var: E ipucu çarktadır, nişangâh altındaki yazı gerekmez.</summary>
        public bool OffersFocused { get; private set; }

        /// <param name="player">Yerel oyuncu; HUD gizliyken null, hepsi kapanır.</param>
        /// <param name="slotLabel">Sayı tuşunun adı (0'dan).</param>
        /// <param name="redraw">Dil ya da tuşlar değişti.</param>
        public void Tick(PlayerInteractor player, Func<int, string> slotLabel, Func<string> interactLabel, bool redraw)
        {
            _eye = _eye != null ? _eye : Camera.main;
            if (_eye == null || _config == null)
            {
                return;
            }

            ShowMenu(player != null && player.Asked != null ? player.Menu : null, player != null ? player.Asked : null, slotLabel, redraw);
            ShowMoments(player, interactLabel, redraw);
            foreach (var view in _views)
            {
                if (!view.IsIdle)
                {
                    view.Tick(_eye);
                }
            }
        }

        public void Dispose()
        {
            Listen(null);
            foreach (var view in _views)
            {
                if (view != null)
                {
                    Object.Destroy(view.gameObject);
                }
            }

            _views.Clear();
        }

        private void ShowMenu(ChoiceMenu menu, Transform asked, Func<int, string> slotLabel, bool redraw)
        {
            if (!ReferenceEquals(menu, _menu) || !ReferenceEquals(asked, _asked))
            {
                _menuView?.Close();
                _menuView = menu != null ? Take() : null;
                _asked = asked;
                Listen(menu);
                if (menu != null)
                {
                    _round = menu.Round;
                    _menuView.Open(asked, false);
                }
            }

            if (menu == null)
            {
                return;
            }

            if (_round != menu.Round)
            {
                _round = menu.Round;
                _menuView.Spin();
            }

            if (_dirty || redraw)
            {
                _dirty = false;
                var count = Mathf.Min(menu.Choices.Count, _options.Length);
                for (var i = 0; i < count; i++)
                {
                    _options[i] = new WheelOption(slotLabel(i), Loc.Get(LocTables.UI, menu.Choices[i].TextKey), menu.Choices[i].Enabled);
                }

                _menuView.SetOptions(_options, count, menu.Highlighted);
            }

            _menuView.SetTimeLeft(menu.TimeLeft(Time.time));
        }

        private void ShowMoments(PlayerInteractor player, Func<string> interactLabel, bool redraw)
        {
            OffersFocused = false;
            foreach (var shown in _moments.Values)
            {
                shown.Seen = false;
            }

            var now = Time.time;
            for (var i = 0; player != null && i < NpcMoments.All.Count; i++)
            {
                var moment = NpcMoments.All[i];
                var key = moment.Npc != null && moment.Npc != _asked && InRange(moment.Npc) && !Taken(moment) ? moment.TextKey(now) : null;
                if (key == null)
                {
                    continue;
                }

                // Top ancak E gerçekten işe yarayacakken cebe düşer: yaklaşman ya da bakman gerektiği böyle anlaşılır.
                var pressable = moment.CanPress && player.FocusedObject == moment.Npc;
                OffersFocused |= pressable;
                var fresh = !_moments.TryGetValue(moment, out var shown);
                if (fresh)
                {
                    shown = new Shown { View = Take() };
                    shown.View.Open(moment.Npc, true);
                    _moments[moment] = shown;
                }

                shown.Seen = true;
                if (fresh || redraw || shown.TextKey != key || shown.Pressable != pressable)
                {
                    shown.TextKey = key;
                    shown.Pressable = pressable;
                    _options[0] = new WheelOption(pressable ? interactLabel() : string.Empty, Loc.Get(LocTables.UI, key));
                    shown.View.SetOptions(_options, 1, pressable ? 0 : -1);
                }

                shown.View.SetTimeLeft(moment.Left(now));
            }

            _ended.Clear();
            foreach (var pair in _moments)
            {
                if (!pair.Value.Seen)
                {
                    pair.Value.View.Close();
                    _ended.Add(pair.Key);
                }
            }

            foreach (var moment in _ended)
            {
                _moments.Remove(moment);
            }
        }

        private bool InRange(Transform npc) =>
            (npc.position - _eye.transform.position).sqrMagnitude <= _config.MomentRange * _config.MomentRange;

        /// <summary>Aynı kişide iki an çakışırsa (hile + içki) yalnızca ilki görünür.</summary>
        private bool Taken(NpcMoment moment)
        {
            foreach (var pair in _moments)
            {
                if (pair.Value.Seen && pair.Key != moment && pair.Key.Npc == moment.Npc)
                {
                    return true;
                }
            }

            return false;
        }

        private ChoiceWheelView Take()
        {
            foreach (var view in _views)
            {
                if (view.IsIdle)
                {
                    return view;
                }
            }

            var made = ChoiceWheelView.Create(_config);
            _views.Add(made);
            return made;
        }

        private void Listen(ChoiceMenu menu)
        {
            if (_menu != null)
            {
                _menu.Changed -= MarkDirty;
            }

            _menu = menu;
            _dirty = menu != null;
            if (_menu != null)
            {
                _menu.Changed += MarkDirty;
            }
        }

        private void MarkDirty() => _dirty = true;
    }
}
