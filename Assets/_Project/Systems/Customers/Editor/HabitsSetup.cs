using MrWashee.Shared;
using MrWashee.Venue;
using UnityEditor;
using UnityEngine;

namespace MrWashee.Customers.Editor
{
    /// <summary>
    /// Oyun testinden sonraki müşteri davranışlarını kurar (öneri): oturma yerleri (bekleme sandalyeleri, bar tabureleri),
    /// alışkanlık sayıları, tiplerin gazino huyları, kendi kendine söylenen cümleler ve tezgahtaki seçenekler. Tezgah üstündeki eski
    /// üç düğme kapatılır; seçim müşterinin kendisinde. Ayarlanmış sayının üstüne yazmaz, tekrar çalıştırmak güvenli.
    /// Menü <c>MrWashee/Kurulum/Müşteri Alışkanlıkları</c>.
    /// </summary>
    public static class HabitsSetup
    {
        private const string Systems = "Assets/_Project/Systems/";
        private const string FlowPath = Systems + "Customers/Data/CustomerFlowConfig.asset";
        private const string DeskPath = Systems + "Entry/Prefabs/EntryDesk.prefab";
        private const string EntryPath = Systems + "Entry/Data/EntryConfig.asset";

        /// <summary>Tezgah üstündeki eski yönlendirme düğmeleri.</summary>
        public static readonly string[] OldButtons = { "RouteMachine", "RouteCasino", "RouteRefuse" };

        // Ortadaki yuvarlak bekleme adasının (Laundromat_Island) minderi: yönler dışa bakar, gazetenin durduğu yer (~104 derece) boş.
        // Duvardaki dörtlü sandalye baştan kapalı bölümde olduğu için kullanılmaz (#155).
        private static readonly Vector3 Island = new Vector3(0f, 0f, 6f);
        private const float IslandSeatRadius = 0.61f;
        private static readonly float[] IslandYaws = { 45f, 160f, 270f, 215f, 330f };

        // Yan yana iki tabureye en son oturulur.
        private static readonly Pose[] Stools =
        {
            new Pose(new Vector3(-5.6f, 0f, 22.28f), Quaternion.identity), new Pose(new Vector3(-3.45f, 0f, 22.24f), Quaternion.identity),
            new Pose(new Vector3(-5.08f, 0f, 22.2f), Quaternion.identity)
        };

        private static readonly (CustomerMoment Moment, string Key, string[][] Lines)[] Moments =
        {
            (CustomerMoment.WaitsForMachine, "moment.wait", new[]
            {
                new[] { "Tamam, otururum. Makine boşalınca geçerim.", "Fine, I'll sit. I'll go when one frees up." },
                new[] { "Beklerim. Çoraplarım da bekler.", "I can wait. So can my socks." }
            }),
            (CustomerMoment.GotMachine, "moment.gotmachine", new[]
            {
                new[] { "Oh, makine boşaldı.", "Oh good, a machine's free." },
                new[] { "Sıra bende, kimse kapmasın.", "My turn, nobody touch it." }
            }),
            (CustomerMoment.Surprised, "moment.surprised", new[]
            {
                new[] { "Burası kurutma bölümü mü?", "Is this the drying section?" },
                new[] { "Bu kadar masa çamaşır katlamak için mi?", "All these tables just for folding laundry?" }
            }),
            (CustomerMoment.StaysToPlay, "moment.stays", new[]
            {
                new[] { "Çamaşır bekler. Bir el oynarım.", "Laundry can wait. One hand." },
                new[] { "Kimseye söylemem, bana da yer açın.", "I won't tell anyone. Make some room." }
            }),
            (CustomerMoment.BackToCounter, "moment.back", new[]
            {
                new[] { "Ben sadece çamaşır yıkatacaktım.", "I only came to wash my clothes." },
                new[] { "Yanlış kapı. Makine nerede?", "Wrong door. Where are the machines?" }
            }),
            (CustomerMoment.AloneAtBar, "moment.alone", new[]
            {
                new[] { "Tek başıma oynanmaz. Barda beklerim.", "Can't play alone. I'll wait at the bar." },
                new[] { "Masaya biri gelsin, kalkarım. O zamana kadar içerim.", "I'll get up when someone sits down. Until then, I drink." }
            }),
            (CustomerMoment.FoundCompany, "moment.company", new[]
            {
                new[] { "Hah, oynayacak biri geldi.", "Ah, somebody to play with." },
                new[] { "Bardağı bırakıyorum, masaya geçiyorum.", "Leaving the glass, taking a seat." }
            }),
            (CustomerMoment.Offended, "moment.offended", new[]
            {
                new[] { "Ben bunun için gelmedim.", "That's not what I came for." },
                new[] { "Beni başkasıyla karıştırdın galiba.", "You must have me mixed up with someone." }
            }),
            (CustomerMoment.GaveUp, "moment.gaveup", new[]
            {
                new[] { "Yeter, başka yere gidiyorum.", "That's it, I'm going somewhere else." },
                new[] { "Bu kadar beklenmez.", "Nobody waits this long." }
            }),
            (CustomerMoment.DeniesCheating, "moment.denies", new[]
            {
                new[] { "Ben mi? Ne gördün, söyle.", "Me? Tell me what you saw." },
                new[] { "Kanıtın yok. Elime bakarken yakala.", "You've got no proof. Catch me in the act." }
            }),
            (CustomerMoment.FalselyAccused, "moment.accused", new[]
            {
                new[] { "Bana hileci diyorsun ha? Bir daha gelmem.", "You're calling me a cheat? I'm never coming back." },
                new[] { "Temiz oynuyordum. Ayıp ettin.", "I was playing clean. Shame on you." }
            }),
            (CustomerMoment.CaughtCheating, "moment.caught", new[]
            {
                new[] { "Tamam, bağırma. Gidiyorum.", "Alright, keep your voice down. I'm going." },
                new[] { "O kart oraya nasıl girdi ben de bilmiyorum.", "I have no idea how that card got there." }
            })
        };

