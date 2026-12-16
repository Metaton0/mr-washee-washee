using UnityEngine;

namespace MrWashee.Props
{
    /// <summary>
    /// Yerel enkaz: kırılan eşyanın önceden parçalanmış kopyasını açar, parçaları fırlatır, süre dolunca küçültüp siler.
    /// Ağda senkron yok (docs/13); aynı anda en fazla <see cref="PropsConfig.MaxDebrisPieces"/> parça.
    /// </summary>
    public static class DebrisField
    {
        private static DebrisQueue<DebrisPiece> _queue;

        /// <summary>Şu an sahnedeki enkaz parçası sayısı.</summary>
        public static int Count => _queue?.Count ?? 0;

        /// <summary>Parçalanmış kopyayı <paramref name="pose"/>'a koyar ve parçaları dağıtır.</summary>
        public static void Spawn(GameObject fracturedPrefab, Transform pose, Vector3 impactDirection, PropsConfig config)
        {
            if (fracturedPrefab == null || pose == null || config == null)
            {
                return;
            }

            if (_queue == null || _queue.Capacity != config.MaxDebrisPieces)
            {
                _queue = new DebrisQueue<DebrisPiece>(config.MaxDebrisPieces);
            }

            var root = Object.Instantiate(fracturedPrefab, pose.position, pose.rotation);
            root.transform.localScale = pose.lossyScale;
            var direction = impactDirection.sqrMagnitude > 0.0001f ? impactDirection.normalized : Vector3.up;

            foreach (var body in root.GetComponentsInChildren<Rigidbody>())
            {
                var piece = body.gameObject.AddComponent<DebrisPiece>();
                piece.Begin(config.DebrisLifetimeSeconds, config.DebrisShrinkSeconds, Release);
                body.transform.SetParent(null, true);
                var spread = (body.worldCenterOfMass - pose.position).normalized;
                body.linearVelocity = (direction + spread * 0.5f).normalized * config.DebrisScatterSpeed;

                foreach (var old in _queue.Add(piece))
                {
                    if (old != null)
                    {
                        Object.Destroy(old.gameObject);
                    }
                }
            }

            Object.Destroy(root);
        }

        private static void Release(DebrisPiece piece) => _queue?.Remove(piece);
    }
}
