using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Characters
{
    /// <summary>
    /// Işık probları yalnızca binanın içinde pişmiştir; sokağa çıkan kişi en yakın (loş) probu alıp gölgede simsiyah kalırdı.
    /// Bu bileşen dışarıda gökyüzünün ortam ışığına geçirir, kapıda ikisini karıştırır. Işık ayarına dokunmaz (#191).
    /// </summary>
    public sealed class OutdoorLit : MonoBehaviour
    {
        [Tooltip("Kapı eşiğinin dünya z'si; sokak -z yönündedir.")]
        [SerializeField] private float _threshold = -0.1f;

        [Tooltip("İç ışıktan dış ışığa geçişin uzunluğu (m).")]
        [SerializeField, Min(0f)] private float _blend = 1.4f;

        private static readonly SphericalHarmonicsL2[] Mixed = new SphericalHarmonicsL2[1];
        private static MaterialPropertyBlock _block;

        private Renderer[] _renderers;
        private int[] _slots;
        private float _share = -1f;

        private void OnEnable()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _slots = System.Array.ConvertAll(_renderers, r => r.sharedMaterials.Length);
            _share = -1f;
        }

        private void LateUpdate()
        {
            var share = OutdoorShare.At(transform.position.z, _threshold, _blend);
            var between = share > 0f && share < 1f;
            if (!between && Mathf.Approximately(share, _share))
            {
                return;
            }

            _share = share;
            for (var i = 0; i < _renderers.Length; i++)
            {
                var r = _renderers[i];
                if (r == null)
                {
                    continue;
                }

                r.lightProbeUsage = between ? LightProbeUsage.CustomProvided : share >= 1f ? LightProbeUsage.Off : LightProbeUsage.BlendProbes;
                if (between)
                {
                    Mix(r, _slots[i], share);
                }
            }
        }

        private void Mix(Renderer r, int slots, float share)
        {
            LightProbes.GetInterpolatedProbe(transform.position + Vector3.up, r, out var inside);
            Mixed[0] = inside * (1f - share) + RenderSettings.ambientProbe * share;
            _block ??= new MaterialPropertyBlock();

            // Giysi rengi malzeme sırasına yazılır ve renderer'ın genel bloğunu ezer; o yüzden ışık da sıra sıra yazılır.
            for (var i = 0; i < slots; i++)
            {
                r.GetPropertyBlock(_block, i);
                _block.CopySHCoefficientArraysFrom(Mixed);
                r.SetPropertyBlock(_block, i);
            }
        }
    }
}
