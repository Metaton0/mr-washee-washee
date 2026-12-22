using System;
using System.Collections.Generic;

namespace MrWashee.Customers
{
    /// <summary>Masada oturanın o an yaptığı (yalnızca görünüş).</summary>
    public enum SeatAct
    {
        Rest,
        Deal,
        Watch,
        Think,
        Bet,
        Reveal,
        Win,
        Lose
    }

    /// <summary>Bir elin bölümlerinin süreleri (sn).</summary>
    [Serializable]
    public struct CardRoundTimes
    {
        public float Deal;
        public float Think;
        public float Bet;
        public float Reveal;
        public float Result;
        public float Rest;

        /// <summary>Bir elin <paramref name="players"/> kişiyle toplam süresi.</summary>
        public float Total(int players) => Deal + (Think + Bet) * players + Reveal + Result + Rest;
    }

    /// <summary>Bir koltuğun o anı.</summary>
    public readonly struct SeatMoment
    {
        public SeatMoment(SeatAct act, float progress, object focus, int variant, bool hasCards, bool hasBet)
        {
            Act = act;
            Progress = progress;
            Focus = focus;
            Variant = variant;
            HasCards = hasCards;
            HasBet = hasBet;
        }

        public SeatAct Act { get; }

        /// <summary>Hareketin ilerlemesi (0-1).</summary>
        public float Progress { get; }

        /// <summary>Bakılan kişi (sırası gelen ya da kazanan); yoksa <c>null</c>.</summary>
        public object Focus { get; }

        /// <summary>Hareketin çeşidi (düşünme, üzülme); el boyunca aynı kalır.</summary>
        public int Variant { get; }

        public bool HasCards { get; }

        /// <summary>Çipi masanın ortasında mı.</summary>
        public bool HasBet { get; }
    }

    /// <summary>
    /// Masadakilerin birlikte oynadığı el (düz C#, #159): dağıt, sırayla düşün ve çip sür, aç, biri kazanır. Yalnızca
    /// görünüştür; para ve hile Tables'ta. Her makine kendi oynatır, bu yüzden kimin kazandığı makineler arası aynı değildir.
    /// Oturan bir sonraki elde oyuna girer.
    /// </summary>
    public sealed class CardTable
    {
        private readonly CardRoundTimes _times;
        private readonly Random _random;
        private readonly List<Member> _members = new List<Member>();
        private readonly List<Member> _players = new List<Member>();
        private double _start;
        private double _end;
        private int _winner;

        public CardTable(CardRoundTimes times, Random random)
        {
            _times = times;
            _random = random ?? throw new ArgumentNullException(nameof(random));
        }

        public int MemberCount => _members.Count;

        /// <summary>Bu eli oynayanların sayısı.</summary>
        public int PlayerCount => _players.Count;

        /// <param name="who">Oturan (anahtar).</param>
        /// <param name="angle">Masanın etrafındaki açısı; sıra buna göre döner.</param>
        public void Join(object who, float angle)
        {
            if (_members.Exists(m => ReferenceEquals(m.Who, who)))
            {
                return;
            }

            _members.Add(new Member(who, angle));
            _members.Sort((a, b) => a.Angle.CompareTo(b.Angle));
        }

        public void Leave(object who) => _members.RemoveAll(m => ReferenceEquals(m.Who, who));

        /// <summary>Oturanın <paramref name="now"/> anındaki hareketi.</summary>
        public SeatMoment At(object who, double now)
        {
            if (now >= _end || _players.Count == 0)
            {
                Begin(now);
            }

            var seat = _players.FindIndex(m => ReferenceEquals(m.Who, who));
            var variant = seat >= 0 ? _players[seat].Variant : 0;
            var time = (float)(now - _start);
            if (time < _times.Deal)
            {
                return Moment(seat, SeatAct.Deal, time / _times.Deal, null, variant, false);
            }

            time -= _times.Deal;
            var turn = _times.Think + _times.Bet;
            if (time < turn * _players.Count)
            {
                var active = Math.Min(_players.Count - 1, (int)(time / turn));
                var inTurn = time - active * turn;
                if (seat != active)
                {
                    return Moment(seat, SeatAct.Watch, inTurn / turn, _players[active].Who, variant, seat < active);
                }

                return inTurn < _times.Think
                    ? Moment(seat, SeatAct.Think, inTurn / _times.Think, null, variant, false)
                    : Moment(seat, SeatAct.Bet, (inTurn - _times.Think) / _times.Bet, null, variant, true);
            }

            time -= turn * _players.Count;
            if (time < _times.Reveal)
            {
                return Moment(seat, SeatAct.Reveal, time / _times.Reveal, null, variant, true);
            }

            time -= _times.Reveal;
            var winner = _winner < _players.Count ? _players[_winner].Who : null;
            if (time < _times.Result)
            {
                return Moment(seat, seat == _winner ? SeatAct.Win : SeatAct.Lose, time / _times.Result, winner, variant, true);
            }

            return new SeatMoment(SeatAct.Rest, Math.Min(1f, (time - _times.Result) / _times.Rest), null, variant, false, false);
        }

        /// <summary>Bu elin kazananı; masa (kasa) kazandıysa <c>null</c>.</summary>
        public object Winner => _winner < _players.Count ? _players[_winner].Who : null;

        private static SeatMoment Moment(int seat, SeatAct act, float progress, object focus, int variant, bool hasBet) =>
            seat < 0
                ? new SeatMoment(SeatAct.Watch, progress, focus, variant, false, false)
                : new SeatMoment(act, progress, focus, variant, true, hasBet);

        private void Begin(double now)
        {
            _players.Clear();
            _players.AddRange(_members);
            foreach (var player in _players)
            {
                player.Variant = _random.Next(0, 1000);
            }

            // Tek başınaysa yarı yarıya kasa kazanır; kalabalıkta masadan biri.
            _winner = _players.Count == 1 ? _random.Next(0, 2) : _random.Next(0, Math.Max(1, _players.Count));
            _start = now;
            _end = now + _times.Total(_players.Count);
        }

        private sealed class Member
        {
            public readonly object Who;
            public readonly float Angle;
            public int Variant;

            public Member(object who, float angle)
            {
                Who = who;
                Angle = angle;
            }
        }
    }
}
