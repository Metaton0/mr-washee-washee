using System;
using MrWashee.Characters;
using UnityEngine;

namespace MrWashee.Customers
{
    /// <summary>Ayaktaki müşterinin işi (ağda bayt olarak gider).</summary>
    public enum StandAct : byte
    {
        None = 0,

        /// <summary>Makinenin kapağında ve düğmelerinde çalışır.</summary>
        Machine = 1,

        /// <summary>Sepeti iki eliyle taşır (sepetli NPC).</summary>
        CarryBasket = 2,

        /// <summary>Sepeti tezgaha koyar.</summary>
        PutBasket = 3,

        /// <summary>Bekleme sandalyesinde oturur.</summary>
        SitChair = 4,

        /// <summary>Makinesinin önünde yere oturur.</summary>
        SitFloor = 5,

        /// <summary>Bar taburesinde içkisini içer.</summary>
        SitStool = 6
    }

    public static class StandActs
    {
        /// <summary>Oturarak yapılan iş mi?</summary>
        public static bool Sits(this StandAct act) => act == StandAct.SitChair || act == StandAct.SitFloor || act == StandAct.SitStool;
    }

    /// <summary>
    /// Ayaktaki müşterinin o anı; yerler kişiye göre (x sağ, y yukarı, z öne). Paylar 0-1: geçişler onlarla yumuşar.
    /// </summary>
    public struct StandMoment
    {
        public StandAct Act;

        /// <summary>İşe başlayalı geçen süre (sn).</summary>
        public float Seconds;

        /// <summary>Makinenin ön yüzünün zemindeki ortası ya da sepetin tezgahta duracağı yer.</summary>
        public Vector3 Spot;

        /// <summary>Sağ omuz; sol aynalanır.</summary>
        public Vector3 Shoulder;

        public bool Laundry;
        public bool Bag;

        /// <summary>Makinede bir elini boşaltma payı.</summary>
        public float Work;

        /// <summary>Sepetin elden tezgaha geçiş payı.</summary>
        public float Put;

        /// <summary>Tezgahın altına bakma payı: eldekiler tezgaha konur.</summary>
        public float Peek;

        /// <summary>Oturma payı: eldekiler yere konur, eller masaya kalır.</summary>
        public float Seat;
    }

    /// <summary>Ellerin duruşu ve eldekilerin yeri (kişiye göre; köken eşyanın altı, torbada sapı).</summary>
    public struct StandPose
    {
        public SeatActing Hands;
        public bool Left;
        public bool Right;

        /// <summary>Çömelme (m).</summary>
        public float Squat;

        public Vector3 Basket;
        public Vector3 Laundry;

        /// <summary>Torbanın yerdeki yeri; <see cref="BagInHand"/> ise eldedir ve elin son yerine asılır.</summary>
        public Vector3 BagFloor;
        public bool BagInHand;

        /// <summary>El doluyken torba bilekten bu kadar geride, koldan sarkar (m).</summary>
        public float BagOnArm;
    }

    /// <summary>
    /// Ayaktaki müşterinin elleri (#187, düz C#): makinenin kapağına ve düğmesine değer, sepeti ve katlı çamaşırı iki eliyle
    /// taşır, torba elinden sarkar. Sayılar Customer prefab'ında; ölçüler mekandaki makinenin ve tezgahın.
    /// </summary>
    [Serializable]
    public sealed class StandMoves
    {
        [Header("Makine")]
        [Tooltip("Sırayla: kapağa eğilme, düğmeye basma, bekleme (sn).")]
        [SerializeField, Min(0.1f)] private float _doorSeconds = 2.6f;
        [SerializeField, Min(0.1f)] private float _panelSeconds = 2.8f;
        [SerializeField, Min(0f)] private float _waitSeconds = 7f;

        [Tooltip("Ellerin ön yüzdeki yeri (ortadan yana, zeminden yukarı, m): kapakta, düğmede, düğmeye basarken öbür elin dayandığı yer.")]
        [SerializeField] private Vector2 _door = new Vector2(0.12f, 0.6f);
        [SerializeField] private Vector2 _panel = new Vector2(0.17f, 0.82f);
        [SerializeField] private Vector2 _rest = new Vector2(0.17f, 1.1f);

        [Tooltip("Kapağı iterken elin gidip gelmesi (m) ve düğmeye basış sayısı.")]
        [SerializeField, Min(0f)] private float _doorPush = 0.05f;
        [SerializeField, Min(1)] private int _presses = 3;

        [Tooltip("Kapakta çömelme (m) ve öne eğilme (derece); düğmede yalnızca eğilme.")]
        [SerializeField, Min(0f)] private float _doorSquat = 0.3f;
        [SerializeField] private float _doorLean = 14f;
        [SerializeField] private float _panelLean = 9f;

        [Header("Sepet")]
        [Tooltip("Elde taşınan sepetin altının yeri ve kulpunun ona göre yeri (sağ; sol aynalanır), m.")]
        [SerializeField] private Vector3 _basketSpot = new Vector3(0f, 0.66f, 0.41f);
        [SerializeField] private Vector3 _basketHandle = new Vector3(0.265f, 0.37f, 0f);

