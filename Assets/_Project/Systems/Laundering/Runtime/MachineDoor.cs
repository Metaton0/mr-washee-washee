using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Sahnedeki tek parça çamaşır makinesi modelini oyun başlayınca gövde + menteşeli kapağa çevirir ve kapağı oynatır.
    /// Sahneye ve prefab'a dokunmaz, çarpışması yoktur. Ne zaman açılacağını <see cref="MoneySpin"/> söyler.
    /// </summary>
    public sealed class MachineDoor : MonoBehaviour
    {
        private static readonly Vector3 ProbeSpot = new Vector3(0f, 1.1f, 0.9f);

        private float _angle;
        private float _seconds;
        private float _open;

        /// <summary>Kapak açık dursun mu?</summary>
        public bool Open { get; set; }

        /// <summary>Kapağın bu andaki dönüşü: modelin önü +Z'dir, menteşe solda (-X), kapak öne doğru açılır.</summary>
        public static Quaternion Swing(float angle) => Quaternion.Euler(0f, -angle, 0f);

        /// <summary>Bu çizici tanınan bir makineyse kapağını takar; değilse <c>null</c>.</summary>
        public static MachineDoor Attach(MeshFilter washer, LaunderingConfig config)
        {
            foreach (var model in config.WasherDoors)
            {
                if (model.Whole == null || model.Body == null || model.Door == null || washer.sharedMesh == null
                    || washer.sharedMesh != model.Whole.GetComponent<MeshFilter>().sharedMesh
                    || !washer.TryGetComponent<MeshRenderer>(out var view))
                {
                    continue;
                }

                washer.sharedMesh = model.Body.GetComponent<MeshFilter>().sharedMesh;
                view.sharedMaterials = model.Body.GetComponent<MeshRenderer>().sharedMaterials;

                // Pişmiş ışık asıl modelin yüzeyine göredir, gövdeye uymaz: ikisi de ışık probundan, makinenin önünden aydınlanır.
                view.lightmapIndex = -1;
                if (view.probeAnchor == null)
                {
                    var anchor = new GameObject("DoorProbeAnchor").transform;
                    anchor.SetParent(washer.transform, false);
                    anchor.localPosition = ProbeSpot;
                    view.probeAnchor = anchor;
                }

                var hinge = new GameObject("DoorHinge").transform;
                hinge.SetParent(washer.transform, false);
                hinge.localPosition = model.Hinge;
                var leaf = new GameObject("Door", typeof(MeshFilter), typeof(MeshRenderer));
                leaf.layer = washer.gameObject.layer;
                leaf.transform.SetParent(hinge, false);
                leaf.transform.localPosition = -model.Hinge;
                leaf.GetComponent<MeshFilter>().sharedMesh = model.Door.GetComponent<MeshFilter>().sharedMesh;
                var leafView = leaf.GetComponent<MeshRenderer>();
                leafView.sharedMaterials = model.Door.GetComponent<MeshRenderer>().sharedMaterials;
                leafView.probeAnchor = view.probeAnchor;

                // Başka seviyenin makinesi gizlidir; sonraki değişiklikleri TierOnly çocuklara da uygular.
                leafView.enabled = view.enabled;
                leafView.forceRenderingOff = view.forceRenderingOff;

                var door = hinge.gameObject.AddComponent<MachineDoor>();
                door._angle = config.DoorOpenAngle;
                door._seconds = config.DoorSeconds;
                return door;
            }

            return null;
        }

        private void Update()
        {
            var target = Open ? 1f : 0f;
            if (Mathf.Approximately(_open, target))
            {
                return;
            }

            _open = Mathf.MoveTowards(_open, target, Time.deltaTime / _seconds);
            transform.localRotation = Swing(_angle * Mathf.SmoothStep(0f, 1f, _open));
        }
    }
}
