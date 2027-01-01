using System;
using MrWashee.Characters;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Player.Editor
{
    /// <summary>
    /// Eller eşyaya değsin (#186): sopa ve şişenin sapını, kişilerin yakasını işaretler; oyuncunun karakterine tutulan eşyayı
    /// izleyen kolları bağlar. Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Eller</c>; kapalıyken
    /// <c>-batchmode -executeMethod MrWashee.Player.Editor.HandsSetup.Run -quit</c>.
    /// </summary>
    public static class HandsSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        public const string PlayerPath = Systems + "Player/Prefabs/Player.prefab";

        /// <summary>Oyuncu kapsülü zeminden bu kadar yukarıda durur (CharacterController "Skin Width").</summary>
        private const float PlayerGroundOffset = 0.08f;

        /// <summary>Tutma yeri elle belirlenen eşya: sap ya da yaka, nesnenin kendi yerine göre (m).</summary>
        public sealed class Grip
        {
            public string Path;
            public HoldStyle Style;
            public Vector3 Point;
            public Vector3 Tip;
        }

        public static readonly Grip[] Grips =
        {
            // Sopa z boyunca uzanır, sapı +z ucunda. Şişe ağzından, dibi yukarı tutulur.
            new Grip { Path = Systems + "Combat/Prefabs/TestBat.prefab", Style = HoldStyle.OneHand, Point = new Vector3(0f, 0f, 0.3f), Tip = Vector3.back },
            new Grip { Path = Systems + "Combat/Prefabs/TestBottle.prefab", Style = HoldStyle.OneHand, Point = new Vector3(0f, 0.09f, 0f), Tip = Vector3.down },
            Collar("Customers/Prefabs/Customer.prefab"),
            Collar("Gang/Prefabs/GangMember.prefab"),
            Collar("Orders/Prefabs/OrderCourier.prefab"),
            Collar("Orders/Prefabs/OrderThief.prefab")
        };

        private static Grip Collar(string prefab) => new Grip
        {
            Path = Systems + prefab, Style = HoldStyle.Collar, Point = new Vector3(0f, 0.36f, 0.09f), Tip = Vector3.up
        };

        [MenuItem("MrWashee/Kurulum/Eller")]
        public static void Run()
        {
            foreach (var grip in Grips)
            {
                Edit(grip.Path, root =>
                {
                    var body = root.GetComponentInChildren<GrabbableBody>(true);
                    if (body == null)
                    {
                        throw new InvalidOperationException(grip.Path + " tutulamıyor: GrabbableBody yok.");
                    }

                    body.EditorSetHold(grip.Style, grip.Point, grip.Tip);
                });
            }

            Edit(PlayerPath, root =>
            {
                var character = root.GetComponent<CharacterView>();
                character.SetGroundOffset(PlayerGroundOffset);
                var carried = root.GetComponent<CarriedItemView>();
                carried = carried != null ? carried : root.AddComponent<CarriedItemView>();
                carried.EditorSetup(root.GetComponent<PlayerMovement>(), character);
                var tool = root.GetComponent<ToolWorkView>();
                tool = tool != null ? tool : root.AddComponent<ToolWorkView>();
                tool.EditorSetup(root.GetComponent<PlayerMovement>(), root.GetComponent<PlayerAvatar>(), root.GetComponentInChildren<FistsView>(true), character);
            });
            AssetDatabase.SaveAssets();
            Debug.Log("[HandsSetup] Tamam");
        }

        private static void Edit(string path, Action<GameObject> edit)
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
    }
}
