using System.Collections.Generic;
using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.Units;

namespace WastelandDominion.Audio
{
    /// <summary>
    /// Pooled playback for every sound in the match.
    ///
    /// Design notes:
    /// - A fixed pool of AudioSources avoids allocating a GameObject per shot; a firefight
    ///   with twenty units would otherwise churn hundreds of objects per second.
    /// - Each cue has a minimum interval so overlapping fire does not sum into a wall of noise.
    /// - Sounds far from the camera are skipped entirely; the mix only pays for what is visible.
    /// - The engine rumble is one looping source whose volume tracks how much armour is moving,
    ///   instead of one looping source per vehicle.
    /// </summary>
    public class AudioDirector : MonoBehaviour
    {
        public static AudioDirector Instance { get; private set; }

        const int VoiceCount = 24;
        const float MaxHearDistance = 150f;

        struct Voice
        {
            public AudioSource Source;
            public float StartedAt;
            public int Priority;
            public bool InUse;
        }

        Voice[] voices;

        AudioSource uiSource;
        AudioSource engineSource;

        readonly Dictionary<AudioCue, float> lastPlayed = new Dictionary<AudioCue, float>();
        readonly Dictionary<AudioCue, float> minInterval = new Dictionary<AudioCue, float>
        {
            { AudioCue.ShotLight, 0.045f },
            { AudioCue.ShotHeavy, 0.09f },
            { AudioCue.ShotRetro, 0.07f },
            { AudioCue.ExplosionSmall, 0.05f },
            { AudioCue.ExplosionMedium, 0.08f },
            { AudioCue.ExplosionLarge, 0.12f },
            { AudioCue.ExplosionLow, 0.18f },
            { AudioCue.ImpactMetal, 0.06f },
            { AudioCue.ImpactPlate, 0.06f },
            { AudioCue.UiClick, 0.025f },
            { AudioCue.UiSelect, 0.04f },
            { AudioCue.UiError, 0.15f }
        };

        float engineTarget;
        float engineLevel;
        float mutedVolume = 1f;
        bool muted;

        public bool Muted { get { return muted; } }
        public int ActiveVoices { get; private set; }
        public int PlayedCount { get; private set; }

        public static AudioDirector Create(Transform parent)
        {
            GameObject go = new GameObject("AudioDirector");
            go.transform.SetParent(parent, false);
            AudioDirector director = go.AddComponent<AudioDirector>();
            director.Build();
            return director;
        }

        void Awake()
        {
            Instance = this;
            muted = PlayerPrefs.GetInt("wd_audio_muted", 0) == 1;
            ApplyMute();
        }

        void Build()
        {
            voices = new Voice[VoiceCount];
            for (int i = 0; i < VoiceCount; i++)
            {
                GameObject child = new GameObject("Voice" + i);
                child.transform.SetParent(transform, false);

                AudioSource source = child.AddComponent<AudioSource>();
                source.playOnAwake = false;
                source.spatialBlend = 1f;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = 9f;
                source.maxDistance = MaxHearDistance;
                source.dopplerLevel = 0f;
                source.priority = 128;

                voices[i].Source = source;
                voices[i].InUse = false;
            }

            uiSource = gameObject.AddComponent<AudioSource>();
            uiSource.playOnAwake = false;
            uiSource.spatialBlend = 0f;
            uiSource.priority = 32;

            // Engine bed: one source, volume driven by movement, so the cost is constant.
            GameObject engineObject = new GameObject("EngineLoop");
            engineObject.transform.SetParent(transform, false);
            engineSource = engineObject.AddComponent<AudioSource>();
            engineSource.playOnAwake = false;
            engineSource.loop = true;
            engineSource.spatialBlend = 0f;
            engineSource.volume = 0f;
            engineSource.priority = 200;

            AudioClip loop = AudioBank.Pick(AudioCue.Engine);
            if (loop != null)
            {
                engineSource.clip = loop;
                engineSource.Play();
            }

            AudioBank.LoadAll();
        }

        // ------------------------------------------------------------------ UI

        /// <summary>Non-positional sound for buttons and toasts.</summary>
        public void PlayUi(AudioCue cue, float volume = 0.75f)
        {
            if (!CanPlay(cue)) return;

            AudioClip clip = AudioBank.Pick(cue);
            if (clip == null) return;

            uiSource.pitch = Random.Range(0.97f, 1.03f);
            uiSource.PlayOneShot(clip, volume * MasterVolume);
            PlayedCount++;
        }

        // --------------------------------------------------------------- world

