using System;
using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>Bir çamaşır makinesi modelinin kapağı ayrılmış hali. Üç modelin kökeni aynıdır.</summary>
    [Serializable]
    public struct WasherDoorModel
    {
        [Tooltip("Sahnede duran tek parça model.")]
        public GameObject Whole;

        [Tooltip("Aynı model, kapaksız.")]
        public GameObject Body;

        [Tooltip("Yalnızca kapak.")]
        public GameObject Door;

        [Tooltip("Menteşe milinin yeri (modele göre, m).")]
        public Vector3 Hinge;
    }
}
