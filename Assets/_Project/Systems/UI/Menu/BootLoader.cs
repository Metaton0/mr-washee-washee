using MrWashee.Save;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.UI
{
    /// <summary>
    /// <c>Boot</c> sahnesinde durur; açılışta bir kez kurulacak servisleri kurar ve ana menüyü yükler.
    /// Şimdilik kayıt servisi (<see cref="SaveRuntimeHost"/>).
    /// </summary>
    public sealed class BootLoader : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig _flow;
        [SerializeField] private SaveConfig _saveConfig;

        private void Start()
        {
            SaveRuntimeHost.EnsureCreated(_saveConfig);
            SceneManager.LoadScene(_flow.MainMenuScene);
        }
    }
}
