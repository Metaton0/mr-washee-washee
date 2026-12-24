using UnityEngine;

namespace MrWashee.UI
{
    /// <summary>Bu nesne açıkken fare serbesttir (gün sonu defteri ve gazetesi). Ekranın açılıp kapanan köküne eklenir.</summary>
    public sealed class FreeCursorWhileShown : MonoBehaviour
    {
        private void OnEnable() => CursorHold.Acquire(Cursor.lockState == CursorLockMode.Locked);

        private void OnDisable() => CursorHold.Release();

        private void LateUpdate() => CursorHold.Free();
    }
}
