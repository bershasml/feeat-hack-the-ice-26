using System;
using DeloUlybki.UI.Components;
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

        private static IEnumerator MatchTween(float seconds, Action<float> paint) => PuzzleFeedback.Tween(seconds, paint);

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

        private void MatchTone(int index) => PuzzleFeedback.For(this).Play(index);
        private static void MatchBuzz() => PuzzleFeedback.Buzz();
    }
}
