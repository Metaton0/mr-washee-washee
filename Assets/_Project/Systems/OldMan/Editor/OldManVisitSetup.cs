using MrWashee.Shared;
using UnityEditor;
using UnityEditor.Localization;
using UnityEngine;

namespace MrWashee.OldMan.Editor
{
    /// <summary>
    /// Yaşlı adamın 2-5. gün ziyaretlerini kurar (#161, öneri): tanımlar, metinler, liste. Var olan tanım ve metin değişmez;
    /// sonra asset'lerden düzenlenir. Tekrar çalıştırmak güvenli. Menü <c>MrWashee/Kurulum/Yasli Adam Ziyaretleri</c>.
    /// </summary>
    public static class OldManVisitSetup
    {
        private const string Data = "Assets/_Project/Systems/OldMan/Data/";

        private readonly struct Visit
        {
            public readonly string Asset, Id, Fact, Note;
            public readonly int Day;
            public readonly string[] Lines;

            public Visit(string asset, string id, int day, string fact, string note, params string[] lines)
            {
                Asset = asset;
                Id = id;
                Day = day;
                Fact = fact;
                Note = note;
                Lines = lines;
            }
        }

        private static readonly Visit[] Visits =
        {
            new Visit("Day2Trouble", "day2_trouble", 2, "", "oldman.note.day2",
                "oldman.trouble.line1", "oldman.trouble.line2", "oldman.trouble.line3"),
            new Visit("Day3Gang", "day3_gang", 3, "", "oldman.note.day3",
                "oldman.gang.line1", "oldman.gang.line2", "oldman.gang.line3"),
            new Visit("Day4Paid", "day4_paid", 4, StoryFacts.GangPaid, "oldman.note.day4",
                "oldman.paid.line1", "oldman.paid.line2", "oldman.police.line1", "oldman.police.line2"),
            new Visit("Day4Won", "day4_won", 4, StoryFacts.GangFightWon, "oldman.note.day4",
                "oldman.won.line1", "oldman.won.line2", "oldman.police.line1", "oldman.police.line2"),
            new Visit("Day4Lost", "day4_lost", 4, StoryFacts.GangFightLost, "oldman.note.day4",
                "oldman.lost.line1", "oldman.lost.line2", "oldman.police.line1", "oldman.police.line2"),
            new Visit("Day4Quiet", "day4_quiet", 4, StoryFacts.GangNone, "oldman.note.day4",
                "oldman.quiet.line1", "oldman.police.line1", "oldman.police.line2"),
            new Visit("Day5Basket", "day5_basket", 5, "", "oldman.note.day5",
                "oldman.basket.line1", "oldman.basket.line2", "oldman.basket.line3", "oldman.basket.line4")
        };

