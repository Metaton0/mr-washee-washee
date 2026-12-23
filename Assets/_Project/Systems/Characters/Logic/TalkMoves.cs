using System;
using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>Ayakta konuşanın el hareketleri (#159): eller göğüs önünde, sırayla vurgu yapar.</summary>
    [Serializable]
    public sealed class TalkMoves
    {
        [Tooltip("Vurgu yapan sağ el (kişiye göre, m).")]
        [SerializeField] private HandPose _open = new HandPose(new Vector3(0.23f, 1.06f, 0.27f), new Vector3(0.15f, 0.35f, 0.9f), new Vector3(-0.45f, 0.85f, -0.1f), 0.25f);

        [Tooltip("Dinlenen sağ el (kişiye göre, m).")]
        [SerializeField] private HandPose _low = new HandPose(new Vector3(0.2f, 0.93f, 0.2f), new Vector3(-0.35f, 0.05f, 0.9f), new Vector3(-0.85f, -0.35f, 0f), 0.4f);

        [Tooltip("Bir elin sırası (sn), vurgu yüksekliği (m) ve sıklığı (1/sn).")]
        [SerializeField, Min(0.2f)] private float _handSeconds = 1.5f;
        [SerializeField] private float _beatHeight = 0.05f;
        [SerializeField] private float _beatSpeed = 1.6f;

        [Tooltip("Başın sallanması (derece).")]
        [SerializeField] private float _nod = 4f;

        public SeatActing Pose(float time)
        {
            var beat = Vector3.up * (Mathf.Sin(time * _beatSpeed * Mathf.PI * 2f) * _beatHeight);
            var turn = (int)Mathf.Repeat(time / _handSeconds, 3f); // sağ, sol, iki el
            var open = _open.Moved(beat);
            return new SeatActing
            {
                Right = turn == 1 ? _low : open,
                Left = (turn == 0 ? _low : open).Mirrored(),
                Lean = 2f,
                Nod = Mathf.Sin(time * _beatSpeed * Mathf.PI) * _nod
            };
        }
    }
}
