using MrWashee.Characters;
using UnityEngine;
using UnityEngine.Rendering;

namespace MrWashee.Combat
{
    /// <summary>
    /// Yere serilen NPC'nin başında dönen plastik ördekler ve arkalarındaki silik sarı çizgi (#218). Yalnızca görünüş:
    /// her makine <see cref="CombatBody.State"/>'e bakıp kendi oynatır. Ayrı bir nesnede durur: bedenle yuvarlanmaz, hep
    /// başın üstünde yatay kalır.
    /// </summary>
    public sealed class DizzyRing : MonoBehaviour
    {
        private const int TrailPoints = 14;

        private DizzySettings _settings;
        private CharacterView _view;
        private Transform _head;
        private Transform _spin;
        private Transform[] _ducks;
        private LineRenderer[] _lines;
        private float _shown;
        private float _scale;
        private float _seconds;

        public static DizzyRing Create(CharacterView view, in DizzySettings settings)
        {
            var ring = new GameObject("DizzyRing").AddComponent<DizzyRing>();
            ring._view = view;
            ring._settings = settings;
            ring._scale = 1f;
            ring.Build();
            ring.gameObject.SetActive(false);
            return ring;
        }

        /// <summary>Kemikler bu karede yerini aldıktan sonra çağrılır.</summary>
        /// <param name="carriedHere">Sersemi bu oyuncu taşıyor: halka küçülür.</param>
        public void Tick(bool dizzy, bool carriedHere, float deltaTime)
        {
            _shown = Mathf.MoveTowards(_shown, dizzy ? 1f : 0f, deltaTime / (dizzy ? _settings.ShowSeconds : _settings.HideSeconds));
            var head = Head();
            var visible = _shown > 0f && head != null;
            if (gameObject.activeSelf != visible)
            {
                gameObject.SetActive(visible);
            }

            if (!visible)
            {
                return;
            }

            _seconds += deltaTime;
            _scale = Mathf.MoveTowards(_scale, carriedHere ? _settings.CarriedScale : 1f, deltaTime * 4f);
            var scale = _scale * Mathf.SmoothStep(0f, 1f, _shown);
            transform.position = head.position + Vector3.up * (_settings.Height * _scale);
            transform.localScale = Vector3.one * Mathf.Max(0.001f, scale);
            // Halka hafif yatık ve yavaşça yalpalar.
            transform.rotation = Quaternion.AngleAxis(_seconds * 40f, Vector3.up) * Quaternion.Euler(_settings.Tilt, 0f, 0f);
            _spin.localRotation = Quaternion.Euler(0f, _seconds * _settings.Speed, 0f);
            for (var i = 0; i < _ducks.Length; i++)
            {
                _ducks[i].localPosition = DizzyOrbit.Duck(i, _seconds, _settings).position;
                _lines[i].widthMultiplier = _settings.LineWidth * scale;
            }
        }

        private Transform Head()
        {
            if (_head == null && _view != null && _view.Visual != null)
            {
                _head = _view.Visual.Bone("Head"); // Görünüş değişince eski kemik yok olur, yenisi bulunur.
            }

            return _head;
        }

        private void Build()
        {
            _spin = new GameObject("Spin").transform;
            _spin.SetParent(transform, false);
            _ducks = new Transform[_settings.Count];
            _lines = new LineRenderer[_settings.Count];
            for (var i = 0; i < _settings.Count; i++)
            {
                var place = DizzyOrbit.Duck(i, 0f, _settings);
                var duck = new GameObject("Duck").transform; // Dönüş üst nesnede: FBX kökünün kendi dönüşü bozulmaz.
                duck.SetParent(_spin, false);
                duck.localPosition = place.position;
                duck.localRotation = place.rotation;
                duck.localScale = Vector3.one * _settings.DuckScale;
                foreach (var part in Instantiate(_settings.Duck, duck, false).GetComponentsInChildren<Renderer>())
                {
                    part.shadowCastingMode = ShadowCastingMode.Off;
                }

                _ducks[i] = duck;
                _lines[i] = Line(i);
            }
        }

        private LineRenderer Line(int index)
        {
            var line = new GameObject("Line").AddComponent<LineRenderer>();
            line.transform.SetParent(_spin, false);
            line.useWorldSpace = false;
            line.sharedMaterial = _settings.Line;
            line.shadowCastingMode = ShadowCastingMode.Off;
            line.receiveShadows = false;
            line.widthCurve = AnimationCurve.Linear(0f, 1f, 1f, 0.2f);
            var end = _settings.LineColor;
            end.a = 0f;
            line.startColor = _settings.LineColor;
            line.endColor = end;
            line.positionCount = TrailPoints;
            for (var i = 0; i < TrailPoints; i++)
            {
                line.SetPosition(i, DizzyOrbit.Trail(index, i / (TrailPoints - 1f), _settings));
            }

            return line;
        }
    }
}
