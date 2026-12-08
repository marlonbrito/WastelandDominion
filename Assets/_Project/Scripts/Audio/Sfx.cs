using UnityEngine;
using WastelandDominion.Core;
using WastelandDominion.Units;

namespace WastelandDominion.Audio
{
    /// <summary>
    /// Facade used by gameplay code. Every call is a no-op when no director exists (editor
    /// tests, headless runs, a muted build), so call sites never need a null check.
    /// </summary>
    public static class Sfx
    {
        static AudioDirector Director { get { return AudioDirector.Instance; } }

        public static bool Available { get { return Director != null; } }

        // ------------------------------------------------------------------ UI

        public static void Click()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiClick);
        }

        public static void Select()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiSelect, 0.6f);
        }

        public static void Confirm()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiConfirm, 0.7f);
        }

        public static void Denied()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiError, 0.65f);
        }

        public static void Open()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiOpen, 0.5f);
        }

        public static void Back()
        {
            if (Director != null) Director.PlayUi(AudioCue.UiBack, 0.5f);
        }

        // ------------------------------------------------------------- combat

        /// <summary>
        /// Maps a weapon to its report. Deriving from the spec keeps the sound attached to
        /// the data that already defines the weapon instead of a parallel table that drifts.
        /// </summary>
        public static void WeaponFired(WeaponSpec spec, FactionId faction, Vector3 position)
        {
            if (Director == null || spec == null) return;

            AudioCue cue;
            float volume;

            if (spec.splashRadius > 0.5f)
            {
                // Rocket artillery: a launch thump, not a gunshot.
                cue = AudioCue.ShotHeavy;
                volume = 0.95f;
            }
            else if (spec.damage >= 20f)
            {
                cue = AudioCue.ShotHeavy;
                volume = 0.9f;
            }
            else if (faction == FactionId.Ascendants && spec.projectileSpeed >= 100f)
            {
                // Ascendant small arms are energy weapons: electric zap instead of gunpowder.
                cue = AudioCue.ShotRetro;
                volume = 0.55f;
            }
            else
            {
                cue = AudioCue.ShotLight;
                volume = 0.5f;
            }

            Director.PlayAt(cue, position, volume, 0.1f, 150);
        }

        public static void Impact(Vector3 position, bool metal, float volume = 0.7f)
        {
            if (Director == null) return;
            Director.PlayAt(metal ? AudioCue.ImpactMetal : AudioCue.ImpactPlate, position, volume, 0.12f, 170);
        }

        /// <summary>Explosion sized by radius so a rifle round and an artillery shell differ.</summary>
        public static void Explosion(Vector3 position, float radius)
        {
            if (Director == null) return;

            AudioCue cue;
            float volume;

            if (radius >= 4f)
            {
                cue = AudioCue.ExplosionLarge;
                volume = 1f;
            }
            else if (radius >= 2.2f)
            {
                cue = AudioCue.ExplosionMedium;
                volume = 0.85f;
            }
            else
            {
                cue = AudioCue.ExplosionSmall;
                volume = 0.6f;
            }

            Director.PlayAt(cue, position, volume, 0.1f, 120);

            // Big blasts get a low-frequency tail so they read heavier than the sample alone.
            if (radius >= 3f)
            {
                Director.PlayAt(AudioCue.ExplosionLow, position, 0.8f, 0.06f, 118);
            }
        }

        public static void UnitDestroyed(Vector3 position)
        {
            if (Director == null) return;
            Director.PlayAt(AudioCue.ExplosionLarge, position, 0.9f, 0.1f, 110);
            Director.PlayAt(AudioCue.ExplosionLow, position, 0.7f, 0.06f, 108);
        }

        public static void BuildingDestroyed(Vector3 position)
        {
            if (Director == null) return;
            Director.PlayAt(AudioCue.ExplosionLarge, position, 1f, 0.08f, 100);
            Director.PlayAt(AudioCue.ExplosionLow, position, 0.9f, 0.05f, 98);
        }
    }
}
