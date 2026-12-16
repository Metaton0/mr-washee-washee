using FishNet.Object;
using UnityEngine;

namespace MrWashee.Networking
{
    /// <summary>
    /// Host oturumu açınca bir kez, tüm oturum boyunca (global) doğan ağ servisleri. Ör. Roles'un <c>RoleService</c>'i.
    /// &gt; Öneri: bir sistemin oturum boyu yaşayan servisi buraya eklenir; Networking o sistemi tanımaz.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Networking/Session Services Config", fileName = "SessionServicesConfig")]
    public sealed class SessionServicesConfig : ScriptableObject
    {
        [SerializeField] private NetworkObject[] _services = new NetworkObject[0];

        public NetworkObject[] Services => _services;
    }
}
