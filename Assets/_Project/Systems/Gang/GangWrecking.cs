using System;
using System.Collections.Generic;
using MrWashee.Shared;

namespace MrWashee.Gang
{
    /// <summary>Makine devirme sayıları (düz C#). Değerler <c>GangConfig</c>'ten gelir (öneri, docs/11 "Çete").</summary>
    public readonly struct GangWreckSettings
    {
        public GangWreckSettings(float firstKnockDelaySeconds, float knockIntervalSeconds, int maxKnocksPerFight, float jobTimeoutSeconds)
        {
            FirstKnockDelaySeconds = Math.Max(0f, firstKnockDelaySeconds);
            KnockIntervalSeconds = Math.Max(0f, knockIntervalSeconds);
            MaxKnocksPerFight = Math.Max(0, maxKnocksPerFight);
            JobTimeoutSeconds = Math.Max(1f, jobTimeoutSeconds);
        }

        /// <summary>Kavga başladıktan kaç sn sonra ilk makine hedeflenir.</summary>
        public float FirstKnockDelaySeconds { get; }

        /// <summary>Bir devirmeden (ya da vazgeçmeden) sonra sıradakine kadar bekleme (sn).</summary>
        public float KnockIntervalSeconds { get; }

        /// <summary>Bir kavgada en fazla kaç makine devrilir. 0 = hiç.</summary>
        public int MaxKnocksPerFight { get; }

        /// <summary>Görevi alan çeteci bu sürede makineye varamazsa (dövülüyor, yolu kapalı) görev bırakılır (sn).</summary>
        public float JobTimeoutSeconds { get; }
    }

    /// <summary>
    /// Çete kavgasında makine devirme (docs/11 "Çete": makineleri devirebilirler, her devrilen makine bozuk olur →
    /// çamaşırhanecinin işi). Düz C#, yalnızca host. Kavga sürerken aralıklarla bir "devirme görevi" açar: ilk isteyen
    /// çeteci (<see cref="TryTakeJob"/>) hedef makineye yürür ve varınca <see cref="Knock"/> der. Makinenin bozulması
    /// <see cref="IKnockableMachines"/>'in (Machines) işidir.
    /// </summary>
    public sealed class GangWrecking : IDisposable
    {
        private readonly GangWreckSettings _settings;
        private readonly List<IDisposable> _subscriptions = new List<IDisposable>();
        private bool _active;
        private float _timer;
        private int _knocked;
        private int _jobMachine = -1;
        private int _jobOwner;
        private float _jobAge;

        public GangWrecking(GangWreckSettings settings, EventBus bus)
        {
            if (bus == null)
            {
                throw new ArgumentNullException(nameof(bus));
            }

            _settings = settings;
            _subscriptions.Add(bus.Subscribe<GangFightStarted>(_ => Begin()));
            _subscriptions.Add(bus.Subscribe<GangResolved>(_ => Stop()));
            _subscriptions.Add(bus.Subscribe<DayEnded>(_ => Stop()));
        }

        /// <summary>Devrilecek makineler (oturum bağlar). Yoksa devirme olmaz.</summary>
        public IKnockableMachines Machines { get; set; }

        /// <summary>Bu kavgada devrilen makine sayısı.</summary>
        public int KnockedCount => _knocked;

        /// <summary>Açık devirme görevi var mı (bir çeteci alabilir ya da almış)?</summary>
        public bool HasJob => _jobMachine >= 0;

        /// <summary>Görevin hedef makinesi; görev yoksa -1.</summary>
        public int JobMachine => _jobMachine;

        /// <summary>Host: zamanı ilerletir.</summary>
        public void Tick(float deltaSeconds)
        {
            if (!_active || !(deltaSeconds > 0f))
            {
                return;
            }

            if (HasJob)
            {
                _jobAge += deltaSeconds;
                if (_jobAge >= _settings.JobTimeoutSeconds || Machines == null || !Machines.IsWorking(_jobMachine))
                {
                    ClearJob();
                }

                return;
            }

            if (_knocked >= _settings.MaxKnocksPerFight || Machines == null)
            {
                return;
            }

            _timer -= deltaSeconds;
            if (_timer > 0f)
            {
                return;
            }

            if (TryPickMachine(out var machine))
            {
                _jobMachine = machine;
                _jobOwner = 0;
                _jobAge = 0f;
            }
            else
            {
                _timer = _settings.KnockIntervalSeconds; // Çalışan makine yok: sonra yine bak.
            }
        }

        /// <summary>
        /// Host: çeteci devirme görevini ister. Görev açıksa ve başkası almadıysa (ya da zaten onundaysa) hedef makineyi verir.
        /// </summary>
        public bool TryTakeJob(int memberId, out int machineIndex)
        {
            machineIndex = -1;
            if (!_active || !HasJob || memberId == 0 || (_jobOwner != 0 && _jobOwner != memberId))
            {
                return false;
            }

            _jobOwner = memberId;
            machineIndex = _jobMachine;
            return true;
        }

        /// <summary>Host: görevi alan çeteci makineye vardı, devirir. Makine devrildiyse <c>true</c>.</summary>
        public bool Knock(int memberId)
        {
            if (!_active || !HasJob || memberId == 0 || _jobOwner != memberId)
            {
                return false;
            }

            var knocked = Machines != null && Machines.TryKnockOver(_jobMachine);
            if (knocked)
            {
                _knocked++;
            }

            ClearJob();
            return knocked;
        }

        /// <summary>Host: çeteci görevi bırakır (dışarı atıldı, kayboldu).</summary>
        public void Release(int memberId)
        {
            if (HasJob && memberId != 0 && _jobOwner == memberId)
            {
                ClearJob();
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

        private void Begin()
        {
            _active = true;
            _knocked = 0;
            _timer = _settings.FirstKnockDelaySeconds;
            _jobMachine = -1;
            _jobOwner = 0;
        }

        private void Stop()
        {
            _active = false;
            _jobMachine = -1;
            _jobOwner = 0;
        }

        private void ClearJob()
        {
            _jobMachine = -1;
            _jobOwner = 0;
            _jobAge = 0f;
            _timer = _settings.KnockIntervalSeconds;
        }

        /// <summary>
        /// Öneri: çalışan makinelerden boşta olanı yıkayana tercih eder (müşterisi olan makine en son); aynıysa sıra
        /// numarası küçük olan.
        /// </summary>
        private bool TryPickMachine(out int machine)
        {
            machine = -1;
            for (var i = 0; i < Machines.Count; i++)
            {
                if (!Machines.IsWorking(i))
                {
                    continue;
                }

                if (Machines.IsFree(i))
                {
                    machine = i;
                    return true;
                }

                if (machine < 0)
                {
                    machine = i;
                }
            }

            return machine >= 0;
        }
    }
}
