using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.UI
{
    /// <summary>
    /// <c>Boot</c> sahnesinde durur; açılışta ana menüyü yükler. Açılışta bir kez kurulacak servisler ileride buraya bağlanır.
    /// </summary>
    public sealed class BootLoader : MonoBehaviour
    {
        [SerializeField] private SceneFlowConfig _flow;

        private void Start()
        {
            SceneManager.LoadScene(_flow.MainMenuScene);
        }
    }
}
