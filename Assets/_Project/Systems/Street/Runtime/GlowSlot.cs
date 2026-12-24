using System;
using UnityEngine;

namespace MrWashee.Street
{
    /// <summary>
    /// Bir renderer'ın yanan malzeme yuvası (far, stop, trafik ışığı). Parlaklık yalnızca emissive'tir (MaterialPropertyBlock):
    /// sahne ışığı eklenmez, paylaşılan malzeme değişmez.
    /// </summary>
    [Serializable]
    public struct GlowSlot
    {
        private static readonly int EmissionId = Shader.PropertyToID("_EmissionColor");
        private static MaterialPropertyBlock _block;

        public Renderer Renderer;
        public int Index;

        public GlowSlot(Renderer renderer, int index)
        {
            Renderer = renderer;
            Index = index;
        }

        public void Set(Color emission)
        {
            if (Renderer == null)
            {
                return;
            }

            _block ??= new MaterialPropertyBlock();
            _block.SetColor(EmissionId, emission);
            Renderer.SetPropertyBlock(_block, Index);
        }
    }
}
