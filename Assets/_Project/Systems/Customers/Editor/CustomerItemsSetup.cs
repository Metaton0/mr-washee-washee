using System;
using MrWashee.Characters;
using MrWashee.Venue.Editor;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Customers.Editor
{
    /// <summary>
    /// Müşterinin elindekileri ve ayağındakileri bağlar (#187): sepet, polisin katlı çamaşırı, torbası ve botları. Sayılar
    /// Customer prefab'ında ayarlanır, burası onlara dokunmaz. Tekrar çalıştırmak güvenli. Menü
    /// <c>MrWashee/Kurulum/Müşteri Eşyaları</c>; kapalıyken
    /// <c>-batchmode -executeMethod MrWashee.Customers.Editor.CustomerItemsSetup.Run -quit</c>.
    /// </summary>
    public static class CustomerItemsSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        public const string PrefabPath = Systems + "Customers/Prefabs/Customer.prefab";
        private const string LooksPath = Systems + "Characters/Data/CharacterSet.asset";

        /// <summary>Botların ölçüldüğü görünüş; ayak ve baldır kemikleri herkeste aynı eksendedir.</summary>
        private const string MeasuredLook = "retired_uncle";

        [MenuItem("MrWashee/Kurulum/Müşteri Eşyaları")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Cop_");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                var hands = root.GetComponent<CustomerHands>();
                hands = hands != null ? hands : root.AddComponent<CustomerHands>();
                var so = new SerializedObject(hands);
                so.FindProperty("_basketModel").objectReferenceValue = Model("LaundryBasket_Butter");
                so.FindProperty("_laundryModel").objectReferenceValue = Model("Cop_Laundry");
                so.FindProperty("_bagModel").objectReferenceValue = Model("Cop_Bag");
                FitBoots(so.FindProperty("_boots"));
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            AssetDatabase.SaveAssets();
            Debug.Log("[CustomerItemsSetup] Tamam");
        }

        private static GameObject Model(string name)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(name));
            return model != null ? model : throw new InvalidOperationException("Model yok: " + name + " (Art/Kit/~Source/kit_build.py çalıştır)");
        }

        /// <summary>Botlar bileğin altında yere basar, burnu öne bakar; kemiğe göre yeri ayakta duran karakterden ölçülür.</summary>
        private static void FitBoots(SerializedProperty boots)
        {
            var look = AssetDatabase.LoadAssetAtPath<CharacterSet>(LooksPath).Find(MeasuredLook);
            var person = UnityEngine.Object.Instantiate(look.Prefab, Vector3.zero, Quaternion.identity);
            try
            {
                person.Animator.Rebind();
                person.Animator.Update(0f);
                var parts = new[] { ("Foot.L", "Foot.L", "Cop_Boot"), ("Foot.R", "Foot.R", "Cop_Boot"), ("LowerLeg.L", "Foot.L", "Cop_BootShaft"), ("LowerLeg.R", "Foot.R", "Cop_BootShaft") };
                boots.arraySize = parts.Length;
                for (var i = 0; i < parts.Length; i++)
                {
                    var (boneName, footName, model) = parts[i];
                    var bone = person.Bone(boneName);
                    var foot = person.Bone(footName).position;
                    var row = boots.GetArrayElementAtIndex(i);
                    row.FindPropertyRelative("Bone").stringValue = boneName;
                    row.FindPropertyRelative("Model").objectReferenceValue = Model(model);
                    row.FindPropertyRelative("Offset").vector3Value = Quaternion.Inverse(bone.rotation) * (new Vector3(foot.x, 0f, foot.z) - bone.position);
                    row.FindPropertyRelative("Euler").vector3Value = Quaternion.Inverse(bone.rotation).eulerAngles;
                }
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(person.gameObject);
            }
        }
    }
}
