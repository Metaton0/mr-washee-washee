using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace MrWashee.Venue
{
    /// <summary>
    /// Mekandaki kameralarda post-process'i açar (#145 Cozy stil). Oyuncu kamerası çalışma anında doğduğu için ara ara bakar;
    /// Player prefab'ına dokunmaz. Volume (renk, bloom, vinyet) <c>Venue_Lighting</c> sahnesindedir.
    /// </summary>
    public sealed class VenueCameraStyle : MonoBehaviour
    {
        [Tooltip("Kameralara kaç saniyede bir bakılır.")]
        [Min(0.1f)][SerializeField] private float _checkInterval = 0.5f;

        [SerializeField] private AntialiasingMode _antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;

        private float _next;

        private void Update()
        {
            if (Time.unscaledTime < _next)
            {
                return;
            }

            _next = Time.unscaledTime + _checkInterval;
            foreach (var camera in Camera.allCameras)
            {
                Apply(camera, _antialiasing);
            }
        }

        /// <summary>Kameraya post-process ve kenar yumuşatma verir. Hedef dokuya çizen (ekran, CCTV) kameralara dokunmaz.</summary>
        public static bool Apply(Camera camera, AntialiasingMode antialiasing)
        {
            if (camera == null || camera.targetTexture != null)
            {
                return false;
            }

            var data = camera.GetUniversalAdditionalCameraData();
            if (data == null || data.renderPostProcessing)
            {
                return false;
            }

            data.renderPostProcessing = true;
            data.antialiasing = antialiasing;
            return true;
        }
    }
}
