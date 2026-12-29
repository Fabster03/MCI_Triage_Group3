using MciTriage.Core;
using UnityEngine;

namespace MciTriage.Runtime
{
    public enum UiSound { Click, TagAttached, ScenarioStart, ScenarioEnd }

    /// <summary>
    /// Scene-wide sound (requirement SLR-04): tunnel ambience, siren and UI feedback tones. Added automatically by <see cref="ScenarioController"/>, so the
    /// scene needs no changes. Per-patient sounds live in <see cref="PatientAudio"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public class SceneAudio : MonoBehaviour
    {
        [SerializeField] private bool enableAudio = true;
        [Range(0, 1)] [SerializeField] private float ambienceVolume = 0.2f;
        [Range(0, 1)] [SerializeField] private float sirenVolume = 0.18f;
        [Range(0, 1)] [SerializeField] private float uiVolume = 0.5f;

        public static SceneAudio Instance { get; private set; }

        private ScenarioController _controller;
        private AudioSource _ambience, _siren, _ui;
        private AudioClip _click, _tag, _start, _end;

        public AudioSource Ambience => _ambience;
        public AudioSource SirenSource => _siren;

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

            _ui = CreateSource("UI", transform, null, uiVolume, spatial: false, loop: false);
            _click = ProceduralAudio.ToClip("Click", ProceduralAudio.Click());
            _tag = ProceduralAudio.ToClip("TagAttached", ProceduralAudio.TagAttached());
            _start = ProceduralAudio.ToClip("ScenarioStart", ProceduralAudio.ScenarioStart());
            _end = ProceduralAudio.ToClip("ScenarioEnd", ProceduralAudio.ScenarioEnd());

            _ambience.Play();
            _siren.Play();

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
            // Same volume from START to the end of the scenario, silent on the board before and after.
            bool running = _controller != null && _controller.IsRunning;
            float target = running ? sirenVolume : 0f;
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
    }
}
