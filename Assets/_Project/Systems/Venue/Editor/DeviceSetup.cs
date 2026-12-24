using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Oyuncunun kullandığı şeylerin (sipariş bilgisayarı, kasa, kapı düğmeleri, dolap, kamera masası, sepet, koli, zarf, şişe,
    /// kart, fiş) greybox kutularını Blender modelleriyle değiştirir (#159). Çarpışma, tıklama ve ağ bileşenlerine dokunmaz:
    /// eski çizici kapanır, yanına <see cref="ModelName"/> çocuğu eklenir. Tekrar çalıştırılabilir; Siparis, Laundering ya da Cctv
    /// kurulumu yeniden çalıştırılırsa bundan sonra bir kez daha çalıştırılır.
    /// </summary>
    public static class DeviceSetup
    {
        public const string ModelName = "Model";
        private const string Systems = "Assets/_Project/Systems/";
        private const string ScenePath = "Assets/_Project/Scenes/Venue.unity";

        /// <summary>Bir greybox nesne ve yerine gelen model. <c>Owner</c> prefab yolu ya da Venue sahnesindeki nesne adıdır.</summary>
        public sealed class Swap
        {
            public string Owner;
            public string Path = string.Empty;
            public string Model;
            public string[] Hide = Array.Empty<string>();
            public Vector3 Offset;
            public float Yaw;
            public float Scale = 1f;
            /// <summary>Kapağı nesnenin eski rengini alan malzeme yuvası (düğmeler).</summary>
            public string TintSlot;
        }

        public static readonly Swap[] SceneSwaps =
        {
            new Swap { Owner = "Orders_Terminal", Model = "Dev_Terminal", Hide = new[] { "Monitor", "Keyboard" } },
            new Swap { Owner = "Laundering_CashRegister", Model = "Dev_CashRegister", Hide = new[] { "Body" } },
            new Swap
            {
                Owner = "Depot_Cabinet", Path = "Leaf", Model = "Dev_Cabinet", Yaw = 180f,
                Hide = new[] { "Panel", "ShelfBoard_1", "ShelfBoard_2", "ShelfBoard_3", "ShelfBoard_4", "Box_1", "Box_2", "Box_3", "Box_4" }
            },
            new Swap { Owner = "Cctv_Monitor", Model = "Dev_CctvDesk", Hide = new[] { "Desk", "Frame" } }
        };

        public static readonly Swap[] PrefabSwaps =
        {
            Button("RouteCasino"), Button("RouteMachine"), Button("RouteRefuse"),
            new Swap { Owner = Systems + "Session/Prefabs/DayButton.prefab", Model = "Dev_DayButton", Hide = new[] { "" }, Offset = new Vector3(0f, -0.06f, 0f) },
            new Swap { Owner = Systems + "Orders/Prefabs/OrderPackage.prefab", Model = "Dev_Package", Hide = new[] { "" } },
            new Swap { Owner = Systems + "Gang/Prefabs/GangPayEnvelope.prefab", Model = "Dev_Envelope", Hide = new[] { "" }, Offset = new Vector3(0f, -0.008f, 0f) },
            new Swap { Owner = Systems + "Props/Prefabs/Bottle.prefab", Path = "Intact", Model = "Dev_Bottle", Hide = new[] { "Glass" } },
            new Swap { Owner = Systems + "Props/Prefabs/Decor/CardDeck.prefab", Model = "Dev_CardDeck", Hide = new[] { "Body" } },
            new Swap { Owner = Systems + "Props/Prefabs/Decor/ChipStack.prefab", Model = "Dev_Chips", Hide = new[] { "Layer_1", "Layer_2", "Layer_3" } },
            new Swap { Owner = Systems + "Combat/Prefabs/TestBat.prefab", Model = "Dev_Bat", Hide = new[] { "Mesh" } },
            new Swap { Owner = Systems + "Combat/Prefabs/TestBottle.prefab", Model = "Dev_Bottle", Hide = new[] { "Mesh" }, Offset = new Vector3(0f, -0.15f, 0f), Scale = 1.25f },
            new Swap { Owner = Systems + "Player/Testing/GrabbableCube.prefab", Model = "Dev_Carton", Hide = new[] { "" } },
            new Swap { Owner = Systems + "Player/Testing/TestInteractableCube.prefab", Model = "Dev_Crate", Hide = new[] { "" } }
        };

        private static Swap Button(string name) => new Swap
        {
            Owner = Systems + "Entry/Prefabs/EntryDesk.prefab", Path = name, Model = "Dev_RouteButton", Hide = new[] { "" },
            Offset = new Vector3(0f, -0.05f, 0f), TintSlot = "Kit_DeviceRed"
        };

        [MenuItem("MrWashee/Kurulum/Cihaz Modelleri")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels();
            foreach (var swap in PrefabSwaps)
            {
                EditPrefab(swap.Owner, root => Apply(root.transform, swap));
            }

            EditPrefab(Systems + "Baskets/Prefabs/Basket.prefab", DressBasket);
            EditPrefab(Systems + "Customers/Prefabs/Customer.prefab", DressSeat);

            var scene = SceneManager.GetSceneByPath(ScenePath);
            if (!scene.isLoaded)
            {
                scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Additive);
            }

            foreach (var swap in SceneSwaps)
            {
                var owner = FindRoot(scene, swap.Owner);
                if (owner == null)
                {
                    throw new InvalidOperationException("Venue sahnesinde yok: " + swap.Owner);
                }

                Apply(owner, swap);
            }

            // Ekran tezgahın arkasındaki çalışana bakar (eskiden müşteriye bakıyordu).
            FindRoot(scene, "Orders_Terminal").Find("Screen").localPosition = new Vector3(0f, 0.28f, 0.115f);

            // Kasadaki "bekleyen para" ışığı yeni kasanın ekranına oturur.
            var pending = FindRoot(scene, "Laundering_CashRegister").Find("PendingDisplay");
            pending.localPosition = new Vector3(0f, 1.2f, 0.022f);
            pending.localScale = new Vector3(0.4f, 0.19f, 0.012f);
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            AssetDatabase.SaveAssets();
            Debug.Log("[DeviceSetup] Tamam");
        }

        public static Transform FindRoot(Scene scene, string name)
        {
            foreach (var root in scene.GetRootGameObjects())
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name == name)
                    {
                        return t;
                    }
                }
            }

            return null;
        }

        private static void EditPrefab(string path, Action<GameObject> edit)
        {
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                edit(root);
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void Apply(Transform owner, Swap swap)
        {
            var parent = string.IsNullOrEmpty(swap.Path) ? owner : owner.Find(swap.Path);
            if (parent == null)
            {
                throw new InvalidOperationException(swap.Owner + " içinde yok: " + swap.Path);
            }

            Material tint = null;
            foreach (var name in swap.Hide)
            {
                var part = name.Length == 0 ? parent : parent.Find(name);
                if (part == null || !part.TryGetComponent<MeshRenderer>(out var renderer))
                {
                    throw new InvalidOperationException(swap.Owner + " içinde çizici yok: " + swap.Path + "/" + name);
                }

                tint = renderer.sharedMaterial;
                renderer.enabled = false;
            }

            var go = AddModel(parent, ModelName, swap.Model);
            // Üst nesne ölçekli bir küp olabilir: model gerçek boyunda kalır.
            var s = parent.localScale;
            go.transform.localScale = new Vector3(swap.Scale / s.x, swap.Scale / s.y, swap.Scale / s.z);
            go.transform.localPosition = new Vector3(swap.Offset.x / s.x, swap.Offset.y / s.y, swap.Offset.z / s.z);
            go.transform.localRotation = Quaternion.Euler(0f, swap.Yaw, 0f);
            if (swap.TintSlot != null && tint != null)
            {
                Recolor(go, swap.TintSlot, tint);
            }
        }

        /// <summary>Modeli ölçek/dönüş için boş bir üst nesneyle ekler (FBX kökünün kendi dönüşü bozulmasın).</summary>
        private static GameObject AddModel(Transform parent, string name, string model)
        {
            var asset = LoadModel(model);
            var old = parent.Find(name);
            if (old != null)
            {
                // Aynı model zaten takılıysa dokunma: silip yeniden kurmak ona bağlı alanları (ör. gün düğmesinin gövdesi) boşaltır.
                var current = old.Find(model);
                if (current != null && PrefabUtility.GetCorrespondingObjectFromSource(current.gameObject) == asset)
                {
                    return old.gameObject;
                }

                UnityEngine.Object.DestroyImmediate(old.gameObject);
            }

            var pivot = new GameObject(name) { layer = parent.gameObject.layer };
            pivot.transform.SetParent(parent, false);
            var go = (GameObject)PrefabUtility.InstantiatePrefab(asset, pivot.transform);
            go.name = model;
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                r.gameObject.layer = parent.gameObject.layer;
                r.receiveGI = ReceiveGI.LightProbes;
                r.shadowCastingMode = ShadowCastingMode.On;
            }

            return pivot;
        }

        private static GameObject LoadModel(string model)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            if (asset == null)
            {
                throw new InvalidOperationException("Model yok: " + model + " (Art/Kit/~Source/kit_build.py çalıştır)");
            }

            return asset;
        }

        private static void Recolor(GameObject go, string slot, Material material)
        {
            foreach (var r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                var list = new List<Material>();
                r.GetSharedMaterials(list);
                for (var i = 0; i < list.Count; i++)
                {
                    list[i] = list[i] != null && list[i].name == slot ? material : list[i];
                }

                r.SetSharedMaterials(list);
            }
        }

        private static void DressBasket(GameObject root)
        {
            root.transform.Find("Body").GetComponent<MeshRenderer>().enabled = false;
            var laundry = AddModel(root.transform, ModelName, "LaundryBasket_Butter");
            var money = AddModel(root.transform, "Money", "Dev_Basket");
            var stacks = AddModel(money.transform, "Stacks", "Dev_Money");
            stacks.transform.localPosition = new Vector3(0f, 0.16f, 0f);
            money.SetActive(false);
            var so = new SerializedObject(root.GetComponent("BasketInteractable"));
            so.FindProperty("_laundryContent").objectReferenceValue = laundry;
            so.FindProperty("_moneyContent").objectReferenceValue = money;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Masada oynayan müşterinin kartları, fişleri ve oburun tabağı.</summary>
        private static void DressSeat(GameObject root)
        {
            var type = Type.GetType("MrWashee.Customers.CustomerSeatPose, MrWashee.Customers", true);
            var pose = root.GetComponent(type);
            pose = pose != null ? pose : root.AddComponent(type);
            var so = new SerializedObject(pose);
            so.FindProperty("_cardModel").objectReferenceValue = LoadModel("Dev_Card");
            so.FindProperty("_chipsModel").objectReferenceValue = LoadModel("Dev_Chips");
            so.FindProperty("_plateModel").objectReferenceValue = LoadModel("Dev_Plate");
            so.FindProperty("_foodModel").objectReferenceValue = LoadModel("Dev_Borek");
            so.FindProperty("_foodPaperModel").objectReferenceValue = LoadModel("Dev_BorekPaper");
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
}
