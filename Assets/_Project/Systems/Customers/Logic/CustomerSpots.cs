using System;
using System.Collections.Generic;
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
        private readonly List<Vector3> _machines = new List<Vector3>();
        private readonly List<Vector3> _seats = new List<Vector3>();
        private readonly List<Vector3> _seatTables = new List<Vector3>();

        /// <param name="counter">Tezgahın müşteri tarafı (<c>CounterCustomer</c>); ileri yönü işçiye bakar.</param>
        /// <param name="door">Giriş kapısı (<c>EntranceDoor</c>); ileri yönü içeri bakar.</param>
        public CustomerSpots(Pose counter, float queueSpacing, Pose door, float streetDistance)
        {
            _counter = counter;
            _queueSpacing = Math.Max(0.1f, queueSpacing);
            Street = door.position - Flat(door.forward) * streetDistance;
        }

        /// <summary>Kapı dışı: doğma ve çıkış noktası.</summary>
        public Vector3 Street { get; }

        public int MachineCount => _machines.Count;

        public int SeatCount => _seats.Count;

        /// <summary>Perde önü (<c>CurtainPassage</c>, çamaşırhane tarafı). Kurulmadıysa tezgah.</summary>
        public Vector3 Curtain { get; private set; }

        /// <summary>Perde geçidi; ısrarcı <paramref name="standOff"/> m önünde (çamaşırhane tarafında) durur.</summary>
        public void SetCurtain(Pose passage, float standOff)
        {
            Curtain = passage.position - Flat(passage.forward) * standOff;
            _hasCurtain = true;
        }

        /// <summary>İzin bekleyen polisin tezgaha göre yana uzaklığı (m).</summary>
        public float InspectorSide { get; set; }

        /// <summary>Gazino turunun durakları (Alarm verir).</summary>
        public Func<int, Vector3> InspectionPoint { get; set; }

        private bool _hasCurtain;

        /// <summary>Makine yeri (<c>MachineSlot_N</c>); müşteri ön yüzünde <paramref name="standOff"/> m durur.</summary>
        public void AddMachine(Pose slot, float standOff) => _machines.Add(slot.position + Flat(slot.forward) * standOff);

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
        /// <summary>Koltuğun ait olduğu masanın merkezi (müşteri oturunca ona döner). Koltuk yoksa <c>false</c>.</summary>
        public bool TryGetSeatTable(int seatIndex, out Vector3 table)
        {
            var ok = seatIndex >= 0 && seatIndex < _seatTables.Count;
            table = ok ? _seatTables[seatIndex] : default;
            return ok;
        }

        /// <summary>Sıranın <paramref name="index"/>. yeri: 0 tezgah, arkası tezgahın ters yönünde uzar.</summary>
        public Vector3 QueueSlot(int index) => _counter.position - Flat(_counter.forward) * (_queueSpacing * Math.Max(0, index));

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
