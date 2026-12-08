using System.Collections.Generic;
using UnityEngine;

namespace WastelandDominion.Audio
{
    /// <summary>
    /// Every sound in the game, loaded from Resources on demand and cached.
    /// Clips are Kenney CC0 packs (see CREDITS.md); nothing is referenced by serialized
    /// fields because the whole match is built at runtime.
    /// </summary>
    public enum AudioCue
    {
        UiClick,
        UiSelect,
        UiConfirm,
        UiError,
        UiOpen,
        UiBack,
        ShotLight,
        ShotHeavy,
        ShotRetro,
        ExplosionSmall,
        ExplosionMedium,
        ExplosionLarge,
        ExplosionLow,
        ImpactMetal,
        ImpactPlate,
        Engine
    }

    public static class AudioBank
    {
        // Variants exist so a burst of identical sounds does not machine-gun one sample.
        static readonly Dictionary<AudioCue, string[]> Paths = new Dictionary<AudioCue, string[]>
        {
            { AudioCue.UiClick,         new[] { "Audio/Ui/UiClick", "Audio/Ui/UiClick2", "Audio/Ui/UiClick3" } },
            { AudioCue.UiSelect,        new[] { "Audio/Ui/UiSelect", "Audio/Ui/UiSelect2" } },
            { AudioCue.UiConfirm,       new[] { "Audio/Ui/UiConfirm" } },
            { AudioCue.UiError,         new[] { "Audio/Ui/UiError" } },
            { AudioCue.UiOpen,          new[] { "Audio/Ui/UiOpen" } },
            { AudioCue.UiBack,          new[] { "Audio/Ui/UiBack" } },
            { AudioCue.ShotLight,       new[] { "Audio/Weapons/ShotLight", "Audio/Weapons/ShotLight2", "Audio/Weapons/ShotLight3" } },
            { AudioCue.ShotHeavy,       new[] { "Audio/Weapons/ShotHeavy", "Audio/Weapons/ShotHeavy2" } },
            { AudioCue.ShotRetro,       new[] { "Audio/Weapons/ShotRetro", "Audio/Weapons/ShotRetro2" } },
            { AudioCue.ExplosionSmall,  new[] { "Audio/Explosions/ExplosionSmall", "Audio/Explosions/ExplosionSmall2", "Audio/Explosions/ExplosionSmall3" } },
            { AudioCue.ExplosionMedium, new[] { "Audio/Explosions/ExplosionMedium" } },
            { AudioCue.ExplosionLarge,  new[] { "Audio/Explosions/ExplosionLarge", "Audio/Explosions/ExplosionLarge2" } },
            { AudioCue.ExplosionLow,    new[] { "Audio/Explosions/ExplosionLow" } },
            { AudioCue.ImpactMetal,     new[] { "Audio/Impacts/ImpactMetal", "Audio/Impacts/ImpactMetal2", "Audio/Impacts/ImpactMetal3" } },
            { AudioCue.ImpactPlate,     new[] { "Audio/Impacts/ImpactPlate" } },
            { AudioCue.Engine,          new[] { "Audio/Engine/EngineLoop" } }
        };

        static readonly Dictionary<AudioCue, AudioClip[]> Cache = new Dictionary<AudioCue, AudioClip[]>();
        static readonly Dictionary<AudioCue, int> LastVariant = new Dictionary<AudioCue, int>();
        static readonly List<string> Missing = new List<string>();

        public static int CueCount { get { return Paths.Count; } }

        /// <summary>Paths that failed to load. Empty in a healthy build.</summary>
        public static List<string> MissingClips { get { return Missing; } }

        public static bool IsLoaded(AudioCue cue)
        {
            AudioClip[] clips;
            return Cache.TryGetValue(cue, out clips) && clips.Length > 0;
        }

        /// <summary>Loads (or returns cached) variants for a cue. Never returns null.</summary>
        public static AudioClip[] Load(AudioCue cue)
        {
            AudioClip[] cached;
            if (Cache.TryGetValue(cue, out cached)) return cached;

            string[] paths;
            if (!Paths.TryGetValue(cue, out paths))
            {
                Cache[cue] = new AudioClip[0];
                return Cache[cue];
            }

            List<AudioClip> clips = new List<AudioClip>(paths.Length);
            for (int i = 0; i < paths.Length; i++)
            {
                AudioClip clip = Resources.Load<AudioClip>(paths[i]);
                if (clip == null)
                {
                    Missing.Add(paths[i]);
                    Debug.LogWarning("[WD][AUDIO] clip ausente: " + paths[i]);
                    continue;
                }
                clips.Add(clip);
            }

            Cache[cue] = clips.ToArray();
            return Cache[cue];
        }

        /// <summary>Picks a clip, avoiding the same variant twice in a row.</summary>
        public static AudioClip Pick(AudioCue cue)
        {
            AudioClip[] clips = Load(cue);
            if (clips.Length == 0) return null;
            if (clips.Length == 1) return clips[0];

            int last;
            LastVariant.TryGetValue(cue, out last);

            int index = Random.Range(0, clips.Length - 1);
            if (index >= last) index++;

            LastVariant[cue] = index;
            return clips[index];
        }

        /// <summary>Forces every cue through the loader. Used by the self-test.</summary>
        public static int LoadAll()
        {
            int count = 0;
            foreach (KeyValuePair<AudioCue, string[]> pair in Paths)
            {
                count += Load(pair.Key).Length;
            }
            return count;
        }

        public static void Clear()
        {
            Cache.Clear();
            LastVariant.Clear();
            Missing.Clear();
        }
    }
}
