using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.OldMan
{
    /// <summary>
    /// Yaşlı adamın ziyaretleri, düz C# ([docs/04](../../../../docs/04-sistemler.md#yaşlı-adam),
    /// [docs/05](../../../../docs/05-demo-gunler.md)). Yalnızca host kurar ve değiştirir.
    /// </summary>
    /// <remarks>
    /// Ziyaret, gününün başında (<see cref="DayStarted"/>) ya da gün olayıyla (<see cref="DayEventTriggered"/>) gelir:
    /// <see cref="OldManArrived"/> ve ilk cümle (<see cref="OldManSpoke"/>). Oyuncu her konuştuğunda (<see cref="Talk"/>)
    /// bir sonraki cümle; son cümleden sonraki konuşma ziyareti bitirir: anahtar (<see cref="KeysHandedOver"/>),
    /// not (<see cref="OldManNoteAdded"/>), <see cref="OldManLeft"/>. Biten ziyaret bir daha gelmez (kayıt).
    /// Aynı anda tek ziyaret olur; ötekiler sıraya girer.
    /// </remarks>
    public sealed class OldManDirector : IDisposable
    {
        private readonly List<OldManVisitSpec> _visits;
        private readonly EventBus _bus;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private readonly HashSet<string> _completed = new HashSet<string>(StringComparer.Ordinal);
        private readonly List<string> _notes = new List<string>();
        private readonly Queue<OldManVisitSpec> _pending = new Queue<OldManVisitSpec>();

        private readonly float _minLineSeconds;
        private readonly Func<string, bool> _isFact;

        private OldManVisitSpec _active;
        private int _day;
        private float _lineElapsed;

        /// <param name="minLineSeconds">Bir cümle en az bu kadar ekranda kalmadan sonraki söylenmez (iki oyuncu aynı anda
        /// E'ye basınca cümle atlanmasın).</param>
        /// <param name="isFact">Hikaye bilgisi doğru mu (<see cref="StoryFacts"/>)? Verilmezse koşullu ziyaretler gelmez.</param>
        public OldManDirector(IEnumerable<OldManVisitSpec> visits, EventBus bus, float minLineSeconds = 0f, Func<string, bool> isFact = null)
        {
            _isFact = isFact;
            _minLineSeconds = Math.Max(0f, minLineSeconds);
            if (visits == null)
            {
                throw new ArgumentNullException(nameof(visits));
            }

            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _visits = new List<OldManVisitSpec>();
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (var visit in visits)
            {
                if (visit == null)
                {
                    continue;
                }

                if (!ids.Add(visit.VisitId))
                {
                    throw new ArgumentException($"Aynı ziyaret kimliği iki kez: '{visit.VisitId}'.", nameof(visits));
                }

                _visits.Add(visit);
            }

            _subscriptions.Add(_bus.Subscribe<DayStarted>(OnDayStarted));
            _subscriptions.Add(_bus.Subscribe<DayEventTriggered>(OnDayEvent));
            _subscriptions.Add(_bus.Subscribe<DayEnded>(OnDayEnded));
        }

        /// <summary>Şu an tezgahta bir ziyaret var mı?</summary>
        public bool IsVisiting => _active != null;

        /// <summary>
        /// Anahtarları veren yaşlı adam hâlâ burada, gün beklemeli mi (docs/05, 1. gün)? Konuşma bitince değil, kapıdan
        /// çıkınca (<see cref="ReportGone"/>) ya da gün kapanınca biter.
        /// </summary>
        public bool HoldsOpening { get; private set; }

        /// <summary>Sahne: yaşlı adam mekandan çıktı.</summary>
        public void ReportGone()
        {
            if (_active == null)
            {
                HoldsOpening = false;
            }
        }

        public string ActiveVisitId => _active?.VisitId;

        /// <summary>Şu an söylenen cümlenin sırası; ziyaret yoksa -1.</summary>
        public int ActiveLineIndex { get; private set; } = -1;

        public string ActiveLineKey => _active != null && ActiveLineIndex >= 0 ? _active.LineKeys[ActiveLineIndex] : null;

        /// <summary>Bitmiş ziyaretler (kayıtta tutulur).</summary>
        public IReadOnlyCollection<string> CompletedVisitIds => _completed;

        /// <summary>Deftere yazılmış notlar, geliş sırasıyla (kayıtta tutulur; defterin "Notlar" sayfası).</summary>
        public IReadOnlyList<string> Notes => _notes;

        /// <summary>Host: oyuncu yaşlı adamla konuşur; bir sonraki cümle ya da ziyaretin sonu.</summary>
        /// <returns>Ziyaret yoksa ya da cümle henüz yeni söylendiyse (<c>minLineSeconds</c> dolmadıysa) <c>false</c>.</returns>
        public bool Talk(PlayerId actor)
        {
            if (_active == null || _lineElapsed < _minLineSeconds)
            {
                return false;
            }

            if (ActiveLineIndex + 1 < _active.LineKeys.Count)
            {
                Say(ActiveLineIndex + 1);
                return true;
            }

            Finish(actor, fromConversation: true);
            return true;
        }

        /// <summary>Host: zamanı ilerletir (cümlenin ekranda kaldığı süre).</summary>
        public void Tick(float deltaSeconds)
        {
            if (_active != null && deltaSeconds > 0f)
            {
                _lineElapsed += deltaSeconds;
            }
        }

        /// <summary>Kayıttan yükleme: biten ziyaretler ve defterdeki notlar.</summary>
        public void Restore(IEnumerable<string> completedVisitIds, IEnumerable<string> notes)
        {
            _completed.Clear();
            _notes.Clear();
            if (completedVisitIds != null)
            {
                foreach (var id in completedVisitIds)
                {
                    if (!string.IsNullOrEmpty(id))
                    {
                        _completed.Add(id);
                    }
                }
            }

            if (notes != null)
            {
                foreach (var note in notes)
                {
                    if (!string.IsNullOrEmpty(note) && !_notes.Contains(note))
                    {
                        _notes.Add(note);
                    }
                }
            }
        }

        public void Dispose()
        {
            foreach (var subscription in _subscriptions)
            {
                subscription.Dispose();
            }

            _subscriptions.Clear();
        }

        private void OnDayStarted(DayStarted e)
        {
            _day = e.DayNumber;
            foreach (var visit in _visits)
            {
                if (visit.ArrivesAtDayStart(_day))
                {
                    Enqueue(visit);
                }
            }
        }

        private void OnDayEvent(DayEventTriggered e)
        {
            foreach (var visit in _visits)
            {
                if (visit.ArrivesOnEvent(e.DayNumber, e.EventId))
                {
                    Enqueue(visit);
                }
            }
        }

        private void OnDayEnded(DayEnded e)
        {
            // Öneri: Gün konuşma bitmeden kapanırsa yaşlı adam yine de anahtarı/notu bırakıp gider; hikaye kaybolmaz.
            if (_active != null)
            {
                Finish(default, fromConversation: false);
            }

            while (_pending.Count > 0)
            {
                Begin(_pending.Dequeue());
                Finish(default, fromConversation: false);
            }

            HoldsOpening = false;
        }

        private void Enqueue(OldManVisitSpec visit)
        {
            if (visit.RequiredFact != null && (_isFact == null || !_isFact(visit.RequiredFact)))
            {
                return;
            }

            if (_completed.Contains(visit.VisitId) || ReferenceEquals(_active, visit) || _pending.Contains(visit))
            {
                return;
            }

            if (_active == null)
            {
                Begin(visit);
            }
            else
            {
                _pending.Enqueue(visit);
            }
        }

        private void Begin(OldManVisitSpec visit)
        {
            _active = visit;
            ActiveLineIndex = -1;
            HoldsOpening |= visit.GivesKeys;
            _bus.Publish(new OldManArrived(visit.VisitId));
            Say(0);
        }

        private void Say(int index)
        {
            ActiveLineIndex = index;
            _lineElapsed = 0f;
            _bus.Publish(new OldManSpoke(_active.VisitId, index, _active.LineKeys[index]));
        }

        private void Finish(PlayerId actor, bool fromConversation)
        {
            var visit = _active;
            _active = null;
            ActiveLineIndex = -1;
            _completed.Add(visit.VisitId);

            if (visit.GivesKeys)
            {
                _bus.Publish(new KeysHandedOver(visit.VisitId, actor, fromConversation));
            }

            if (visit.NoteKey != null && !_notes.Contains(visit.NoteKey))
            {
                _notes.Add(visit.NoteKey);
                _bus.Publish(new OldManNoteAdded(visit.VisitId, visit.NoteKey));
            }

            _bus.Publish(new OldManLeft(visit.VisitId));

            if (fromConversation && _pending.Count > 0)
            {
                Begin(_pending.Dequeue());
            }
        }
    }
}
