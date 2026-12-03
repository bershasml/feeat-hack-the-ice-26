using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        private readonly struct MatchParticle
        {
            public readonly Image Image;
            public readonly Vector2 Origin;
            public readonly Vector2 Drift;

            public MatchParticle(Image image, Vector2 origin, Vector2 drift)
            {
                Image = image;
                Origin = origin;
                Drift = drift;
            }
        }

        private static readonly float[][] MatchNotes =
        {
            new[] { 520f }, new[] { 280f, 205f }, new[] { 630f, 840f },
            new[] { 750f, 945f, 1125f }, new[] { 523f, 659f, 784f, 1047f }
        };

        private IEnumerator MatchTween(float seconds, Action<float> paint)
        {
            if (PlayerPrefs.GetInt("delo_ulybki.reduce_motion", 0) != 0)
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

        private List<MatchParticle> SpawnMatchParticles(int[] cells)
        {
            var particles = new List<MatchParticle>(Mathf.Min(48, cells.Length * 3));
            foreach (int cell in cells)
            {
                var center = new Vector2((cell % Side + .5f) / Side, 1 - (cell / Side + .5f) / Side);
                for (int i = 0; i < 3 && particles.Count < 48; i++)
                {
                    float angle = (cell * .73f + i * 2.1f);
                    var drift = new Vector2(Mathf.Cos(angle) * .062f, Mathf.Sin(angle) * .062f);
                    var rect = Box(matchEffects, "Spark", center.x, 1 - center.y, 0, 0);
                    rect.sizeDelta = Vector2.one * (i == 0 ? 15 : 9);
                    rect.localRotation = Quaternion.Euler(0, 0, 45);
                    particles.Add(new MatchParticle(Fill(rect, i == 0 ? Color.white : (Color)new Color32(255, 211, 112, 255)), center, drift));
                }
            }
            return particles;
        }

        private static void PaintMatchParticles(List<MatchParticle> particles, float t)
        {
            foreach (MatchParticle particle in particles)
            {
                RectTransform rect = particle.Image.rectTransform;
                rect.anchorMin = rect.anchorMax = particle.Origin + particle.Drift * t;
                rect.anchoredPosition = Vector2.zero;
                rect.localScale = Vector3.one * (1 - .45f * t);
                Color color = particle.Image.color;
                color.a = 1 - t;
                particle.Image.color = color;
            }
        }

        private static AudioClip MakeMatchTone(int index)
        {
            const int rate = 22050;
            int noteLength = Mathf.RoundToInt(rate * (index == 4 ? .072f : .055f));
            float[] notes = MatchNotes[index];
            var samples = new float[noteLength * notes.Length];
            for (int i = 0; i < samples.Length; i++)
            {
                int withinNote = i % noteLength;
                float progress = (float)withinNote / noteLength;
                float envelope = Mathf.Min(1, progress * 17f) * (1 - progress) * (1 - progress);
                float phase = 2 * Mathf.PI * notes[i / noteLength] * withinNote / rate;
                samples[i] = (Mathf.Sin(phase) + .20f * Mathf.Sin(phase * 2)) * .24f * envelope;
            }
            AudioClip clip = AudioClip.Create("Match3 " + index, samples.Length, 1, rate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private void MatchTone(int index)
        {
            if (!MatchSound)
            {
                return;
            }
            if (matchAudio == null)
            {
                matchAudio = gameObject.AddComponent<AudioSource>();
                matchAudio.playOnAwake = false;
                matchClips = new AudioClip[MatchNotes.Length];
            }
            if (matchClips[index] == null)
            {
                matchClips[index] = MakeMatchTone(index);
            }
            matchAudio.PlayOneShot(matchClips[index]);
        }

        private void DestroyMatchSounds()
        {
            if (matchClips == null)
            {
                return;
            }
            foreach (AudioClip clip in matchClips)
            {
                if (clip != null)
                {
                    Destroy(clip);
                }
            }
        }

        private void MatchBuzz()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!MatchHaptics)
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

