using MrWashee.Characters;
using MrWashee.Customers;
using MrWashee.Player;
using MrWashee.Venue.Editor;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Bar.Editor
{
    /// <summary>
    /// Barın görünüşü (docs/17, tekrar çalıştırılabilir): <c>Bar.prefab</c>'daki kaba kutuların çizimini kapatır (çarpıştırıcıları
    /// kalır), yerlerine modelleri, tabureleri ve lambaları <see cref="LookName"/> altında kurar. Barmenin elindeki ve müşterinin
    /// önündeki bardağı da bağlar. Oynanışa dokunmaz.
    /// </summary>
    public static class BarLookSetup
    {
        public const string PrefabPath = "Assets/_Project/Systems/Venue/Prefabs/Bar.prefab";
        public const string LookName = "BarLook";

        private const string CustomerPath = "Assets/_Project/Systems/Customers/Prefabs/Customer.prefab";
        private const string PlayerPath = "Assets/_Project/Systems/Player/Prefabs/Player.prefab";

        // Ekrandaki elin içindeki bardak: el modeli büyütülmüş olduğu için bardak da büyük.
        private static readonly Vector3 OwnGlassSpot = new Vector3(0.045f, -0.062f, 0.078f);
        private const float OwnGlassScale = 0.8f;

        // Uzanma, sarma, içme ve bırakmanın toplamı (sn): el bardağın üstünden dolaştığı için acele etmez (#191).
        private const float SipSeconds = 3.8f;

        // Kulp avucun içine değil, parmak uçlarının tarafına bakar (derece).
        private const float HandleTurn = 180f;

        private static readonly string[] Boxes = { "Bar_Counter", "Bar_Top", "Bar_Shelf" };
        private static readonly Vector3 Counter = new Vector3(-4.4f, 0f, 23f);
        private static readonly Vector3 Shelf = new Vector3(-4.4f, 0f, 24.6f);
        private static readonly Color Amber = new Color(1f, 0.68f, 0.34f);
        private static readonly Color Pink = new Color(1f, 0.36f, 0.42f);

        // Ortadaki boşluk barmenin içki aldığı yer: tabure konmaz.
        private static readonly Vector4[] Stools =
        {
            new Vector4(-5.6f, 0f, 22.28f, 20f), new Vector4(-5.08f, 0f, 22.2f, 140f), new Vector4(-3.45f, 0f, 22.24f, 255f),
        };

        [MenuItem("MrWashee/Kurulum/Bar görünüşü")]
        public static void Run()
        {
            CozyKitSetup.PrepareModels("Bar_");
            var root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == LookName)
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }
                }

                foreach (var r in root.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (System.Array.IndexOf(Boxes, r.name) >= 0)
                    {
                        r.enabled = false;
                    }
                }

                var look = new GameObject(LookName).transform;
                look.SetParent(root.transform, false);
                Model(look, "Bar_Back", Shelf, 180f);
                Model(look, "Bar_Front", Counter, 180f);
                foreach (var s in Stools)
                {
                    var body = Model(look, "Bar_Stool", s, s.w).gameObject.AddComponent<CapsuleCollider>();
                    body.center = new Vector3(0f, 0.39f, 0f);
                    body.height = 0.78f;
                    body.radius = 0.17f;
                }

                Model(look, "Bar_NeonDuck", Shelf + new Vector3(0f, 2.44f, -0.08f), 180f);
                Light(look, "Light_Neon", Shelf + new Vector3(0f, 2.7f, -0.45f), Pink, 1.1f, 2.6f);
                Light(look, "Light_Shelf", Shelf + new Vector3(0f, 1.9f, -0.75f), Amber, 0.9f, 2.4f);
                for (var i = -1; i <= 1; i += 2) // Orta lamba tabelayı kapatırdı.
                {
                    var at = Counter + new Vector3(i * 0.85f, 3.2f, -0.3f);
                    Model(look, "Bar_Pendant", at, i * 40f);
                    var spot = Light(look, "Light_Pendant", at + Vector3.down * 0.9f, Amber, 3.4f, 3.4f);
                    spot.type = LightType.Spot;
                    spot.spotAngle = 120f;
                    spot.innerSpotAngle = 45f;
                    spot.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
                }

                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }

            GiveGlasses();
            Debug.Log("[BarLookSetup] Tamam");
        }

        private static void GiveGlasses()
        {
            var customer = PrefabUtility.LoadPrefabContents(CustomerPath);
            try
            {
                var seat = new SerializedObject(customer.GetComponent<CustomerSeatPose>());
                seat.FindProperty("_glassModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath("Bar_Glass"));
                seat.FindProperty("_drinkModel").objectReferenceValue = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath("Bar_Drink"));
                seat.FindProperty("_sipTimes.Sip").floatValue = SipSeconds;
                seat.FindProperty("_glassTurn").floatValue = HandleTurn;
                seat.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(customer, CustomerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(customer);
            }

            var player = PrefabUtility.LoadPrefabContents(PlayerPath);
            try
            {
                foreach (var t in player.GetComponentsInChildren<Transform>(true))
                {
                    if (t != null && t.name == "HeldDrink")
                    {
                        Object.DestroyImmediate(t.gameObject);
                    }
                }

                var fists = player.GetComponentInChildren<FistsView>(true);
                var fist = fists.transform.Find("RightFist");
                var cup = fist.Find("Cup"); // Kurulum/Karakterler ekler: bardak tutan el.
                if (cup == null)
                {
                    throw new System.InvalidOperationException("Önce MrWashee/Kurulum/Karakterler çalıştırılmalı.");
                }

                var upright = Quaternion.Inverse(fist.localRotation * cup.localRotation).eulerAngles;
                var own = Glass(cup, OwnGlassSpot, upright, OwnGlassScale);
                var world = Glass(player.transform, new Vector3(0.2f, 1.05f, 0.4f), Vector3.zero, 1f);
                if (!player.TryGetComponent<HandItemView>(out var view))
                {
                    view = player.AddComponent<HandItemView>();
                }

                var so = new SerializedObject(view);
                so.FindProperty("_avatar").objectReferenceValue = player.GetComponent<PlayerAvatar>();
                so.FindProperty("_fists").objectReferenceValue = fists;
                so.FindProperty("_character").objectReferenceValue = player.GetComponent<CharacterView>();
                so.FindProperty("_ownDrink").objectReferenceValue = own.gameObject;
                so.FindProperty("_worldDrink").objectReferenceValue = world;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(player, PlayerPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(player);
            }
        }

        private static Transform Glass(Transform parent, Vector3 position, Vector3 euler, float scale)
        {
            var pivot = new GameObject("HeldDrink").transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(euler);
            pivot.localScale = Vector3.one * scale;
            Model(pivot, "Bar_Glass", Vector3.zero, HandleTurn);
            Model(pivot, "Bar_Drink", Vector3.zero, 0f);
            pivot.gameObject.SetActive(false);
            return pivot;
        }

        private static Light Light(Transform parent, string name, Vector3 position, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
            light.lightmapBakeType = LightmapBakeType.Realtime;
            return light;
        }

        /// <summary>FBX kökünün kendi dönüşü bozulmasın diye model bir ara nesnenin altında durur.</summary>
        private static Transform Model(Transform parent, string model, Vector3 position, float yaw)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(model));
            var pivot = new GameObject(model).transform;
            pivot.SetParent(parent, false);
            pivot.localPosition = position;
            pivot.localRotation = Quaternion.Euler(0f, yaw, 0f);
            if (asset == null)
            {
                Debug.LogError("[BarLookSetup] Model yok: " + model);
                return pivot;
            }

            foreach (var r in ((GameObject)PrefabUtility.InstantiatePrefab(asset, pivot)).GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = ShadowCastingMode.Off; // Fark görünmüyor, gölge açıkken yaklaşık 480 çizim ekliyordu.
            }

            return pivot;
        }
    }
}
