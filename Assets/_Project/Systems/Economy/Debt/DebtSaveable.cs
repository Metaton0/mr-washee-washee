using System;
using MrWashee.Shared;
using Newtonsoft.Json.Linq;

namespace MrWashee.Economy
{
    /// <summary>
    /// Kayıt: <c>state.debt = { announced, index, carry, strikes, lost, penalty, penaltyUntil }</c> (docs/28, saveVersion 3).
    /// Tutar ve gün yazılmaz, kurallardan hesaplanır; yaptırım sabit metin id'siyle durur (<c>room_locked</c>, <c>machine_seized</c>).
    /// </summary>
    public sealed class DebtSaveable : ISaveable
    {
        public const string RoomLocked = "room_locked";
        public const string MachineSeized = "machine_seized";

        private readonly MafiaDebt _debt;

        public DebtSaveable(MafiaDebt debt)
        {
            _debt = debt ?? throw new ArgumentNullException(nameof(debt));
        }

        public string SaveKey => "debt";

        public object Capture() => new JObject
        {
            ["announced"] = _debt.Announced,
            ["index"] = _debt.DueIndex,
            ["carry"] = _debt.Carry,
            ["strikes"] = _debt.Strikes,
            ["lost"] = _debt.Lost,
            ["penalty"] = PenaltyId(_debt.Penalty),
            ["penaltyUntil"] = _debt.PenaltyUntilDay
        };

        public void Restore(JToken state)
        {
            if (state == null || state.Type != JTokenType.Object)
            {
                _debt.Restore(false, 0, 0, 0, false, MafiaPenaltyKind.None, 0);
                return;
            }

            _debt.Restore(Bool(state["announced"]), Int(state["index"]), Int(state["carry"]), Int(state["strikes"]),
                Bool(state["lost"]), PenaltyKind(state["penalty"]?.Type == JTokenType.String ? (string)state["penalty"] : null),
                Int(state["penaltyUntil"]));
        }

        public static string PenaltyId(MafiaPenaltyKind kind)
        {
            switch (kind)
            {
                case MafiaPenaltyKind.RoomLocked:
                    return RoomLocked;
                case MafiaPenaltyKind.MachineSeized:
                    return MachineSeized;
                default:
                    return string.Empty;
            }
        }

        public static MafiaPenaltyKind PenaltyKind(string id)
        {
            switch (id)
            {
                case RoomLocked:
                    return MafiaPenaltyKind.RoomLocked;
                case MachineSeized:
                    return MafiaPenaltyKind.MachineSeized;
                default:
                    return MafiaPenaltyKind.None;
            }
        }

        private static int Int(JToken token) => token != null && token.Type == JTokenType.Integer ? (int)token : 0;

        private static bool Bool(JToken token) => token != null && token.Type == JTokenType.Boolean && (bool)token;
    }
}
