using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class SharedAssemblyTests
    {
        [Test]
        public void SharedAssembly_IsReferenceable()
        {
            Assert.AreEqual("MrWashee.Shared", SharedAssembly.Name);
        }
    }
}