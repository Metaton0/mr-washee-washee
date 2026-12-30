using System;
using System.Collections.Generic;
using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>
    /// Hedeflerin dünya konumu: tezgah önündeki sıra, makine önü, masa koltukları, sokak. Venue yer işaretlerinden
    /// kurulur (<c>CustomerDirector</c>); hesap düz C#.
    /// </summary>
    public sealed class CustomerSpots
    {
        private readonly Pose _counter;
        private readonly float _queueSpacing;
        private readonly int _queueRow;
        private readonly float _queueRowGap;
        private readonly List<Vector3> _machines = new List<Vector3>();
        private readonly List<Vector3> _machineFacings = new List<Vector3>();
        private readonly List<Vector3> _machineFronts = new List<Vector3>();
        private readonly List<Vector3> _seats = new List<Vector3>();
        private const float SameTable = 0.6f; // kırılan masanın yeri ile masa noktası arasındaki en büyük fark (m)
        private readonly List<Vector3> _brokenTables = new List<Vector3>();
        private readonly HashSet<int> _lostChairs = new HashSet<int>();
        private readonly List<Vector3> _seatTables = new List<Vector3>();
        private readonly List<Pose> _chairs = new List<Pose>();
        private readonly List<Pose> _stools = new List<Pose>();

        /// <param name="counter">Tezgahın müşteri tarafı (<c>CounterCustomer</c>); ileri yönü işçiye bakar.</param>
        /// <param name="door">Giriş kapısı (<c>EntranceDoor</c>); ileri yönü içeri bakar.</param>
        /// <param name="queueRow">Sıra bu kadar kişide bir geri kıvrılır.</param>
        /// <param name="queueRowGap">Kıvrılan sıranın öndekine uzaklığı (m), tezgahın sağına doğru.</param>
        public CustomerSpots(Pose counter, float queueSpacing, Pose door, float streetDistance, int queueRow = int.MaxValue,
            float queueRowGap = 0f)
        {
            _counter = counter;
            _queueSpacing = Math.Max(0.1f, queueSpacing);
            _queueRow = Math.Max(1, queueRow);
            _queueRowGap = queueRowGap;
            Street = door.position - Flat(door.forward) * streetDistance;
        }

        /// <summary>Kapı dışı: doğma ve çıkış noktası.</summary>
        public Vector3 Street { get; }

        /// <summary>Host: kırılan masa ya da müşterinin altındaki sandalye oturma pozunu sonlandırır.</summary>
        public void OnFurnitureBroken(PropBroken prop, int? occupant)
        {
            if (prop.TypeId == "casino_table")
            {
                _brokenTables.Add(prop.Position);
            }
            else if (prop.TypeId == "chair" && occupant.HasValue)
            {
                _lostChairs.Add(occupant.Value);
            }
        }

        /// <summary>Müşteri başka yere geçti: kırılan sandalyesi artık onun değil.</summary>
        public void ForgetChair(int customerId) => _lostChairs.Remove(customerId);

        /// <summary>Gün başında eşyalar tamir edilir.</summary>
        public void ResetFurniture()
        {
            _brokenTables.Clear();
            _lostChairs.Clear();
        }

        /// <summary>Oturma pozu için masa ve müşterinin sandalyesi sağlam mı?</summary>
        public bool CanSit(int customerId, Vector3 table) =>
            !_lostChairs.Contains(customerId) && !IsBroken(table);

        /// <summary>Bu yerdeki masa bugün kırıldı mı?</summary>
        public bool IsBroken(Vector3 table)
        {
            foreach (var broken in _brokenTables)
            {
                if (new Vector2(broken.x - table.x, broken.z - table.z).sqrMagnitude < SameTable * SameTable)
                {
                    return true;
                }
            }

            return false;
        }

        public int MachineCount => _machines.Count;

        public int SeatCount => _seats.Count;

        /// <summary>Perde önü (<c>CurtainPassage</c>, çamaşırhane tarafı). Kurulmadıysa tezgah.</summary>
        public Vector3 Curtain { get; private set; }

        /// <summary>Perde geçidi; ısrarcı <paramref name="standOff"/> m önünde (çamaşırhane tarafında) durur.</summary>
        /// <param name="inside">Yanlışlıkla giren müşterinin perdenin arkasında durduğu uzaklık (m).</param>
        public void SetCurtain(Pose passage, float standOff, float inside = 0f)
        {
            _curtainFacing = Flat(passage.forward);
            Curtain = passage.position - _curtainFacing * standOff;
            InsideCurtain = passage.position + _curtainFacing * inside;
            _hasCurtain = true;
        }

        /// <summary>Perdenin hemen arkası (gazino tarafı).</summary>
        public Vector3 InsideCurtain { get; private set; }

        public int ChairCount => _chairs.Count;

        public int StoolCount => _stools.Count;

        /// <summary>Bekleme sandalyesi: minderin zemindeki izdüşümü, ileri yönü oturanın baktığı yön.</summary>
        public void AddChair(Pose seat) => _chairs.Add(seat);

        /// <summary>Bar taburesi; ileri yönü tezgaha bakar.</summary>
        public void AddStool(Pose seat) => _stools.Add(seat);

        /// <summary>Oturmak için sandalyeye / tabureye ne kadar yaklaşılır (m); eşya NavMesh'te engel olduğu için gövde oradan kayar.</summary>
        public float RestStandOff { get; set; } = 0.65f;

        /// <summary>Hedef bir sandalye ya da tabureyse oturulacak yer.</summary>
        public bool TryGetRest(CustomerTarget target, out Pose seat)
        {
            var list = target.Kind == CustomerTargetKind.WaitingChair ? _chairs : target.Kind == CustomerTargetKind.BarStool ? _stools : null;
            var ok = list != null && target.Index >= 0 && target.Index < list.Count;
            seat = ok ? list[target.Index] : default;
            return ok;
        }

        /// <summary>İzin bekleyen polisin tezgaha göre yana uzaklığı (m).</summary>
        public float InspectorSide { get; set; }

        /// <summary>Gazino turunun durakları (Alarm verir).</summary>
        public Func<int, Vector3> InspectionPoint { get; set; }

        private bool _hasCurtain;
        private Vector3 _curtainFacing;

        /// <summary>
        /// Makine yeri (<c>MachineSlot_N</c>); müşteri merkezinden <paramref name="standOff"/> m önde durur, elleri merkezden
        /// <paramref name="frontOffset"/> m öndeki yüzünde çalışır.
        /// </summary>
        public void AddMachine(Pose slot, float standOff, float frontOffset = 0f)
        {
            var front = Flat(slot.forward);
            _machines.Add(slot.position + front * standOff);
            _machineFacings.Add(-front);
            _machineFronts.Add(slot.position + front * frontOffset);
        }

        /// <summary>Makinenin ön yüzünün zemindeki ortası.</summary>
        public Vector3 MachineFront(int index) => Pick(_machineFronts, index);

        /// <summary>Masa (<c>TableSlot_N</c>) ve çevresindeki koltuklar.</summary>
        public void AddTable(Vector3 table, IReadOnlyList<Vector3> seatOffsets)
        {
            if (seatOffsets == null)
            {
                return;
            }

            foreach (var offset in seatOffsets)
            {
                _seats.Add(table + offset);
                _seatTables.Add(table);
            }
        }

        /// <summary>Tezgahın yanı (sıranın başının <paramref name="offset"/> m sağı): sepetli sıraya girmeden burada durur.</summary>
        public Vector3 CounterSide(float offset) => _counter.position + Flat(_counter.right) * offset;

        /// <summary>Tezgahta duranın baktığı yön (tezgaha).</summary>
        public Vector3 CounterFacing => Flat(_counter.forward);

        /// <summary>
        /// Tezgahın yanında duranın önündeki tezgah üstü: <paramref name="reach"/>.y zeminden yukarı, .x öne (m).
        /// </summary>
        public Vector3 CounterTop(float sideOffset, Vector2 reach) =>
            CounterSide(sideOffset) + CounterFacing * reach.x + Vector3.up * reach.y;

        /// <summary>Koltuğun ait olduğu masanın merkezi (müşteri oturunca ona döner). Koltuk yoksa <c>false</c>.</summary>
        public bool TryGetSeatTable(int seatIndex, out Vector3 table)
        {
            var ok = seatIndex >= 0 && seatIndex < _seatTables.Count;
            table = ok ? _seatTables[seatIndex] : default;
            return ok;
        }

        /// <summary>
        /// Oturanın yeri: masanın koltuk tarafındaki kenarından <paramref name="gap"/> m uzakta, kenarın ortasında. Herkes masaya
        /// aynı uzaklıkta oturur.
        /// </summary>
        /// <param name="halfSize">Masanın yarı boyu (x, z; m).</param>
        public static Vector3 SitSpot(Vector3 seat, Vector3 table, Vector2 halfSize, float gap)
        {
            var side = seat - table;
            return Mathf.Abs(side.x) > Mathf.Abs(side.z)
                ? table + Vector3.right * (Mathf.Sign(side.x) * (halfSize.x + gap))
                : table + Vector3.forward * (Mathf.Sign(side.z) * (halfSize.y + gap));
        }

        /// <summary>
        /// Sıranın <paramref name="index"/>. yeri: 0 tezgah, arkası tezgahın ters yönünde uzar. Satır dolunca yanında geri kıvrılır
        /// (kimse bir adımdan fazla yürümez). Kıvrılan satırlar tezgaha kadar gelmez: orada sepetli ve izin bekleyen polis durur.
        /// </summary>
        public Vector3 QueueSlot(int index)
        {
            var row = 0;
            var column = Math.Max(0, index);
            if (column >= _queueRow)
            {
                var length = Math.Max(1, _queueRow - 1);
                var step = (column - _queueRow) % length;
                row = 1 + (column - _queueRow) / length;
                column = row % 2 == 1 ? _queueRow - 1 - step : _queueRow - length + step;
            }

            return _counter.position - Flat(_counter.forward) * (_queueSpacing * column) + Flat(_counter.right) * (_queueRowGap * row);
        }

        /// <summary>
        /// Hedefe varanın bakacağı yön: tezgah, sırada önündeki kişi, makine ya da perde. <c>null</c>: belirli bir yön yok (masada
        /// oturan masaya, teftişteki polis incelediği yere ayrıca döner).
        /// </summary>
        public Vector3? FacingOf(CustomerTarget target)
        {
            switch (target.Kind)
            {
                case CustomerTargetKind.QueueSlot:
                    return target.Index <= 0 ? Flat(_counter.forward) : (QueueSlot(target.Index - 1) - QueueSlot(target.Index)).normalized;
                case CustomerTargetKind.CounterSide:
                    return Flat(_counter.forward);
                case CustomerTargetKind.Machine:
                    return target.Index >= 0 && target.Index < _machineFacings.Count ? _machineFacings[target.Index] : (Vector3?)null;
                case CustomerTargetKind.Curtain:
                case CustomerTargetKind.InsideCurtain:
                    return _hasCurtain ? _curtainFacing : Flat(_counter.forward);
                default:
                    return TryGetRest(target, out var seat) ? Flat(seat.forward) : (Vector3?)null;
            }
        }

        public Vector3 PositionOf(CustomerTarget target)
        {
            switch (target.Kind)
            {
                case CustomerTargetKind.QueueSlot:
                    return QueueSlot(target.Index);
                case CustomerTargetKind.Machine:
                    return Pick(_machines, target.Index);
                case CustomerTargetKind.Seat:
                    return Pick(_seats, target.Index);
                case CustomerTargetKind.Curtain:
                    return _hasCurtain ? Curtain : QueueSlot(0);
                case CustomerTargetKind.CounterSide:
                    return CounterSide(InspectorSide);
                case CustomerTargetKind.Inspection:
                    return InspectionPoint != null ? InspectionPoint(target.Index) : QueueSlot(0);
                case CustomerTargetKind.InsideCurtain:
                    return _hasCurtain ? InsideCurtain : QueueSlot(0);
                case CustomerTargetKind.WaitingChair:
                    // Sandalyeye önünden, tabureye arkasından yanaşılır.
                    return TryGetRest(target, out var chair) ? chair.position + Flat(chair.forward) * RestStandOff : Street;
                case CustomerTargetKind.BarStool:
                    return TryGetRest(target, out var stool) ? stool.position - Flat(stool.forward) * RestStandOff : Street;
                default:
                    return Street;
            }
        }

        private Vector3 Pick(List<Vector3> list, int index) =>
            index >= 0 && index < list.Count ? list[index] : Street;

        private static Vector3 Flat(Vector3 direction)
        {
            direction.y = 0f;
            return direction.sqrMagnitude > 0f ? direction.normalized : Vector3.forward;
        }
    }
}
