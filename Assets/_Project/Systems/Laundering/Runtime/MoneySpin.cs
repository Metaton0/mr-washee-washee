using System.Collections.Generic;
using MrWashee.Machines;
using UnityEngine;

namespace MrWashee.Laundering
{
    /// <summary>
    /// Makinenin camında dönen kirli para (docs/04 "Para çuvalı"): banknotlar köpükle savrulur, yük bitince kapaktan birkaç
    /// temiz banknot saçılır. Para çuvalı boş makineye yaklaşınca ve yük bitince kapak açılır (<see cref="MachineDoor"/>). Yerel oyuncu çuval taşırken boş makinenin önünde içeri uçan bir banknot yeri gösterir.
    /// Yalnızca görünüş; durumu <see cref="LaundryMachineInteractable"/>'dan okur, her makinede kendi başına çalışır.
    /// </summary>
    public sealed class MoneySpin : MonoBehaviour
    {
        private const int NoteCount = 12;
        private const int FoamCount = 10;
        private const int BurstCount = 7;

        // Çamaşır makinesi modelinin ölçüleri (Washer_*): camın arkası boş bir kovandır. Ön yüz -X.
        private static readonly Vector3 Glass = new Vector3(-0.31f, -0.022f, 0f);
        private const float DrumRadius = 0.125f;
        private const float DrumDepth = 0.2f;

        private static readonly Vector3 NoteSize = new Vector3(0.003f, 0.034f, 0.07f);
        private const float TurnsPerSecond = 0.55f;
        private const float BurstSeconds = 0.9f;

        /// <summary>Makinenin modeli, makine nesnesine yatayda en fazla bu kadar uzaktadır (m); makineler 1 m arayladır.</summary>
        private const float ModelDistance = 0.45f;
        private const float DoorSearchSeconds = 1f;
        private const float HintSeconds = 1f;

        private readonly List<MachineDoor> _doors = new List<MachineDoor>();
        private LaunderingConfig _config;
        private float _doorSearchIn;
        private LaundryMachineInteractable _machine;
        private GameObject _drum;
        private Transform[] _notes;
        private Transform[] _foam;
        private Transform[] _burst;
        private Transform _hint;
        private bool _spinning;
        private float _burstAge = BurstSeconds;
        private float _angle;

        /// <summary>Makinenin kapağı (dünya).</summary>
        public static Vector3 DoorOf(LaundryMachineInteractable machine) => machine.transform.TransformPoint(Glass);

        /// <summary>Makineye bir kez takar; sahneye ve prefab'a dokunmaz.</summary>
        public static void Attach(LaundryMachineInteractable machine, LaunderingConfig config)
        {
            if (machine.GetComponentInChildren<MoneySpin>(true) != null)
            {
                return;
            }

            var root = new GameObject("MoneySpin");
            root.transform.SetParent(machine.transform, false);
            root.AddComponent<MoneySpin>().Build(machine, config);
        }

        private void Build(LaundryMachineInteractable machine, LaunderingConfig config)
        {
            _machine = machine;
            _config = config;
            _drum = new GameObject("Drum");
            _drum.transform.SetParent(transform, false);
            _drum.transform.localPosition = Glass + Vector3.right * (DrumDepth / 2f + 0.03f);
            _notes = Parts(PrimitiveType.Cube, NoteCount, _drum.transform, config.NoteMaterial);
            _foam = Parts(PrimitiveType.Sphere, FoamCount, _drum.transform, config.FoamMaterial);
            _burst = Parts(PrimitiveType.Cube, BurstCount, transform, config.NoteMaterial);
            _hint = Parts(PrimitiveType.Cube, 1, transform, config.NoteMaterial)[0];
            foreach (var note in _notes)
            {
                note.localScale = NoteSize;
            }

            _drum.SetActive(false);
            _hint.gameObject.SetActive(false);
            SetBurst(false);
        }

        private static Transform[] Parts(PrimitiveType shape, int count, Transform parent, Material material)
        {
            var parts = new Transform[count];
            for (var i = 0; i < count; i++)
            {
                var part = GameObject.CreatePrimitive(shape);
                var body = part.GetComponent<Collider>();
                body.enabled = false;
                Destroy(body);
                part.transform.SetParent(parent, false);
                var view = part.GetComponent<MeshRenderer>();
                view.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                if (material != null)
                {
                    view.sharedMaterial = material;
                }

                parts[i] = part.transform;
            }

            return parts;
        }