        private static readonly string[][] BarTalk =
        {
            new[] { "Masaya biri otursa da oynasak.", "Wish someone would sit down so we could play." },
            new[] { "İçki iyi, kart daha iyi.", "The drink's good. Cards are better." },
            new[] { "Tek başına oynayıp kaybeden gördüm. Ayıp oluyor.", "I once saw a man lose playing alone. Embarrassing." }
        };

        private static readonly string[][] Calls =
        {
            new[] { "Kimse yok mu?", "Anyone here?" },
            new[] { "Pardon, bakar mısınız?", "Excuse me, a little help?" },
            new[] { "Dükkan açık değil mi?", "You're open, right?" }
        };

        // (asset, masada yalnız oynamaz, yanlışlıkla girince kalma olasılığı, tezgaha geri döner)
        private static readonly (string Asset, bool Company, float Curiosity, bool Back)[] Types =
        {
            ("RegularCustomer", true, 0f, false), ("PersistentCustomer", true, 0f, false), ("WeddingGuest", true, 0f, false),
            ("CelebrityGuest", true, 0f, false), ("GluttonCustomer", false, 0f, false), ("LaundryCustomer", false, 0.5f, true),
            ("CopCustomer", false, 0f, false)
        };

        [MenuItem("MrWashee/Kurulum/Müşteri Alışkanlıkları")]
        public static void Run()
        {
            TalkSetup.AddText(LocTables.UI, "entry.choice.wait", "Otursun, makine boşalınca geçsin", "Seat them until a machine is free");
            SetUpFlow();
            SetUpTypes();
            PlaceAnchors("Laundromat", VenueAnchors.WaitingChairPrefix, IslandSeats());
            PlaceAnchors("Bar", VenueAnchors.BarStoolPrefix, Stools);
            TurnOffButtons();

            var talk = new SerializedObject(AssetDatabase.LoadAssetAtPath<SmallTalkConfig>(TalkSetup.ConfigPath));
            TalkSetup.SetLines(talk.FindProperty("_atBar"), LocTables.Customers, "talk.bar", BarTalk);
            talk.ApplyModifiedPropertiesWithoutUndo();

            var entry = new SerializedObject(AssetDatabase.LoadAssetAtPath<ScriptableObject>(EntryPath));
            TalkSetup.SetLines(entry.FindProperty("_callLineKeys"), LocTables.Customers, "entry.call", Calls);
            entry.ApplyModifiedPropertiesWithoutUndo();

            EditorUtility.SetDirty(AssetDatabase.LoadAssetAtPath<ScriptableObject>(Systems + "Bar/Data/BarConfig.asset"));
            AssetDatabase.SaveAssets();
            Debug.Log("[HabitsSetup] Tamam");
        }

