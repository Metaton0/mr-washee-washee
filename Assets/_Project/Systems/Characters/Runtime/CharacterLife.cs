using UnityEngine;

namespace MrWashee.Characters
{
    /// <summary>
    /// Ayakta duran karaktere canlılık (#159): yakındaki oyuncuya bakar, konuşurken ellerini kullanır. Yalnızca görünüş;
    /// her makinede o makinenin oyuncusuna bakar. Masada oturanı <c>CustomerSeatPose</c> yönetir.
    /// </summary>
    [RequireComponent(typeof(CharacterView))]
    public sealed class CharacterLife : MonoBehaviour
    {
        [Tooltip("Oyuncuya bu uzaklıktan (m) yakınken bakar.")]
        [SerializeField, Min(0f)] private float _lookDistance = 4.5f;

        [Tooltip("Bundan hızlı (m/sn) yürürken önüne bakar.")]
        [SerializeField, Min(0f)] private float _lookMaxSpeed = 1.8f;

        [Tooltip("Yeni bir söz çıkınca ellerini bu kadar (sn) kullanır.")]
        [SerializeField, Min(0f)] private float _talkSeconds = 4.5f;

        [SerializeField] private TalkMoves _talk = new TalkMoves();

        private CharacterView _view;
        private SpeechBubble _bubble;
        private Camera _camera;
        private float _nextSearch;
        private float _phase;

        private void Awake()
        {
            _view = GetComponent<CharacterView>();
            _phase = Mathf.Repeat(GetInstanceID() * 0.311f, 20f);
        }

        private void Update()
        {
            if (_view.SitWeight > 0.05f)
            {
                return;
            }

            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
            }

            var near = _camera != null && _view.Speed <= _lookMaxSpeed &&
                       (_camera.transform.position - transform.position).sqrMagnitude < _lookDistance * _lookDistance;
            _view.LookAt(near ? _camera.transform.position : (Vector3?)null);
            if (_bubble == null && Time.time >= _nextSearch)
            {
                _nextSearch = Time.time + 0.5f;
                _bubble = GetComponentInChildren<SpeechBubble>(true);
            }

            var talking = _bubble != null && _bubble.SecondsShown < _talkSeconds && _view.Speed < 0.3f;
            _view.SetSpeaking(talking);
            _view.SetGesture(talking ? _talk.Pose(Time.time + _phase) : (SeatActing?)null);
        }
    }
}
