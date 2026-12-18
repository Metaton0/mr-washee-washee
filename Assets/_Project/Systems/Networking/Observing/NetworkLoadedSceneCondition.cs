using FishNet.Connection;
using FishNet.Observing;
using UnityEngine;

namespace MrWashee.Networking
{
    /// <summary>
    /// FishNet'in <c>SceneCondition</c>'ı gibi, ama yalnızca ağdan yüklenen sahneler için: lobiden yüklenen <c>Venue</c>'deki
    /// sahne nesneleri, istemci sahneyi yükleyene kadar ona gönderilmez (yoksa istemci "SceneId not found" verir ve
    /// nesneler istemcide hiç doğmaz). Yerel açılan sahnelerin (lobi, editörde doğrudan <c>Venue</c>) nesneleri herkese açıktır.
    /// <c>NetworkRoot</c> ve <c>LocalNetworkRoot</c>'taki <c>ObserverManager</c>'ın varsayılan koşulu.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Networking/Network Loaded Scene Condition", fileName = "NetworkLoadedSceneCondition")]
    public sealed class NetworkLoadedSceneCondition : ObserverCondition
    {
        public override bool ConditionMet(NetworkConnection connection, bool currentlyAdded, out bool notProcessed)
        {
            notProcessed = false;
            if (NetworkObject == null || connection == null)
            {
                return false;
            }

            var scene = NetworkObject.gameObject.scene;
            return !NetworkLoadedScenes.Contains(scene.name) || connection.Scenes.Contains(scene);
        }

        public override ObserverConditionType GetConditionType() => ObserverConditionType.Normal;
    }
}
