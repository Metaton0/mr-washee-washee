using System.Linq;
using NUnit.Framework;
using UnityEditor;

namespace MrWashee.DayCycle.Tests
{
    /// <summary>#30: 5. gün sepetli müşteriyi getirir ve oyunun gün listesinde.</summary>
    public sealed class Day5WiringTests
    {
        private const string Day5Path = "Assets/_Project/Systems/DayCycle/Data/Day5.asset";

        [Test]
        public void Day5_IsDayFive_BringsBasketCarrier_AndInTheSessionDayList()
        {
            var day5 = AssetDatabase.LoadAssetAtPath<DayDefinition>(Day5Path);
            Assert.IsNotNull(day5);
            Assert.AreEqual(5, day5.DayNumber);
            Assert.IsTrue(day5.Events.Any(e => e.EventId == "basket_carrier"), "5. günde sepetli yok.");
            Assert.Less(day5.Events.First(e => e.EventId == "basket_carrier").TimeSeconds, day5.OpenDurationSeconds);
            var session = System.IO.File.ReadAllText("Assets/_Project/Systems/Session/Data/SessionConfig.asset");
            StringAssert.Contains(AssetDatabase.AssetPathToGUID(Day5Path), session);
        }
    }
}
