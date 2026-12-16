using System;
using System.Collections.Generic;
using UnityEngine;

namespace MrWashee.Entry
{
    /// <summary>
    /// Kapı ve şifre ayarları (docs/04 "Şifre ve kapı", docs/11 "Müşteri tipleri"). Kelimeler ve cümleler metin
    /// anahtarıdır (<c>Customers</c> tablosu, TR + EN, docs/20). Yeni cümle ya da kelime: tabloya ekle, buraya yaz.
    /// </summary>
    [CreateAssetMenu(menuName = "MrWashee/Entry/Entry Config", fileName = "EntryConfig")]
    public sealed class EntryConfig : ScriptableObject
    {
        [Serializable]
        private sealed class TypeLines
        {
            [Tooltip("Müşteri tipinin sabit metin id'si (Customers, ör. laundry, regular).")]
            [SerializeField] internal string _typeId = "laundry";

            [Tooltip("Cümleye hangi kelime girer: yok, doğru şifre, yanlış kelime.")]
            [SerializeField] internal WordSource _words = WordSource.None;

            [Tooltip("Customers tablosundaki cümle anahtarları; kelime girecekse cümlede {0} durur.")]
            [SerializeField] internal List<string> _lineKeys = new List<string>();
        }

        [Tooltip("Şifre olabilecek kelimeler (Customers tablosu). Her oyunda tohumdan biri seçilir.")]
        [SerializeField] private List<string> _passwordWordKeys = new List<string>();

        [Tooltip("Yalnızca yanlış kelime olarak geçen benzer kelimeler (ısrarcı: \"Kedi…\", \"Tavuk…\").")]
        [SerializeField] private List<string> _decoyWordKeys = new List<string>();

        [SerializeField] private List<TypeLines> _typeLines = new List<TypeLines>();

        public IReadOnlyList<string> PasswordWordKeys => _passwordWordKeys;

        public IReadOnlyList<string> DecoyWordKeys => _decoyWordKeys;

        public EntrySpec CreateSpec()
        {
            var sets = new List<CustomerLineSet>();
            foreach (var lines in _typeLines)
            {
                sets.Add(new CustomerLineSet(lines._typeId, lines._words, lines._lineKeys));
            }

            return new EntrySpec(_passwordWordKeys, _decoyWordKeys, sets);
        }
    }
}