        private static void SetUpFlow()
        {
            var flow = new SerializedObject(AssetDatabase.LoadAssetAtPath<CustomerFlowConfig>(FlowPath));
            var habits = flow.FindProperty("_habits");
            if (habits.FindPropertyRelative(nameof(CustomerHabits.LoadSeconds)).floatValue <= 0f)
            {
                Set(habits, nameof(CustomerHabits.LoadSeconds), 6f);
                Set(habits, nameof(CustomerHabits.UnloadSeconds), 9f);
                Set(habits, nameof(CustomerHabits.ChairShare), 0.5f);
                Set(habits, nameof(CustomerHabits.FloorShare), 0.25f);
                habits.FindPropertyRelative(nameof(CustomerHabits.SparedChairs)).intValue = 1;
                Set(habits, nameof(CustomerHabits.SeatedWaitMoodFactor), 0.4f);
                Set(habits, nameof(CustomerHabits.AloneSeconds), 12f);
                Set(habits, nameof(CustomerHabits.CompanySeconds), 1.5f);
                Set(habits, nameof(CustomerHabits.ExploreSeconds), 4f);
            }

            var rows = flow.FindProperty("_momentLines");
            rows.arraySize = Moments.Length;
            for (var i = 0; i < Moments.Length; i++)
            {
                var row = rows.GetArrayElementAtIndex(i);
                row.FindPropertyRelative(nameof(CustomerFlowConfig.MomentLines.Moment)).intValue = (int)Moments[i].Moment;
                TalkSetup.SetLines(row.FindPropertyRelative(nameof(CustomerFlowConfig.MomentLines.Keys)), LocTables.Customers, Moments[i].Key, Moments[i].Lines);
            }

            flow.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Set(SerializedProperty habits, string field, float value) => habits.FindPropertyRelative(field).floatValue = value;

        private static void SetUpTypes()
        {
            foreach (var (asset, company, curiosity, back) in Types)
            {
                var type = new SerializedObject(AssetDatabase.LoadAssetAtPath<CustomerTypeDefinition>(Systems + "Customers/Data/" + asset + ".asset"));
                type.FindProperty("_needsCompany").boolValue = company;
                type.FindProperty("_comesBack").boolValue = back;
                var chance = type.FindProperty("_casinoCuriosity");
                chance.floatValue = chance.floatValue > 0f ? chance.floatValue : curiosity;
                type.ApplyModifiedPropertiesWithoutUndo();
            }
        }

        private static Pose[] IslandSeats()
        {
            var seats = new Pose[IslandYaws.Length];
            for (var i = 0; i < seats.Length; i++)
            {
                var facing = Quaternion.Euler(0f, IslandYaws[i], 0f);
                seats[i] = new Pose(Island + facing * Vector3.forward * IslandSeatRadius, facing);
            }

            return seats;
        }

        private static void PlaceAnchors(string prefab, string prefix, Pose[] spots)
        {
            var path = Systems + "Venue/Prefabs/" + prefab + ".prefab";
            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var anchors = root.transform.Find(VenueAnchors.Root);
                for (var i = 0; i < spots.Length; i++)
                {
                    var name = VenueAnchors.Numbered(prefix, i + 1);
                    var spot = anchors.Find(name);
                    if (spot == null)
                    {
                        spot = new GameObject(name).transform;
                        spot.SetParent(anchors, false);
                    }

                    spot.localPosition = spots[i].position;
                    spot.localRotation = spots[i].rotation;
                }

                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        private static void TurnOffButtons()
        {
            var root = PrefabUtility.LoadPrefabContents(DeskPath);
            try
            {
                foreach (var name in OldButtons)
                {
                    var button = root.transform.Find(name);
                    if (button != null)
                    {
                        button.gameObject.SetActive(false);
                    }
                }

                PrefabUtility.SaveAsPrefabAsset(root, DeskPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }
}
