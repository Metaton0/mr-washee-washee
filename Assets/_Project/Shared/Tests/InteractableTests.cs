using System.Collections.Generic;
using NUnit.Framework;

namespace MrWashee.Shared.Tests
{
    public class InteractableTests
    {
        private sealed class FakeDoor : IInteractable
        {
            public readonly List<PlayerId> Calls = new List<PlayerId>();
            public bool Locked;

            public string PromptKey => "player.prompt.use";

            public bool CanInteract(PlayerId actor) => !Locked;

            public void Interact(PlayerId actor) => Calls.Add(actor);
        }

        [Test]
        public void PromptKey_ExampleKey_IsValidTextKey()
        {
            Assert.IsTrue(TextKey.IsValid(new FakeDoor().PromptKey));
        }

        [Test]
        public void Interact_CalledThroughInterface_ReceivesActor()
        {
            var door = new FakeDoor();
            IInteractable target = door;

            if (target.CanInteract(new PlayerId(2)))
            {
                target.Interact(new PlayerId(2));
            }

            CollectionAssert.AreEqual(new[] { new PlayerId(2) }, door.Calls);
        }

        [Test]
        public void CanInteract_False_CallerSkipsInteract()
        {
            var door = new FakeDoor { Locked = true };
            IInteractable target = door;

            if (target.CanInteract(new PlayerId(1)))
            {
                target.Interact(new PlayerId(1));
            }

            Assert.IsEmpty(door.Calls);
        }
    }
}
