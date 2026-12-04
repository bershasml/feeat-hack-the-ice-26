using System;
using System.Collections;
using UnityEngine;

namespace DeloUlybki.UI.Components
{
    public sealed class PuzzleFeedback : MonoBehaviour
    {
        public const string SoundKey = "delo_ulybki.match3_sound";
        public const string HapticsKey = "delo_ulybki.match3_haptics";
        public static bool Sound => PlayerPrefs.GetInt(SoundKey, PlayerPrefs.GetInt("delo_ulybki.sounds", 1)) != 0;

        public static void SetSound(bool enabled)
        {
            PlayerPrefs.SetInt(SoundKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
            BureauAudio.RefreshEffects();
        }
        public static bool Haptics => PlayerPrefs.GetInt(HapticsKey, 1) != 0;
        public static void SetHaptics(bool enabled)
        {
            PlayerPrefs.SetInt(HapticsKey, enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        public static bool ReducedMotion => PlayerPrefs.GetInt("delo_ulybki.reduce_motion", 0) != 0;

        private AudioSource source;
        private AudioClip[] clips;

        public static PuzzleFeedback For(Component owner)
        {
            return owner.GetComponent<PuzzleFeedback>() ?? owner.gameObject.AddComponent<PuzzleFeedback>();
        }

        public void Stop()
        {
            BureauAudio.StopPuzzle(this);
            if (source != null)
            {
                source.Stop();
            }
        }

        private static readonly float[][] Notes =
        {
            new[] { 520f }, new[] { 280f, 205f }, new[] { 630f, 840f },
            new[] { 750f, 945f, 1125f }, new[] { 523f, 659f, 784f, 1047f }
        };

        public static IEnumerator Tween(float seconds, Action<float> paint)
        {
            if (ReducedMotion)
            {
                paint(1);
                yield break;
            }
            for (float elapsed = 0; elapsed < seconds; elapsed += Time.unscaledDeltaTime)
            {
                float t = elapsed / seconds;
                paint(t * t * (3 - 2 * t));
                yield return null;
            }
            paint(1);
        }

        internal static AudioClip MakePuzzleTone(int index) =>
            MakeTone("MiniGame " + index, Notes[index], index == 4 ? .072f : .055f);

        internal static AudioClip MakeTone(string name, float[] notes, float duration)
        {
            const int rate = 22050;
            int noteLength = Mathf.RoundToInt(rate * duration);
            var samples = new float[noteLength * notes.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                int withinNote = i % noteLength;
                float progress = (float)withinNote / noteLength;
                float envelope = Mathf.Min(1, progress * 17f) * (1 - progress) * (1 - progress);
                float phase = 2 * Mathf.PI * notes[i / noteLength] * withinNote / rate;
                samples[i] = (Mathf.Sin(phase) + .20f * Mathf.Sin(phase * 2)) * .24f * envelope;
            }
            AudioClip clip = AudioClip.Create(name, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        internal static int FallbackIndex(int index) => index == 5 ? 3 : index == 6 ? 1 : index;

        public void Play(int index) => Play(index, PuzzleAudioGroup.Match3);

        internal void Play(int index, PuzzleAudioGroup group)
        {
            if (!Sound)
            {
                return;
            }
            if (BureauAudio.HasInstance)
            {
                BureauAudio.PlayPuzzle(this, index, group);
                return;
            }
            if (source == null)
            {
                source = gameObject.AddComponent<AudioSource>();
                source.playOnAwake = false;
                clips = new AudioClip[Notes.Length];
            }
            index = FallbackIndex(index);
            if (clips[index] == null)
            {
                clips[index] = MakePuzzleTone(index);
            }
            source.clip = clips[index];
            source.volume = BureauAudio.EffectsVolume;
            source.Play();
        }

        private void OnDestroy()
        {
            if (clips == null)
            {
                return;
            }
            foreach (AudioClip clip in clips)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }
        }

        public static void Buzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Haptics)
            {
                return;
            }
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                activity?.Call("runOnUiThread", new AndroidJavaRunnable(PlayMatchHapticOnUi));
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning(exception.Message);
            }
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static void PlayMatchHapticOnUi()
        {
            try
            {
                using var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer");
                using var activity = player.GetStatic<AndroidJavaObject>("currentActivity");
                using var window = activity?.Call<AndroidJavaObject>("getWindow");
                using var view = window?.Call<AndroidJavaObject>("getDecorView");
                using var feedback = new AndroidJavaClass("android.view.HapticFeedbackConstants");
                view?.Call<bool>("performHapticFeedback", feedback.GetStatic<int>("CLOCK_TICK"));
            }
            catch (AndroidJavaException exception)
            {
                Debug.LogWarning(exception.Message);
            }
        }
#endif
    }
}
