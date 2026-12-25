using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Venue.Editor
{
    /// <summary>
    /// Yalnızca süs olan yeni eşyalar (#194, docs/17, tekrar çalıştırılabilir): çamaşırhanede hareketsiz kedi, defterler ve gazete;
    /// gazinoda kilim, lambader ve ördek portresi. Etkileşim, ışık ve ağ nesnesi eklemez.
    /// </summary>
    public static class OrnamentSetup
    {
        public const string LookName = "Ornaments";

        /// <summary>Bir süsün modeli, yeri ve (yere duruyorsa) çarpışma kutusu.</summary>
        public readonly struct Ornament
        {
            public Ornament(string model, KitRoom room, Vector3 position, float yaw, Vector3 collider = default)
            {
                Model = model;
                Room = room;
                Position = position;
                Yaw = yaw;
                Collider = collider;
            }

            public string Model { get; }

            public KitRoom Room { get; }

            public Vector3 Position { get; }

            public float Yaw { get; }

            /// <summary>Sıfırsa çarpışma yok: tezgah üstündekiler düğmelere bakışı, kilim yürüyüşü engellemesin.</summary>
            public Vector3 Collider { get; }
        }

        public static readonly IReadOnlyList<Ornament> Items = new[]
        {
            // Kedi: vitrinin iç kenarında, kapı yolunun dışında.
            new Ornament("Shop_Cat", KitRoom.Laundromat, new Vector3(2.85f, 0f, 0.34f), 15f, new Vector3(0.18f, 0.32f, 0.26f)),

            // Tezgahın müşteri yanı; düğmelerin, terminalin ve oyun kedisinin yeri boş kalır.
            new Ornament("Ledger_Open", KitRoom.Laundromat, new Vector3(-2.24f, 1.11f, 2.62f), 270f),
            new Ornament("Ledger_Closed", KitRoom.Laundromat, new Vector3(-2.24f, 1.11f, 2.14f), 262f),
            new Ornament("Notebook", KitRoom.Laundromat, new Vector3(-2.24f, 1.11f, 1.82f), 280f),
            new Ornament("Newspaper", KitRoom.Laundromat, new Vector3(0.62f, 0.46f, 5.84f), 60f),

            new Ornament("Decor_Rug", KitRoom.BackRoom, new Vector3(-3.15f, 0f, 15.15f), 0f),
            new Ornament("Decor_Lamp", KitRoom.BackRoom, new Vector3(-5.65f, 0f, 16.6f), 0f, new Vector3(0.3f, 1.6f, 0.3f)),
            new Ornament("Painting_Duck", KitRoom.BackRoom, new Vector3(-3.6f, 1.75f, 14.21f), 0f)
        };

        [MenuItem("MrWashee/Kurulum/Süs Eşyaları")]
        public static void Run()
        {
            foreach (var room in new[] { KitRoom.Laundromat, KitRoom.BackRoom })
            {
                Build(room);
            }

            Debug.Log("[OrnamentSetup] Tamam: " + Items.Count + " süs.");
        }

        private static void Build(KitRoom room)
        {
            var path = CozyKitSetup.RoomPrefabPath(room);
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var old = root.transform.Find(LookName);
                if (old != null)
                {
                    Object.DestroyImmediate(old.gameObject);
                }

                var look = new GameObject(LookName).transform;
                look.SetParent(root.transform, false);
                foreach (var item in Items)
                {
                    if (item.Room == room)
                    {
                        Add(look, item);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>FBX kökünün kendi dönüşü bozulmasın diye model bir ara nesnenin altında durur.</summary>
        private static void Add(Transform look, Ornament item)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(CozyKitSetup.ModelPath(item.Model));
            if (asset == null)
            {
                Debug.LogError("[OrnamentSetup] Model yok: " + item.Model);
                return;
            }

            var pivot = new GameObject(item.Model).transform;
            pivot.SetParent(look, false);
            pivot.SetPositionAndRotation(item.Position, Quaternion.Euler(0f, item.Yaw, 0f));
            foreach (var r in ((GameObject)PrefabUtility.InstantiatePrefab(asset, pivot)).GetComponentsInChildren<Renderer>())
            {
                r.shadowCastingMode = item.Collider == Vector3.zero ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }

            if (item.Collider != Vector3.zero)
            {
                var box = pivot.gameObject.AddComponent<BoxCollider>();
                box.size = item.Collider;
                box.center = new Vector3(0f, item.Collider.y / 2f, 0f);
            }
        }
    }
}