        private static readonly string[][] Texts =
        {
            new[] { "oldman.trouble.line1", "İlk günü atlattınız. Kapıdan bakıp gülümsedim, haberiniz olsun.", "You survived day one. I watched from the door and smiled, just so you know." },
            new[] { "oldman.trouble.line2", "Paranın kokusunu ilk hileciler alır. Eli kucağında gezen adama iki kere bakın.", "Cheaters smell money first. If a man's hand keeps visiting his lap, look twice." },
            new[] { "oldman.trouble.line3", "Şifreyi bilmeyen de gelecek. Israr ederse kapıyı ona siz gösterin.", "People without the password will come too. If they insist, show them the door yourselves." },
            new[] { "oldman.note.day2", "Masada hileci olabilir, elleri izle. Şifreyi bilmeyen ısrarcıyı dışarı at.", "There may be a cheater at the tables, watch their hands. Throw out anyone who insists without the password." },

            new[] { "oldman.gang.line1", "Bugün pabucu parlak birkaç abi uğrar. Haraç isterler.", "A few abis with shiny shoes will drop by today. They'll want their haraç, protection money." },
            new[] { "oldman.gang.line2", "Ödersen kasa ağlar. Ödemezsen sandalyeler. Karar sizin.", "Pay, and the cash box cries. Refuse, and the chairs do. Your call." },
            new[] { "oldman.gang.line3", "Ben bir keresinde ödemedim. O perde o gün takıldı, sebebini sormayın.", "I refused once. That curtain went up the same day. Don't ask why." },
            new[] { "oldman.note.day3", "Çete haraç isteyecek. Öde ya da kavgacıyı hazır tut; kaybedersek daha çok alırlar.", "The gang will want haraç. Pay, or keep the brawler ready. If we lose, they take more." },

            new[] { "oldman.paid.line1", "Haracı ödemişsiniz. Sandalyeler sağlam, gururunuz biraz çizik.", "So you paid the haraç. The chairs are fine, your pride has a scratch." },
            new[] { "oldman.paid.line2", "Kızmıyorum. Ama mahalle kimin ödediğini unutmaz.", "I'm not angry. But the neighborhood remembers who pays." },
            new[] { "oldman.won.line1", "Çeteyi kapıya koymuşsunuz! Bakkal üç kere anlattı, her seferinde adam sayısı arttı.", "You threw the gang out! The grocer told me three times, with more men in it each time." },
            new[] { "oldman.won.line2", "Yumruğunuza sağlık. Ama böyle gürültü yalnızca bakkala gitmez.", "Bless your fists. But that kind of noise doesn't only reach the grocer." },
            new[] { "oldman.lost.line1", "Yüzünüzün haline bakın. Aynayı bir süre örtün.", "Look at the state of your faces. Cover the mirror for a while." },
            new[] { "oldman.lost.line2", "Para gider, gelir. Dükkan hâlâ ayakta, ona bakın.", "Money goes and comes back. The shop still stands, that's what counts." },
            new[] { "oldman.quiet.line1", "Çete daha hesabını sormadı. Bu mahallede sessizlik iyi haber sayılmaz.", "The gang hasn't settled with you yet. Around here, silence isn't good news." },
            new[] { "oldman.police.line1", "Mahalle konuşuyor, polis de dinliyor. Bugün uğrarlar.", "The neighborhood talks and the police listen. They'll drop by today." },
            new[] { "oldman.police.line2", "Üniforma beklemeyin, müşteri gibi gelirler. Ayakkabıya, torbaya, bir de gözün nereye kaydığına bakın.", "Don't wait for a uniform, they come as customers. Check the shoes, the bag and where the eyes wander." },
            new[] { "oldman.note.day4", "Polis müşteri kılığında uğrayacak. Çamaşırını yıka, gazinoya gönderme. O içerideyken para yıkama.", "The police will come dressed as a customer. Wash their laundry, don't send them to the gazino. No money washing while they're here." },

            new[] { "oldman.basket.line1", "Beşinci gün. Ben size üç gün vermiştim.", "Day five. I gave you three." },
            new[] { "oldman.basket.line2", "Bugün sepetli biri gelir. İçinden çorap da çıkar, servet de.", "Someone will bring a basket today. Could be socks in it, could be a fortune." },
            new[] { "oldman.basket.line3", "Masalara göz yetmiyorsa kamera takın. Kamera uyumaz, rüşvet de istemez.", "If your eyes can't cover the tables, get a camera. It never sleeps and never asks for a bribe." },
            new[] { "oldman.basket.line4", "Bu dükkanı neden size verdiğimi bir gün sorarsınız. O güne kadar anahtarı kaybetmeyin.", "One day you'll ask why I gave this shop to you. Until then, don't lose the keys." },
            new[] { "oldman.note.day5", "Sepeti açmadan para mı çamaşır mı bilinmez. Kamera masaları izlemeyi kolaylaştırır.", "You never know if a basket holds money or laundry until it's open. A camera makes the tables easier to watch." }
        };

        [MenuItem("MrWashee/Kurulum/Yasli Adam Ziyaretleri")]
        public static void Run()
        {
            AddTexts();
            var config = new SerializedObject(AssetDatabase.LoadAssetAtPath<OldManConfig>(Data + "OldManConfig.asset"));
            var list = config.FindProperty("_visits");
            foreach (var visit in Visits)
            {
                AddToList(list, EnsureVisit(visit));
            }

            config.ApplyModifiedPropertiesWithoutUndo();
            AssetDatabase.SaveAssets();
            Debug.Log("[OldManVisitSetup] Tamam");
        }

        private static OldManVisitDefinition EnsureVisit(Visit visit)
        {
            var path = Data + "Visits/" + visit.Asset + ".asset";
            var asset = AssetDatabase.LoadAssetAtPath<OldManVisitDefinition>(path);
            if (asset != null)
            {
                return asset;
            }

            asset = ScriptableObject.CreateInstance<OldManVisitDefinition>();
            AssetDatabase.CreateAsset(asset, path);
            var so = new SerializedObject(asset);
            so.FindProperty("_visitId").stringValue = visit.Id;
            so.FindProperty("_triggerDay").intValue = visit.Day;
            so.FindProperty("_requiredFact").stringValue = visit.Fact;
            so.FindProperty("_noteKey").stringValue = visit.Note;
            var lines = so.FindProperty("_lineKeys");
            lines.arraySize = visit.Lines.Length;
            for (var i = 0; i < visit.Lines.Length; i++)
            {
                lines.GetArrayElementAtIndex(i).stringValue = visit.Lines[i];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            return asset;
        }

        private static void AddToList(SerializedProperty list, Object asset)
        {
            for (var i = 0; i < list.arraySize; i++)
            {
                if (list.GetArrayElementAtIndex(i).objectReferenceValue == asset)
                {
                    return;
                }
            }

            list.arraySize++;
            list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = asset;
        }

        private static void AddTexts()
        {
            var collection = LocalizationEditorSettings.GetStringTableCollection(LocTables.OldMan);
            foreach (var row in Texts)
            {
                if (collection.SharedData.GetEntry(row[0]) == null)
                {
                    collection.SharedData.AddKey(row[0]);
                }

                foreach (var table in collection.StringTables)
                {
                    if (string.IsNullOrEmpty(table.GetEntry(row[0])?.Value))
                    {
                        table.AddEntry(row[0], table.LocaleIdentifier.Code == "tr" ? row[1] : row[2]);
                    }

                    EditorUtility.SetDirty(table);
                }
            }

            EditorUtility.SetDirty(collection.SharedData);
        }
    }
}
