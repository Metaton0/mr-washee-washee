using System;
using MrWashee.Shared;

namespace MrWashee.Customers
{
    /// <summary>
    /// Arkaya bakmak isteyen polisin turu (#164, öneri), düz C#, yalnızca host: tezgahta ister, izin süresini bekler, gazinodaki
    /// durakları gezer, perdeye döner (odayı bulamadıysa tezgaha), çıkar. Ne gördüğüne <see cref="IInspectionSite"/> karar verir; yürütmeyi director yapar.
    /// </summary>
    public sealed class InspectionTour
    {
        private enum Phase
        {
            None,
            Arriving,
            Asked,
            Walking,
            Looking,
            Returning,
        }

        /// <summary>Durağa bu sürede varamazsa olduğu yerden bakar (yolu kapanmış olabilir).</summary>
        private const float MaxWalkSeconds = 25f;

        private readonly CustomerFlow _flow;
        private readonly IInspectionSite _site;
        private Phase _phase;
        private int _customerId;
        private int _index;
        private float _timer;
        private bool _looked;

        public InspectionTour(CustomerFlow flow, IInspectionSite site)
        {
            _flow = flow ?? throw new ArgumentNullException(nameof(flow));
            _site = site ?? throw new ArgumentNullException(nameof(site));
        }

        /// <summary>Polis konuştu: müşteri numarası, cümle anahtarı.</summary>
        public event Action<int, string> Said;

        /// <summary>Polis istedi ve henüz çıkmadı.</summary>
        public bool Active => _phase >= Phase.Asked;

        /// <summary>Şu an durakta bakıyor mu; bakılan durak.</summary>
        public bool TryGetLook(out int customerId, out int point)
        {
            customerId = _customerId;
            point = _index;
            return _phase == Phase.Looking;
        }

        /// <summary>Bu polis arkaya bakacak. Zaten tur varsa yok sayılır.</summary>
        public void Watch(int customerId)
        {
            if (_phase != Phase.None)
            {
                return;
            }

            _customerId = customerId;
            Enter(Phase.Arriving);
        }

        /// <summary>Gün bitti: tur yarıda kalır.</summary>
        public void Stop()
        {
            var wasActive = Active;
            _phase = Phase.None;
            if (wasActive)
            {
                _site.Cancel();
            }
        }

        public void Tick(float deltaTime)
        {
            if (_phase == Phase.None)
            {
                return;
            }

            var customer = _flow.Get(_customerId);
            if (customer == null || customer.State == CustomerState.Leaving || customer.State == CustomerState.Gone)
            {
                Stop();
                return;
            }

            switch (_phase)
            {
                case Phase.Arriving:
                    TickArriving(customer, deltaTime);
                    break;
                case Phase.Asked:
                    _timer += deltaTime;
                    if (_site.MayEnter(_timer))
                    {
                        Visit(customer, 0);
                    }

                    break;
                case Phase.Walking:
                    _timer += deltaTime;
                    if (customer.AtTarget || _timer >= MaxWalkSeconds)
                    {
                        Enter(Phase.Looking);
                    }

                    break;
                case Phase.Looking:
                    TickLooking(customer, deltaTime);
                    break;
                case Phase.Returning:
                    _timer += deltaTime;
                    if (customer.AtTarget || _timer >= MaxWalkSeconds)
                    {
                        _phase = Phase.None;
                        _site.Finish();
                        _flow.EndInspection(customer);
                    }

                    break;
            }
        }

        private void TickArriving(Customer customer, float deltaTime)
        {
            var waiting = _flow.WaitingCustomer;
            var atMachine = customer.State == CustomerState.AtDestination && customer.MachineSlot >= 0; // Yıkarken sandalyede oturuyor olabilir.
            if (!atMachine && (waiting == null || waiting.Id != customer.Id))
            {
                if (customer.State == CustomerState.AtDestination)
                {
                    _phase = Phase.None; // Gazinoya alındı: zaten her şeyi gördü.
                }

                return;
            }

            _timer += deltaTime;
            if (_timer < _site.AskDelaySeconds)
            {
                return;
            }

            _flow.BeginInspection(customer);
            Enter(Phase.Asked);
            Said?.Invoke(_customerId, _site.Ask());
        }

        private void TickLooking(Customer customer, float deltaTime)
        {
            _timer += deltaTime;
            if (!_looked && _timer >= _site.LookSeconds * 0.4f)
            {
                _looked = true;
                Said?.Invoke(_customerId, _site.Look(_index));
            }

            if (_timer >= _site.LookSeconds)
            {
                Visit(customer, _index + 1);
            }
        }

        private void Visit(Customer customer, int index)
        {
            if (index < _site.PointCount)
            {
                _index = index;
                Enter(Phase.Walking);
                _flow.SendInspector(customer, new CustomerTarget(CustomerTargetKind.Inspection, index));
                return;
            }

            Enter(Phase.Returning);
            Said?.Invoke(_customerId, _site.Verdict());
            _flow.SendInspector(customer, new CustomerTarget(_site.StayedOutside ? CustomerTargetKind.CounterSide : CustomerTargetKind.Curtain, 0));
        }

        private void Enter(Phase phase)
        {
            _phase = phase;
            _timer = 0f;
            _looked = false;
        }
    }
}
