using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Characters
{
    /// <summary>
    /// Bir karakter modelinin kendisi: kemikler, animasyon ve üst giysinin rengi. Yalnızca görünüştür;
    /// <see cref="CharacterView"/> yönetir.
    /// </summary>
    public sealed class CharacterVisual : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private Animator _animator;
        [SerializeField] private SkinnedMeshRenderer _renderer;

        [Tooltip("Rengi değişen üst giysinin malzeme sırası; -1 = rengi değişmez.")]
        [SerializeField] private int _outfitSlot = -1;

        [Tooltip("Verilen rengin ne kadarı kullanılır (0 = beyaz kalır, 1 = tam renk).")]
        [SerializeField, Range(0f, 1f)] private float _tintStrength = 0.85f;

        [Tooltip("Aynı kişinin öteki renkleri (saç, ten, giysi): _cloth malzemesinin yerine geçer. 0. çeşit modelin kendi malzemesi.")]
        [SerializeField] private Material[] _variants = new Material[0];

        private MaterialPropertyBlock _block;
        private Material[] _own;

        public Animator Animator => _animator;

        public SkinnedMeshRenderer Renderer => _renderer;

        public bool HasOutfit => _outfitSlot >= 0;

        /// <summary>Kurulum scripti bağlar.</summary>
        public void Configure(Animator animator, SkinnedMeshRenderer renderer, int outfitSlot)
        {
            _animator = animator;
            _renderer = renderer;
            _outfitSlot = outfitSlot;
        }

        /// <summary>Kaç renk çeşidi var (kendi hali dahil).</summary>
        public int VariantCount => _variants.Length + 1;

        /// <summary>Kurulum scripti bağlar: 1. ve sonraki renk çeşitleri.</summary>
        public void SetVariants(Material[] variants) => _variants = variants ?? new Material[0];

        /// <summary>Renk çeşidini giydirir; olmayan numara başa döner.</summary>
        public void SetVariant(int number)
        {
            if (_renderer == null || _variants.Length == 0)
            {
                return;
            }

            _own = _own ?? _renderer.sharedMaterials;
            var variant = (int)((uint)number % (uint)VariantCount);
            var materials = (Material[])_own.Clone();
            for (var i = 0; variant > 0 && i < materials.Length; i++)
            {
                materials[i] = i == _outfitSlot ? materials[i] : _variants[variant - 1];
            }

            _renderer.sharedMaterials = materials;
        }

        /// <summary>Üst giysinin rengi.</summary>
        public void SetTint(Color color)
        {
            if (_renderer == null || _outfitSlot < 0)
            {
                return;
            }

            _block = _block ?? new MaterialPropertyBlock();
            _renderer.GetPropertyBlock(_block, _outfitSlot);
            _block.SetColor(BaseColorId, Color.Lerp(Color.white, color, _tintStrength));
            _renderer.SetPropertyBlock(_block, _outfitSlot);
        }

        /// <summary>Yalnızca gölgesi görünsün (oyuncunun kendi gövdesi).</summary>
        public void SetShadowsOnly(bool shadowsOnly)
        {
            if (_renderer != null)
            {
                _renderer.shadowCastingMode = shadowsOnly ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            }
        }

        /// <summary>
        /// Çizim sınırı bu kemiği izler. Yoksa yere serilip savrulan kişi, kökünün durduğu yer ekranda olmadığı için
        /// görünmez olur.
        /// </summary>
        public void FollowWithBounds(Transform body)
        {
            if (_renderer == null || body == null)
            {
                return;
            }

            var world = _renderer.bounds;
            var local = new Bounds(body.InverseTransformPoint(world.center), Vector3.zero);
            for (var i = 0; i < 8; i++)
            {
                var corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1);
                local.Encapsulate(body.InverseTransformPoint(world.center + Vector3.Scale(world.extents, corner)));
            }

            _renderer.rootBone = body;
            _renderer.localBounds = local;
        }

        /// <summary>Kemik (adıyla); yoksa <c>null</c>.</summary>
        public Transform Bone(string boneName)
        {
            foreach (var t in GetComponentsInChildren<Transform>(true))
            {
                // Çizim nesnesinin adı da "Body" olabilir; o kemik değildir.
                if (t.name == boneName && !t.TryGetComponent<Renderer>(out _))
                {
                    return t;
                }
            }

            return null;
        }
    }
}
