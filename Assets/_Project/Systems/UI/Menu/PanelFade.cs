using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Açılan panelin yumuşak belirmesi (menü geçişi). Zaman ölçeğinden etkilenmez.</summary>
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PanelFade : MonoBehaviour
    {
        [SerializeField, Min(0.01f)] private float _seconds = 0.16f;

        private CanvasGroup _group;

        private void OnEnable()
        {
            _group = _group != null ? _group : GetComponent<CanvasGroup>();
            _group.alpha = 0f;
        }

        private void Update()
        {
            if (_group.alpha < 1f)
            {
                _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.unscaledDeltaTime / _seconds);
            }
        }
    }
}
