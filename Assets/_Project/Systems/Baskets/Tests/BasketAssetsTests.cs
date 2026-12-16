using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Baskets.Tests
{
    public class BasketAssetsTests
    {
        private const string PrefabPath = "Assets/_Project/Systems/Baskets/Prefabs/Basket.prefab";

        [Test]
        public void BasketPrefab_IsNetworkedInteractable()
        {
            var basket = AssetDatabase.LoadAssetAtPath<BasketInteractable>(PrefabPath);

            Assert.IsNotNull(basket);
            Assert.IsNotNull(basket.GetComponent<FishNet.Object.NetworkObject>(),
                "PlayerInteractor etkileşimi NetworkObject'in üstünde arar.");
            Assert.IsNotNull(basket.GetComponentInChildren<Collider>(), "Bakınca bulunması için çarpıştırıcı olmalı.");
            Assert.IsNotNull(new SerializedObject(basket).FindProperty("_renderer").objectReferenceValue);
        }
    }
}
