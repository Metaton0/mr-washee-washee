using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Player
{
    /// <summary>
    /// Bakılan kişinin seçenek listesi (docs/21, öneri): E açar, sayı tuşu ya da tekerlek + E seçer. Düz C#, test edilir;
    /// tuşları <see cref="PlayerInteractor"/> okur, çizimi arayüz yapar.
    /// </summary>
    public sealed class ChoiceMenu
    {
        private readonly List<InteractionChoice> _choices = new List<InteractionChoice>();
        private float _openedAt;

        public bool IsOpen { get; private set; }

        public IReadOnlyList<InteractionChoice> Choices => _choices;

        /// <summary>Üstünde durulan satır; seçilebilir satır yoksa -1.</summary>
        public int Highlighted { get; private set; } = -1;

        /// <summary>Listenin görünen hali değişti (açıldı, kapandı, satır değişti).</summary>
        public event Action Changed;

        /// <summary>Listeyi açar; seçenek yoksa açılmaz.</summary>
        public bool Open(IReadOnlyList<InteractionChoice> choices, float now)
        {
            if (choices == null || choices.Count == 0)
            {
                return false;
            }

            _openedAt = now;
            IsOpen = true;
            Highlighted = -1;
            Fill(choices);
            Changed?.Invoke();
            return true;
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _choices.Clear();
            Highlighted = -1;
            Changed?.Invoke();
        }

        /// <summary>Açıkken seçenekler değişebilir (ör. makine boşaldı); liste boşalırsa kapanır.</summary>
        public void Refresh(IReadOnlyList<InteractionChoice> choices)
        {
            if (!IsOpen || Same(choices))
            {
                return;
            }

            if (choices.Count == 0)
            {
                Close();
                return;
            }

            Fill(choices);
            Changed?.Invoke();
        }

        /// <param name="step">+1 aşağı, -1 yukarı; kapalı satırlar atlanır, uçtan başa döner.</param>
        public void Move(int step)
        {
            if (!IsOpen || Highlighted < 0 || step == 0)
            {
                return;
            }

            var index = Highlighted;
            do
            {
                index = (index + Math.Sign(step) + _choices.Count) % _choices.Count;
            }
            while (!_choices[index].Enabled && index != Highlighted);

            if (index != Highlighted)
            {
                Highlighted = index;
                Changed?.Invoke();
            }
        }

        /// <summary>Sayı tuşu: <paramref name="index"/>. satır (0'dan). Kapalıysa ya da yoksa <c>false</c>.</summary>
        public bool TryPick(int index, out int choiceId)
        {
            choiceId = 0;
            if (!IsOpen || index < 0 || index >= _choices.Count || !_choices[index].Enabled)
            {
                return false;
            }

            choiceId = _choices[index].Id;
            return true;
        }

        /// <summary>E: üstünde durulan satır. Listeyi açan basışın hemen ardından gelen ikinci basış seçim sayılmaz.</summary>
        public bool TryPickHighlighted(float now, float guardSeconds, out int choiceId)
        {
            choiceId = 0;
            return now - _openedAt >= guardSeconds && TryPick(Highlighted, out choiceId);
        }

        private void Fill(IReadOnlyList<InteractionChoice> choices)
        {
            var kept = Highlighted >= 0 && Highlighted < _choices.Count ? _choices[Highlighted].Id : (int?)null;
            _choices.Clear();
            _choices.AddRange(choices);
            Highlighted = -1;
            for (var i = 0; i < _choices.Count; i++)
            {
                if (_choices[i].Enabled && (Highlighted < 0 || _choices[i].Id == kept))
                {
                    Highlighted = i;
                }
            }
        }

        private bool Same(IReadOnlyList<InteractionChoice> choices)
        {
            if (choices.Count != _choices.Count)
            {
                return false;
            }

            for (var i = 0; i < choices.Count; i++)
            {
                if (choices[i].Id != _choices[i].Id || choices[i].Enabled != _choices[i].Enabled || choices[i].TextKey != _choices[i].TextKey)
                {
                    return false;
                }
            }

            return true;
        }
    }
}