        /// <summary>Positional sound in the world, culled by distance and per-cue rate.</summary>
        public void PlayAt(AudioCue cue, Vector3 position, float volume = 1f, float pitchJitter = 0.08f, int priority = 128)
        {
            Camera camera = GameServices.Camera;
            if (camera != null)
            {
                float distance = Vector3.Distance(camera.transform.position, position);
                if (distance > MaxHearDistance) return;
            }

            if (!CanPlay(cue)) return;

            AudioClip clip = AudioBank.Pick(cue);
            if (clip == null) return;

            int slot = AcquireVoice(priority);
            if (slot < 0) return;

            AudioSource source = voices[slot].Source;
            source.transform.position = position;
            source.pitch = 1f + Random.Range(-pitchJitter, pitchJitter);
            source.clip = clip;
            source.volume = volume * MasterVolume;
            source.Play();

            voices[slot].InUse = true;
            voices[slot].StartedAt = Time.time;
            voices[slot].Priority = priority;
            PlayedCount++;
        }

        int AcquireVoice(int priority)
        {
            for (int i = 0; i < voices.Length; i++)
            {
                if (!voices[i].InUse || (voices[i].Source != null && !voices[i].Source.isPlaying))
                {
                    return i;
                }
            }

            // Pool exhausted: steal the oldest voice that is not more important than this one.
            int oldest = -1;
            float oldestTime = float.MaxValue;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i].Priority > priority) continue;
                if (voices[i].StartedAt < oldestTime)
                {
                    oldestTime = voices[i].StartedAt;
                    oldest = i;
                }
            }
            return oldest;
        }

        bool CanPlay(AudioCue cue)
        {
            float interval;
            if (!minInterval.TryGetValue(cue, out interval)) return true;

            float last;
            if (lastPlayed.TryGetValue(cue, out last) && Time.time - last < interval) return false;

            lastPlayed[cue] = Time.time;
            return true;
        }

        // -------------------------------------------------------------- engine

        /// <summary>
        /// Called every frame with the amount of armour currently moving near the camera,
        /// normalised to 0..1. One continuous rumble reads better than overlapping loops.
        /// </summary>
        public void SetEngineLoad(float load01)
        {
            engineTarget = Mathf.Clamp01(load01);
        }

        void Update()
        {
            int playing = 0;
            for (int i = 0; i < voices.Length; i++)
            {
                if (voices[i].InUse && voices[i].Source != null && voices[i].Source.isPlaying) playing++;
            }
            ActiveVoices = playing;

            // Smoothing keeps the bed from clicking when a vehicle starts or stops.
            engineLevel = Mathf.MoveTowards(engineLevel, engineTarget, Time.unscaledDeltaTime * 2.5f);

            if (engineSource != null && engineSource.clip != null)
            {
                float target = engineLevel * 0.28f * MasterVolume;
                engineSource.volume = Mathf.MoveTowards(engineSource.volume, target, Time.unscaledDeltaTime * 0.6f);
                engineSource.pitch = 0.92f + engineLevel * 0.18f;
            }

            if (Input.GetKeyDown(KeyCode.M))
            {
                ToggleMute();
            }
        }

        // ---------------------------------------------------------- volume/mute

        public float MasterVolume { get { return muted ? 0f : mutedVolume; } }

        public void ToggleMute()
        {
            muted = !muted;
            PlayerPrefs.SetInt("wd_audio_muted", muted ? 1 : 0);
            PlayerPrefs.Save();
            ApplyMute();

            if (!muted) PlayUi(AudioCue.UiClick, 0.6f);
        }

        void ApplyMute()
        {
            AudioListener.volume = muted ? 0f : mutedVolume;
        }

        public void SetVolume(float value)
        {
            mutedVolume = Mathf.Clamp01(value);
            AudioListener.volume = muted ? 0f : mutedVolume;
        }

        /// <summary>Counts how much friendly armour is moving, for the engine bed.</summary>
        public void UpdateEngineFromUnits()
        {
            Camera camera = GameServices.Camera;
            if (camera == null)
            {
                SetEngineLoad(0f);
                return;
            }

            float sum = 0f;
            List<Unit> units = UnitRegistry.Units;
            for (int i = 0; i < units.Count; i++)
            {
                Unit unit = units[i];
                if (unit == null || !unit.IsAlive || !unit.IsPlayerOwned) continue;
                if (unit.Motor == null || unit.Motor.CurrentSpeed < 0.6f) continue;

                float distance = Vector3.Distance(camera.transform.position, unit.transform.position);
                if (distance > 90f) continue;

                sum += Mathf.Clamp01(1f - distance / 90f);
            }

            SetEngineLoad(Mathf.Clamp01(sum * 0.35f));
        }

        void OnDestroy()
        {
            AudioListener.volume = 1f;
            if (Instance == this) Instance = null;
        }
    }
}
