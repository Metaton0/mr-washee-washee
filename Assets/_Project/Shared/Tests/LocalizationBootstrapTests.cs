using System.Reflection;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace MrWashee.Shared.Tests
{
    /// <summary>
    /// Ana menüye ikinci kez dönülünce sahnedeki ikinci <see cref="LocalizationBootstrap"/> kopyası
    /// kendini yok ediyordu; TR/EN düğmeleri o kopyayı hedeflediği için çalışmaz oluyordu (#63 notu).
    /// </summary>
    public class LocalizationBootstrapTests
    {
        private sealed class FakeStore : ILanguageStore
        {
            public string Load() => null;

            public void Save(string code)
            {
            }
        }

        private LanguageController _previous;
        private GameObject _go;

        [SetUp]
        public void SetUp()
        {
            _previous = LocalizationBootstrap.Controller;
        }

        [TearDown]
        public void TearDown()
        {
            SetController(_previous);
            if (_go != null)
            {
                Object.DestroyImmediate(_go);
            }
        }

        [Test]
        public void Awake_WhenAlreadyInitialized_DoesNotDestroyTheDuplicate()
        {
            // Arrange: ilk kopya kurulmuş (Controller dolu), ana menü yeniden yüklendi
            var first = new LanguageController(new FakeStore());
            SetController(first);
            _go = new GameObject("LocalizationBootstrap (ikinci)");
            var duplicate = _go.AddComponent<LocalizationBootstrap>();

            // Act
            InvokeAwake(duplicate);

            // Assert: Destroy çağrılmadı (EditMode'da Destroy hata log'u düşer) ve kurulum tekrarlanmadı
            LogAssert.NoUnexpectedReceived();
            Assert.IsTrue(duplicate != null && _go != null);
            Assert.AreSame(first, LocalizationBootstrap.Controller);
        }

        private static void SetController(LanguageController controller) =>
            typeof(LocalizationBootstrap).GetProperty(nameof(LocalizationBootstrap.Controller))
                .SetValue(null, controller);

        private static void InvokeAwake(LocalizationBootstrap bootstrap) =>
            typeof(LocalizationBootstrap).GetMethod("Awake", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(bootstrap, null);
    }
}
