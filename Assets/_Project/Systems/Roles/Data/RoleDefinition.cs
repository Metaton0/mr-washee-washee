using MrWashee.Shared;
using UnityEngine;

namespace MrWashee.Roles
{
    /// <summary>
    /// Bir rolün verisi (docs/02): kimliği ve ekranda görünen metinlerin anahtarları.
    /// Rolün yetenekleri (kavgacının yumruğu, kasiyerin aklaması) kendi sistemlerinin config'indedir.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Roles/Role Definition", fileName = "Role")]
    public sealed class RoleDefinition : ScriptableObject
    {
        [SerializeField] private RoleId _role;
        [Tooltip("Rol adı, UI tablosundan (ör. roles.name.laundromat).")]
        [SerializeField] private string _nameKey;
        [Tooltip("Lobide rolün kısa açıklaması, UI tablosundan (ör. roles.desc.laundromat).")]
        [SerializeField] private string _descriptionKey;

        public RoleId Role => _role;
        public string Key => RoleIds.ToKey(_role);
        public string NameKey => _nameKey;
        public string DescriptionKey => _descriptionKey;

        /// <summary>Metin anahtarlarının önerilen biçimi (docs/20: sistem.yer.anlam).</summary>
        public static string DefaultNameKey(RoleId role) => $"roles.name.{RoleIds.ToKey(role)}";

        public static string DefaultDescriptionKey(RoleId role) => $"roles.desc.{RoleIds.ToKey(role)}";
    }
}
