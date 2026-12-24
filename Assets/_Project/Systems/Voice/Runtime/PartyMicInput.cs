using System.Collections;
using FishNet;
using MetaVoiceChat.Input.Mic;
using UnityEngine;

namespace MrWashee.Voice
{
    /// <summary>
    /// MetaVoiceChat'in mikrofon girdisi, ama mikrofonu ancak oturumda ikinci bir oyuncu olunca açar
    /// (<see cref="MicRules"/>). Bir kez açılınca oturum boyunca açık kalır.
    /// </summary>
    public sealed class PartyMicInput : VcMicAudioInput
    {
        private const float CheckSeconds = 0.5f;

        public override void StartLocalPlayer() => StartCoroutine(OpenWhenSomeoneCanHear());

        private IEnumerator OpenWhenSomeoneCanHear()
        {
            var wait = new WaitForSecondsRealtime(CheckSeconds);
            while (!MicRules.NeedsMic(ConnectedPlayers()))
            {
                yield return wait;
            }

            base.StartLocalPlayer();
        }

        private static int ConnectedPlayers()
        {
            var client = InstanceFinder.ClientManager;
            return client != null ? client.Clients.Count : 0;
        }
    }
}
