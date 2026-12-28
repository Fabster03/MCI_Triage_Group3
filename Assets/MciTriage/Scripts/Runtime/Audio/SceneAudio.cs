using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    public enum UiSound { Click, TagAttached, ScenarioStart, ScenarioEnd }

    /// <summary>
    /// Scene-wide sound (requirement SLR-04): tunnel ambience, distant siren, hissing car
    /// and UI feedback tones. Added automatically by <see cref="ScenarioController"/>, so the
    /// scene needs no changes. Per-patient sounds live in <see cref="PatientAudio"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneAudio : MonoBehaviour
    {
        [SerializeField] private bool enableAudio = true;
        [Range(0, 1)] [SerializeField] private float ambienceVolume = 0.2f;
        [Range(0, 1)] [SerializeField] private float sirenMaxVolume = 0.3f;
        [Range(0, 1)] [SerializeField] private float hissVolume = 0.08f;
        [Range(0, 1)] [SerializeField] private float uiVolume = 0.5f;
        [Tooltip("Where the car hisses. Empty = centre of the smallest vehicle in the 'Vehicles' group.")]
        [SerializeField] private Transform hissPoint;

        public static SceneAudio Instance { get; private set; }

        private ScenarioController _controller;
        private AudioSource _ambience, _siren, _hiss, _ui;
        private AudioClip _click, _tag, _start, _end;

        public AudioSource Ambience => _ambience;
        public AudioSource SirenSource => _siren;
        public AudioSource HissSource => _hiss;

        private void Awake()
        {
            Instance = this;
            _controller = GetComponent<ScenarioController>();
        }

        private void Start()
        {
            if (!enableAudio) return;

            _ambience = CreateSource("Ambience", transform, ProceduralAudio.ToClip("TunnelAmbience", ProceduralAudio.TunnelAmbience()),
                ambienceVolume, spatial: false, loop: true);
            _siren = CreateSource("Siren", transform, ProceduralAudio.ToClip("Siren", ProceduralAudio.Siren()),
                0f, spatial: false, loop: true);

            var hissAt = hissPoint != null ? hissPoint : FindCar();
            if (hissAt != null)
            {
                // Not parented to the car: its model is scaled by about 100, and a scaled parent must not
                // change where the sound sits or how far it carries.
                _hiss = CreateSource("CarHiss", transform, ProceduralAudio.ToClip("CarHiss", ProceduralAudio.Hiss()),
                    hissVolume, spatial: true, loop: true);
                _hiss.transform.position = CenterOf(hissAt);
                _hiss.minDistance = 1f;
                _hiss.maxDistance = 6f; // a soft hiss you notice next to the car, not across the tunnel
                // Dull the white noise: a leaking radiator, not a TV between stations.
                _hiss.gameObject.AddComponent<AudioLowPassFilter>().cutoffFrequency = 1800f;
                Debug.Log($"[MCI] Car hiss at {hissAt.name}");
            }

            _ui = CreateSource("UI", transform, null, uiVolume, spatial: false, loop: false);
            _click = ProceduralAudio.ToClip("Click", ProceduralAudio.Click());
            _tag = ProceduralAudio.ToClip("TagAttached", ProceduralAudio.TagAttached());
            _start = ProceduralAudio.ToClip("ScenarioStart", ProceduralAudio.ScenarioStart());
            _end = ProceduralAudio.ToClip("ScenarioEnd", ProceduralAudio.ScenarioEnd());

            _ambience.Play();
            _siren.Play();
            if (_hiss != null) _hiss.Play();

            if (_controller != null) _controller.EventLogged += OnEvent;
        }

        private void OnDestroy()
        {
            if (_controller != null) _controller.EventLogged -= OnEvent;
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (_siren == null) return;
            var session = _controller != null ? _controller.Session : null;
            float target = session != null && session.IsRunning
                ? sirenMaxVolume * ProceduralAudio.SirenEnvelope(session.ElapsedSeconds)
                : 0f;
            _siren.volume = Mathf.MoveTowards(_siren.volume, target, Time.deltaTime * 0.2f);
        }

        /// <summary>Plays a short 2D feedback tone. Safe to call when no SceneAudio exists.</summary>
        public static void PlayUi(UiSound sound)
        {
            if (Instance == null || Instance._ui == null) return;
            var clip = sound switch
            {
                UiSound.TagAttached => Instance._tag,
                UiSound.ScenarioStart => Instance._start,
                UiSound.ScenarioEnd => Instance._end,
                _ => Instance._click,
            };
            Instance._ui.PlayOneShot(clip);
        }

        private void OnEvent(TriageEvent e)
        {
            switch (e.Type)
            {
                case TriageEventType.TriageAssigned: PlayUi(UiSound.TagAttached); break;
                case TriageEventType.ScenarioStarted: PlayUi(UiSound.ScenarioStart); break;
                case TriageEventType.ScenarioEnded: PlayUi(UiSound.ScenarioEnd); break;
            }
        }

        // ------------------------------------------------------------------ helpers

        internal static AudioSource CreateSource(string name, Transform parent, AudioClip clip, float volume, bool spatial, bool loop)
        {
            var go = new GameObject("Audio " + name);
            go.transform.SetParent(parent, false);
            var source = go.AddComponent<AudioSource>();
            source.clip = clip;
            source.volume = volume;
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.dopplerLevel = 0f;
            return source;
        }

        private Transform FindCar()
        {
            // 'Vehicles' is a sibling or ancestor's child of the controller (MCI_Incident/Vehicles).
            Transform vehicles = null;
            for (var t = transform; t != null && vehicles == null; t = t.parent) vehicles = t.Find("Vehicles");
            if (vehicles == null) return null;
            Transform smallest = null;
            float smallestSize = float.MaxValue;
            foreach (Transform child in vehicles)
            {
                var b = BoundsOf(child);
                if (b.size.sqrMagnitude < 1e-4f) continue;
                if (b.size.sqrMagnitude < smallestSize) { smallestSize = b.size.sqrMagnitude; smallest = child; }
            }
            return smallest;
        }

        private static Vector3 CenterOf(Transform t)
        {
            var b = BoundsOf(t);
            return b.size.sqrMagnitude > 1e-4f ? b.center : t.position;
        }

        private static Bounds BoundsOf(Transform t)
        {
            var renderers = t.GetComponentsInChildren<Renderer>();
            if (renderers.Length == 0) return new Bounds(t.position, Vector3.zero);
            var b = renderers[0].bounds;
            foreach (var r in renderers) b.Encapsulate(r.bounds);
            return b;
        }
    }
}
