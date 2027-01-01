using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Player.Tests
{
    /// <summary>Anahtarın modeli ve oyuncu prefab'ındaki bağı.</summary>
    public sealed class ToolAssetsTests
    {
        private const string Root = "Assets/_Project/Systems/Player/";

        [Test]
        public void Config_HasTheWrench_HandleUp()
        {
            var tool = AssetDatabase.LoadAssetAtPath<PlayerConfig>(Root + "Data/PlayerConfig.asset").Tool;
            Assert.IsNotNull(tool.Wrench);
            var model = tool.Wrench.GetComponentInChildren<MeshRenderer>();
            foreach (var material in model.sharedMaterials)
            {
                Assert.IsNotNull(material);
                StringAssert.StartsWith("Kit_", material.name);
                StringAssert.StartsWith("Assets/", AssetDatabase.GetAssetPath(material), "Kitin malzemesi bağlı olmalı.");
            }

            var box = model.bounds;
            Assert.Greater(box.max.y, tool.Grip, "El sapta.");
            Assert.Less(box.max.y, 0.35f);
            Assert.Less(box.size.z, 0.05f, "Vidanın ekseni z.");
        }

        [Test]
        public void Player_ShowsTheTool()
        {
            var view = AssetDatabase.LoadAssetAtPath<GameObject>(Root + "Prefabs/Player.prefab").GetComponent<ToolWorkView>();
            Assert.IsNotNull(view);
            var data = new SerializedObject(view);
            foreach (var field in new[] { "_movement", "_avatar", "_fists", "_character" })
            {
                Assert.IsNotNull(data.FindProperty(field).objectReferenceValue, field);
            }
        }
    }
}
