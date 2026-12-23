using MrWashee.Venue.Editor;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Venue.Tests
{
    /// <summary>Cihaz modelleri (#159): kutular gizli, model gerçek boyunda, çarpışma yerinde.</summary>
    public sealed class DeviceSetupTests
    {
        private static DeviceSetup.Swap[] Swaps => DeviceSetup.PrefabSwaps;

        [Test]
        public void PrefabSwap_ShowsTheModel_AtRealScale()
        {
            foreach (var swap in Swaps)
            {
                var root = AssetDatabase.LoadAssetAtPath<GameObject>(swap.Owner);
                Assert.IsNotNull(root, swap.Owner);
                var parent = swap.Path.Length == 0 ? root.transform : root.transform.Find(swap.Path);
                Assert.IsNotNull(parent, swap.Owner + "/" + swap.Path);
                var model = parent.Find(DeviceSetup.ModelName);
                Assert.IsNotNull(model, swap.Owner + " modeli yok; Cihaz Modelleri kurulumunu çalıştır.");
                Assert.IsNotNull(model.GetComponentInChildren<MeshRenderer>(true), swap.Model);
                var scale = Vector3.Scale(parent.localScale, model.localScale);
                Assert.AreEqual(0f, Vector3.Distance(Vector3.one * swap.Scale, scale), 0.01f, swap.Owner + " ölçek");
                foreach (var hidden in swap.Hide)
                {
                    var part = hidden.Length == 0 ? parent : parent.Find(hidden);
                    Assert.IsFalse(part.GetComponent<MeshRenderer>().enabled, swap.Owner + "/" + hidden);
                }

                Assert.IsNull(model.GetComponentInChildren<Collider>(true), "Model çarpışma eklemez: " + swap.Owner);
            }
        }

        [Test]
        public void EverySceneSwap_HasAModel()
        {
            foreach (var swap in DeviceSetup.SceneSwaps)
            {
                Assert.IsNotNull(AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(swap.Model)), swap.Model);
            }
        }
    }
}
