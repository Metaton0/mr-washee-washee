using MrWashee.Shared;
using NUnit.Framework;

namespace MrWashee.Cctv.Tests
{
    public class CctvDeskTests
    {
        private static readonly PlayerId A = new PlayerId(1);
        private static readonly PlayerId B = new PlayerId(2);

        [Test]
        public void CannotSit_WithoutCctv_OrPermission()
        {
            var desk = new CctvDesk(3);
            Assert.IsFalse(desk.TrySit(A, owned: false, allowed: true));
            Assert.IsFalse(desk.TrySit(A, owned: true, allowed: false));
            Assert.IsFalse(desk.IsOccupied);
        }

        [Test]
        public void OnePersonAtATime()
        {
            var desk = new CctvDesk(3);
            Assert.IsTrue(desk.TrySit(A, true, true));
            Assert.IsFalse(desk.TrySit(B, true, true));
            Assert.IsTrue(desk.IsWatching(A));
            Assert.IsFalse(desk.IsWatching(B));
        }

        [Test]
        public void OnlyOccupantControls_AndLeaves()
        {
            var desk = new CctvDesk(3);
            desk.TrySit(A, true, true);

            Assert.IsFalse(desk.SelectCamera(B, 2));
            Assert.IsFalse(desk.Leave(B));
            Assert.IsTrue(desk.SelectCamera(A, 2));
            Assert.AreEqual(2, desk.CameraIndex);
            Assert.IsTrue(desk.Leave(A));
            Assert.IsFalse(desk.IsOccupied);
            Assert.IsTrue(desk.TrySit(B, true, true));
            Assert.AreEqual(0, desk.CameraIndex, "Oturunca ilk kamera");
        }

        [Test]
        public void SelectCamera_OutOfRange_Ignored()
        {
            var desk = new CctvDesk(3);
            desk.TrySit(A, true, true);
            Assert.IsFalse(desk.SelectCamera(A, 3));
            Assert.IsFalse(desk.SelectCamera(A, -1));
            Assert.AreEqual(0, desk.CameraIndex);
        }

        [Test]
        public void StepCamera_Wraps()
        {
            var desk = new CctvDesk(3);
            desk.TrySit(A, true, true);
            desk.StepCamera(A, -1);
            Assert.AreEqual(2, desk.CameraIndex);
            desk.StepCamera(A, 1);
            Assert.AreEqual(0, desk.CameraIndex);
        }

        [Test]
        public void Clear_FreesSeat()
        {
            var desk = new CctvDesk(3);
            desk.TrySit(A, true, true);
            desk.Clear();
            Assert.IsFalse(desk.IsOccupied);
        }
    }
}