        [Tooltip("Sepeti tezgaha koyma süresi (sn), önce ne kadar yukarı kalktığı (m) ve öne eğilme (derece).")]
        [SerializeField, Min(0.05f)] private float _putSeconds = 0.9f;
        [SerializeField, Min(0f)] private float _putLift = 0.06f;
        [SerializeField] private float _putLean = 14f;

        [Header("Çamaşır ve torba")]
        [Tooltip("Katlı çamaşırın altının yeri: iki elde, bir el makinedeyken, tezgahın altına bakarken (tezgahın üstü), otururken (yer).")]
        [SerializeField] private Vector3 _laundrySpot = new Vector3(0f, 0.97f, 0.32f);
        [SerializeField] private Vector3 _laundryAside = new Vector3(-0.09f, 0.97f, 0.32f);
        [SerializeField] private Vector3 _laundryOnCounter = new Vector3(-0.36f, 1.06f, 0.66f);
        [SerializeField] private Vector3 _laundryOnFloor = new Vector3(-0.42f, 0f, 0.05f);

        [Tooltip("Çamaşırı alttan tutan elin ortadan yana uzaklığı ve çamaşırın kalınlığı (m).")]
        [SerializeField, Min(0f)] private float _laundryHand = 0.09f;
        [SerializeField, Min(0f)] private float _laundryHeight = 0.16f;

        [Tooltip("Torbayı tutan elin omuza göre yeri: yana, aşağı, öne (m). El doluysa torba bilekten bu kadar geride, koldan sarkar.")]
        [SerializeField] private Vector3 _bagArm = new Vector3(0.09f, 0.43f, 0.03f);
        [SerializeField, Min(0f)] private float _bagOnArm = 0.07f;

        [Tooltip("Oturanın torbasının yerdeki yeri.")]
        [SerializeField] private Vector3 _bagOnFloor = new Vector3(0.42f, 0f, 0.05f);

        [Tooltip("Tezgahın altına bakarken elin tezgahın kenarındaki yeri (sağ; sol aynalanır).")]
        [SerializeField] private Vector3 _counterEdge = new Vector3(0.24f, 1.06f, 0.56f);

        [Header("Oturarak beklerken")]
        [Tooltip("Ellerin dizdeki yeri (sağ; sol aynalanır), m: sandalyede, yerde otururken.")]
        [SerializeField] private Vector3 _lapOnChair = new Vector3(0.13f, 0.62f, 0.3f);
        [SerializeField] private Vector3 _kneeOnFloor = new Vector3(0.14f, 0.47f, 0.33f);

        [Tooltip("Oturarak beklerken öne eğilme (derece): sandalyede, yerde.")]
        [SerializeField] private Vector2 _restLean = new Vector2(4f, 8f);

        [Tooltip("Parmakların kapanması: açık el, sap tutan.")]
        [SerializeField, Range(0f, 1f)] private float _openCurl = 0.1f;
        [SerializeField, Range(0f, 1f)] private float _handleCurl = 0.95f;

        /// <summary>Sepetin tezgaha konması (ya da geri alınması) bu kadar sürer (sn).</summary>
        public float PutSeconds => _putSeconds;

        /// <summary>Makinede bir tur (sn): kapak, düğme, bekleme.</summary>
        public float MachineCycle => _doorSeconds + _panelSeconds + _waitSeconds;

        public StandPose Pose(in StandMoment moment)
        {
            var pose = new StandPose { BagOnArm = _bagOnArm };
            if (moment.Act == StandAct.CarryBasket || moment.Act == StandAct.PutBasket)
            {
                HoldBasket(moment, ref pose);
                return pose;
            }

            var peek = Smooth(moment.Peek);
            pose.BagFloor = _bagOnFloor;
            pose.Laundry = Vector3.Lerp(Vector3.Lerp(Vector3.Lerp(_laundrySpot, _laundryAside, Smooth(moment.Work)), _laundryOnCounter, peek),
                _laundryOnFloor, Smooth(moment.Seat));
            if (moment.Act == StandAct.SitChair || moment.Act == StandAct.SitFloor)
            {
                var floor = moment.Act == StandAct.SitFloor;
                var hand = floor ? _kneeOnFloor : _lapOnChair;
                pose.Left = pose.Right = true;
                pose.Hands.Right = OnTop(hand, moment.Shoulder);
                pose.Hands.Left = OnTop(Mirror(hand), Mirror(moment.Shoulder));
                pose.Hands.Lean = floor ? _restLean.y : _restLean.x;
                return pose;
            }

            if (moment.Seat > 0f)
            {
                return pose;
            }

            HoldThings(moment, peek, ref pose);
            if (moment.Act == StandAct.Machine)
            {
                Work(moment, ref pose);
            }

            return pose;
        }

