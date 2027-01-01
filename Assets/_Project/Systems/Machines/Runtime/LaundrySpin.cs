using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Machines
{
    /// <summary>
    /// Yıkayan makinenin camında dönen çamaşır (#218). Yalnızca görünüş; durumu <see cref="LaundryMachineInteractable.Laundry"/>'den
    /// okur, her makinede kendi başına döner. Dönen parayı Laundering gösterir.
    /// </summary>
    public sealed class LaundrySpin : MonoBehaviour
    {
        private readonly List<Transform> _clothes = new List<Transform>();
        private readonly List<Transform> _foam = new List<Transform>();
        private LaundryMachineInteractable _machine;
        private TumbleSettings _settings;
        private GameObject _load;
        private float _turn;
        private float _speed;

        /// <summary>Makineye takar; sahneye ve prefab'a dokunmaz.</summary>
        public static LaundrySpin Attach(LaundryMachineInteractable machine, in TumbleSettings settings)
        {
            var spin = new GameObject("LaundrySpin").AddComponent<LaundrySpin>();
            spin.transform.SetParent(machine.transform, false);
            spin._machine = machine;
            spin._settings = settings;
            spin._turn = machine.MachineIndex * 1.7f; // Yan yana makineler aynı anda aynı görünmesin.
            return spin;
        }

        private void Update() => Show(_machine.Laundry, Time.deltaTime);

        /// <summary>Çamaşırı gösterir ve döndürür.</summary>
        public void Show(LaundryLoad load, float deltaTime)
        {
            var visible = load != LaundryLoad.None && _settings.Model != null;
            if (_load == null)
            {
                if (!visible)
                {
                    return;
                }

                Build();
            }

            if (_load.activeSelf != visible)
            {
                _load.SetActive(visible);
                _speed = 0f;
            }

            if (!visible)
            {
                return;
            }

            _speed = Mathf.MoveTowards(_speed, load == LaundryLoad.Turning ? 1f : 0f, deltaTime / _settings.SpinUpSeconds);
            _turn += deltaTime * _speed * _settings.TurnsPerSecond * 2f * Mathf.PI;
            for (var i = 0; i < _clothes.Count; i++)
            {
                var pose = DrumTumble.Cloth(i, _clothes.Count, _turn, _settings);
                _clothes[i].localPosition = pose.position;
                _clothes[i].localRotation = pose.rotation;
            }

            for (var i = 0; i < _foam.Count; i++)
            {
                _foam[i].localPosition = DrumTumble.Foam(i, _foam.Count, _turn, _settings);
            }
        }

        private void Build()
        {
            _load = new GameObject("Load");
            _load.transform.SetParent(transform, false);
            foreach (var part in Instantiate(_settings.Model, _load.transform, false).GetComponentsInChildren<MeshRenderer>())
            {
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.transform.SetParent(_load.transform, false);
                part.transform.localScale *= _settings.Scale;
                (part.name.StartsWith("Foam", StringComparison.Ordinal) ? _foam : _clothes).Add(part.transform);
            }
        }
    }
}
