using System;

namespace MrWashee.Shared
{
    /// <summary>Yaşlı adam bir ziyarete geldi (host). <see cref="VisitId"/> sabit metin id'dir (kayıtta bu durur).</summary>
    public readonly struct OldManArrived : IGameEvent
    {
        public string VisitId { get; }

        public OldManArrived(string visitId)
        {
            VisitId = RequireId(visitId);
        }

        internal static string RequireId(string visitId)
        {
            if (string.IsNullOrEmpty(visitId))
            {
                throw new ArgumentException("Ziyaret kimliği boş olamaz.", nameof(visitId));
            }

            return visitId;
        }
    }

    /// <summary>Yaşlı adam bir cümle söyledi (host). Metin <c>OldMan</c> tablosundaki <see cref="LineKey"/>'den gelir.</summary>
    public readonly struct OldManSpoke : IGameEvent
    {
        public string VisitId { get; }

        /// <summary>Ziyaretteki cümle sırası (0'dan).</summary>
        public int LineIndex { get; }

        public string LineKey { get; }

        public OldManSpoke(string visitId, int lineIndex, string lineKey)
        {
            VisitId = OldManArrived.RequireId(visitId);
            if (lineIndex < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(lineIndex), "Cümle sırası negatif olamaz.");
            }

            if (string.IsNullOrEmpty(lineKey))
            {
                throw new ArgumentException("Cümle anahtarı boş olamaz.", nameof(lineKey));
            }

            LineIndex = lineIndex;
            LineKey = lineKey;
        }
    }

    /// <summary>Yaşlı adamın ipucu/görevi deftere ("Notlar" sayfası) yazıldı (host).</summary>
    public readonly struct OldManNoteAdded : IGameEvent
    {
        public string VisitId { get; }

        /// <summary>Notun <c>OldMan</c> tablosundaki anahtarı.</summary>
        public string NoteKey { get; }

        public OldManNoteAdded(string visitId, string noteKey)
        {
            VisitId = OldManArrived.RequireId(visitId);
            if (string.IsNullOrEmpty(noteKey))
            {
                throw new ArgumentException("Not anahtarı boş olamaz.", nameof(noteKey));
            }

            NoteKey = noteKey;
        }
    }

    /// <summary>Yaşlı adam anahtarları teslim etti (host, docs/05 1. gün).</summary>
    public readonly struct KeysHandedOver : IGameEvent
    {
        public string VisitId { get; }

        /// <summary>Anahtarları alan oyuncu. <see cref="FromConversation"/> false ise anlamı yoktur.</summary>
        public PlayerId Receiver { get; }

        /// <summary>Oyuncu konuşmayı bitirdiyse true; gün konuşulmadan bittiyse false.</summary>
        public bool FromConversation { get; }

        public KeysHandedOver(string visitId, PlayerId receiver, bool fromConversation)
        {
            VisitId = OldManArrived.RequireId(visitId);
            Receiver = receiver;
            FromConversation = fromConversation;
        }
    }

    /// <summary>Yaşlı adam ziyareti bitirip gitti (host).</summary>
    public readonly struct OldManLeft : IGameEvent
    {
        public string VisitId { get; }

        public OldManLeft(string visitId)
        {
            VisitId = OldManArrived.RequireId(visitId);
        }
    }
}