        private void HoldThings(in StandMoment moment, float peek, ref StandPose pose)
        {
            var left = Mirror(moment.Shoulder);
            pose.BagInHand = moment.Bag;
            if (moment.Laundry)
            {
                pose.Left = true;
                pose.Right = moment.Act != StandAct.Machine;
                pose.Hands.Left = Under(pose.Laundry - Vector3.right * _laundryHand, left);
                pose.Hands.Right = Under(pose.Laundry + Vector3.right * _laundryHand, moment.Shoulder);
            }
            else if (moment.Bag)
            {
                pose.BagOnArm = 0f;
                pose.Left = true;
                pose.Hands.Left = CarryPoses.Grip(left + new Vector3(-_bagArm.x, -_bagArm.y, _bagArm.z), Vector3.forward, false, left, _handleCurl);
            }

            if (moment.Peek <= 0f)
            {
                return;
            }

            // Tezgahın altına bakar: çamaşırı tezgaha koyar, elleri kenarında. Torba elinde kalır.
            var edge = OnTop(_counterEdge, moment.Shoulder);
            pose.Hands.Right = pose.Right ? HandPose.Lerp(pose.Hands.Right, edge, peek) : edge;
            pose.Right = true;
            if (moment.Laundry)
            {
                pose.Hands.Left = HandPose.Lerp(pose.Hands.Left, OnTop(pose.Laundry + Vector3.up * _laundryHeight, left), peek);
            }
            else if (!moment.Bag)
            {
                pose.Left = true;
                pose.Hands.Left = OnTop(Mirror(_counterEdge), left);
            }
        }

        /// <summary>Kapak, düğme, bekleme; sol el doluysa kapağa eğilmez, yalnızca düğmeye basar.</summary>
        private void Work(in StandMoment moment, ref StandPose pose)
        {
            var time = Mathf.Repeat(moment.Seconds, MachineCycle);
            var left = Mirror(moment.Shoulder);
            var free = !pose.Left;
            if (time < _doorSeconds && free)
            {
                var push = (1f - Mathf.Cos(time / _doorSeconds * Mathf.PI * 4f)) * 0.5f * _doorPush - _doorPush;
                pose.Squat = _doorSquat;
                pose.Hands.Lean = _doorLean;
                pose.Left = pose.Right = true;
                pose.Hands.Right = CarryPoses.Push(moment.Spot + new Vector3(_door.x, _door.y, push), moment.Shoulder);
                pose.Hands.Left = CarryPoses.Push(moment.Spot + new Vector3(-_door.x, _door.y, push), left);
            }
            else if (time < _doorSeconds + _panelSeconds)
            {
                var t = Mathf.InverseLerp(free ? _doorSeconds : 0f, _doorSeconds + _panelSeconds, time);
                var press = Mathf.Abs(Mathf.Sin(t * Mathf.PI * _presses));
                pose.Hands.Lean = _panelLean;
                pose.Right = true;
                pose.Hands.Right = CarryPoses.Point(moment.Spot + new Vector3(_panel.x, _panel.y, (press - 1f) * _doorPush), moment.Shoulder);
                if (free)
                {
                    pose.Left = true;
                    pose.Hands.Left = CarryPoses.Push(moment.Spot + new Vector3(-_rest.x, _rest.y, 0f), left);
                }
            }
        }

        /// <summary>İki elle taşınan sepet; tezgaha koyarken önce kenarın üstüne kalkar, sonra ileri gider, iner.</summary>
        private void HoldBasket(in StandMoment moment, ref StandPose pose)
        {
            var ahead = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.9f, moment.Put));
            var up = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.5f, moment.Put));
            var down = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.8f, 1f, moment.Put));
            pose.Basket = Vector3.Lerp(_basketSpot, moment.Spot, ahead);
            pose.Basket.y = Mathf.Lerp(_basketSpot.y, moment.Spot.y + _putLift * (1f - down), up);
            pose.Hands.Right = CarryPoses.Grip(pose.Basket + _basketHandle, Vector3.forward, true, moment.Shoulder, _handleCurl);
            pose.Hands.Left = CarryPoses.Grip(pose.Basket + Mirror(_basketHandle), Vector3.forward, false, Mirror(moment.Shoulder), _handleCurl);
            pose.Hands.Lean = _putLean * ahead;
            pose.Left = pose.Right = true;
        }

        private HandPose Under(Vector3 point, Vector3 shoulder) => CarryPoses.Touch(point, Vector3.up, shoulder, _openCurl);

        private HandPose OnTop(Vector3 point, Vector3 shoulder) => CarryPoses.Touch(point, Vector3.down, shoulder, _openCurl);

        /// <summary>Avucun değdiği nokta.</summary>
        public static Vector3 Palm(HandPose hand) =>
            hand.Wrist + hand.Fingers.normalized * CarryPoses.PalmAlong + hand.Palm.normalized * CarryPoses.PalmDepth;

        private static float Smooth(float share) => Mathf.SmoothStep(0f, 1f, share);

        private static Vector3 Mirror(Vector3 v) => new Vector3(-v.x, v.y, v.z);
    }
}
