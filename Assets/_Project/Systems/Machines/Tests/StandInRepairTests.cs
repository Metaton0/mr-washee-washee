using System;
using System.Collections.Generic;
using MrWashee.Economy;
using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Machines.Tests
{
    /// <summary>docs/10 boş rol: çamaşırhanecinin yerine geçen barmen tamiri ×1,5 sürede yapar (#133).</summary>
    public sealed class StandInRepairTests
    {
        private const float Repair = 8f;
        private static readonly PlayerId Worker = new PlayerId(1);
        private static readonly PlayerId Bartender = new PlayerId(2);

        private EventBus _bus;
        private LaundromatMachines _machines;

        [SetUp]
        public void SetUp()
        {
            _bus = new EventBus();
            _machines = new LaundromatMachines(new MachineRules(3, 2, 60f, 0f, Repair, 25), _bus, new Treasury(0, _bus, isAuthority: true),
                isAuthority: true, new Random(1));
            _bus.Publish(new DayStarted(1));
        }

        [TearDown]
        public void TearDown() => _machines.Dispose();

        [Test]
        public void RepairScale_LaundromatIsNormal_BartenderStandInSlower_NoRolesNormal()
        {
            var roles = new Roles().Set(Worker, RoleId.Laundromat).Set(Bartender, RoleId.Bartender);

            Assert.AreEqual(1f, MachineRoles.RepairScale(roles, Worker, 1.5f));
            Assert.AreEqual(1.5f, MachineRoles.RepairScale(roles, Bartender, 1.5f));
            Assert.AreEqual(1f, MachineRoles.RepairScale(null, Bartender, 1.5f), "Rol servisi yoksa (deneme) herkes normal hızda.");
        }

        [Test]
        public void StandInRepair_TakesLonger()
        {
            Assert.IsTrue(_machines.TryStartRepair(0, Bartender, 1.5f));
            _machines.Tick(Repair);
            Assert.AreEqual(MachineStatus.Repairing, _machines.GetStatus(0), "8 sn yetmez, 12 sn sürer.");
            _machines.Tick(Repair * 0.5f);
            Assert.AreEqual(MachineStatus.Idle, _machines.GetStatus(0));
        }

        [Test]
        public void NormalRepair_TakesRepairSeconds()
        {
            Assert.IsTrue(_machines.TryStartRepair(1, Worker));
            _machines.Tick(Repair);
            Assert.AreEqual(MachineStatus.Idle, _machines.GetStatus(1));
        }

        [Test]
        public void Repairer_IsKnown_OnlyWhileRepairing()
        {
            Assert.IsNull(_machines.GetRepairer(0));
            _machines.TryStartRepair(0, Bartender);
            Assert.AreEqual(Bartender, _machines.GetRepairer(0));
            Assert.IsNull(_machines.GetRepairer(1));
            _machines.Tick(Repair);
            Assert.IsNull(_machines.GetRepairer(0));
        }

        private sealed class Roles : IRoleService
        {
            private readonly Dictionary<PlayerId, RoleId> _roles = new Dictionary<PlayerId, RoleId>();

            public Roles Set(PlayerId player, RoleId role)
            {
                _roles[player] = role;
                return this;
            }

            public RoleId GetRole(PlayerId player) => _roles.TryGetValue(player, out var role) ? role : RoleId.None;

            public bool TryGetPlayer(RoleId role, out PlayerId player)
            {
                foreach (var pair in _roles)
                {
                    if (pair.Value == role)
                    {
                        player = pair.Key;
                        return true;
                    }
                }

                player = default;
                return false;
            }

            public IReadOnlyList<RoleId> EmptyRoles => Array.Empty<RoleId>();

            public bool CanActAs(PlayerId player, RoleId role) => GetRole(player) == role || GetRole(player) == RoleId.Bartender;
        }
    }
}
