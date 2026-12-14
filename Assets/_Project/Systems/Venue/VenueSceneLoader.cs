using UnityEngine;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue
{
    /// <summary>
    /// <c>Venue</c> sahnesinde durur; mekanın alt sahnelerini (çamaşırhane, gazino odası, bar, ışık) additive yükler.
    /// Editörde alt sahne zaten açıksa tekrar yüklemez.
    /// </summary>
    public sealed class VenueSceneLoader : MonoBehaviour
    {
        [SerializeField] private VenueConfig _config;

        private void Awake()
        {
            foreach (var sceneName in _config.SubScenes)
            {
                if (!SceneManager.GetSceneByName(sceneName).isLoaded)
                {
                    SceneManager.LoadScene(sceneName, LoadSceneMode.Additive);
                }
            }
        }
    }
}