        private void Update()
        {
            if (_machine == null)
            {
                return;
            }

            if (_machine.IsLaundering != _spinning)
            {
                _spinning = _machine.IsLaundering;
                _drum.SetActive(_spinning);
                if (!_spinning)
                {
                    _burstAge = 0f;
                    SetBurst(true);
                }
            }

            if (_spinning)
            {
                Spin();
            }

            if (_burstAge < BurstSeconds)
            {
                Burst();
            }

            ShowHint(MoneySack.CarriedLocally && _machine.IsFree);
            MoveDoors();
        }

        /// <summary>Çuval yaklaşınca ve içeri girerken açık, para dönerken kapalı, temiz para saçılırken yine açık.</summary>
        private void MoveDoors()
        {
            if (_doors.Count == 0 && !FindDoors())
            {
                return;
            }

            var open = _burstAge < BurstSeconds || MoneySack.IsComing(_machine, _config.DoorOpenDistance);
            foreach (var door in _doors)
            {
                if (door != null)
                {
                    door.Open = open;
                }
            }
        }

        /// <summary>Modeller başka sahnededir ve sonradan gelebilir: bulunana kadar arada bir aranır. Her seviyenin modeli ayrıdır.</summary>
        private bool FindDoors()
        {
            _doorSearchIn -= Time.deltaTime;
            if (_doorSearchIn > 0f)
            {
                return false;
            }

            _doorSearchIn = DoorSearchSeconds;
            foreach (var model in FindObjectsByType<MeshFilter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var way = model.transform.position - _machine.transform.position;
                way.y = 0f;
                if (way.magnitude > ModelDistance)
                {
                    continue;
                }

                var door = MachineDoor.Attach(model, _config);
                if (door != null)
                {
                    _doors.Add(door);
                }
            }

            return _doors.Count > 0;
        }

        private void Spin()
        {
            _angle += Time.deltaTime * TurnsPerSecond * 2f * Mathf.PI;
            for (var i = 0; i < _notes.Length; i++)
            {
                // Kovan kaldırır, tepeye gelen banknot içeri dökülür: yarıçap tepede daralır.
                var a = _angle * (1f + 0.15f * (i % 3)) + i * 2.4f;
                var fall = Mathf.Clamp01(Mathf.Sin(a));
                var r = DrumRadius * Mathf.Lerp(0.78f, 0.25f, fall * fall);
                _notes[i].localPosition = new Vector3(Lane(i, _notes.Length), Mathf.Sin(a) * r, Mathf.Cos(a) * r);
                _notes[i].localRotation = Quaternion.Euler(a * Mathf.Rad2Deg * -1f + 90f, 25f * Mathf.Sin(a * 1.7f + i), 20f * Mathf.Cos(a * 1.3f + i));
            }

            for (var i = 0; i < _foam.Length; i++)
            {
                var a = -_angle * 0.35f + i * 0.63f;
                var r = DrumRadius * 0.82f;
                _foam[i].localPosition = new Vector3(Lane(i * 7 % _foam.Length, _foam.Length), -Mathf.Abs(Mathf.Cos(a)) * r, Mathf.Sin(a) * r);
                _foam[i].localScale = Vector3.one * (0.022f + 0.012f * Mathf.Sin(_angle * 1.5f + i * 1.9f));
            }
        }

        private static float Lane(int index, int count) => ((index + 0.5f) / count - 0.5f) * DrumDepth;

        private void Burst()
        {
            _burstAge += Time.deltaTime;
            var t = _burstAge;
            for (var i = 0; i < _burst.Length; i++)
            {
                var side = (i - (_burst.Length - 1) / 2f) / _burst.Length;
                var speed = new Vector3(-0.7f - 0.12f * (i % 3), 1.1f + 0.25f * (i * 5 % 4), side * 1.3f);
                _burst[i].localPosition = Glass + speed * t + Vector3.down * (2f * t * t);
                _burst[i].localRotation = Quaternion.Euler(t * 420f + i * 40f, t * 300f, i * 55f);
                _burst[i].localScale = NoteSize * Mathf.Clamp01((BurstSeconds - t) * 5f);
            }

            if (_burstAge >= BurstSeconds)
            {
                SetBurst(false);
            }
        }

        private void SetBurst(bool on)
        {
            foreach (var note in _burst)
            {
                note.gameObject.SetActive(on);
            }
        }

        private void ShowHint(bool show)
        {
            if (_hint.gameObject.activeSelf != show)
            {
                _hint.gameObject.SetActive(show);
            }

            if (!show)
            {
                return;
            }

            var t = Mathf.Repeat(Time.time, HintSeconds) / HintSeconds;
            _hint.localPosition = Glass + Vector3.left * Mathf.Lerp(0.34f, 0.02f, t * t);
            _hint.localScale = NoteSize * (2.2f * Mathf.Clamp01((1f - t) * 4f));
        }
    }
}
