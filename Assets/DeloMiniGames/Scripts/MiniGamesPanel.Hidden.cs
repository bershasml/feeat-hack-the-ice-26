using System.Collections;
using DeloUlybki.UI.Components;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace DeloMiniGames
{
    public sealed partial class MiniGamesPanel
    {
        private RectTransform hiddenScene;
        private RectTransform hiddenMiss;
        private TMPro.TMP_Text hiddenFeedback;
        private Image hiddenLupik;
        private Coroutine hiddenMissAnimation;

        private void DrawHidden()
        {
            var c = hidden.Current;
            hiddenMiss = null;
            hiddenMissAnimation = null;
            Label(root, "ПОИСК ПРЕДМЕТОВ", .05f, .081f, .90f, .024f, 23, Muted, TextAnchor.MiddleLeft);
            Label(root, c.title, .05f, .105f, .90f, .052f, 55, ink, TextAnchor.MiddleLeft);
            var brief = PaperCard(root, "HiddenBrief", .05f, .161f, .90f, .080f, Card);
            var briefText = Label(brief, hidden.Returned ? c.ending : c.request, .026f, .05f, .948f, .90f, 26, ink, TextAnchor.MiddleLeft);
            briefText.fontSizeMin = 11;
            Rect area = ((RectTransform)transform).rect;
            float aspect = area.height > 0 ? area.width / area.height : 9f / 16f;
            float pictureWidth = Mathf.Min(.90f, .485f / aspect);
            float pictureHeight = pictureWidth * aspect;
            const float pictureY = .252f;
            float itemsY = pictureY + pictureHeight + .017f;
            hiddenScene = Box(root, "Cafe", (.999f - pictureWidth) * .5f, pictureY, pictureWidth, pictureHeight);
            Picture(hiddenScene, "cafe");
            hiddenScene.GetComponent<Image>().raycastTarget = true;
            var entry = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            entry.callback.AddListener(data => MissHidden((PointerEventData)data));
            hiddenScene.gameObject.AddComponent<EventTrigger>().triggers.Add(entry);
            foreach (string id in c.targets)
            {
                HiddenItem item = hidden.Item(id);
                bool found = hidden.Found.Contains(id);
                bool hinted = hidden.HintCount > 1 && hidden.NextTarget == id;
                Color tint = found ? new Color(.40f, .85f, .55f, .40f) :
                    hinted ? new Color(1f, .88f, .38f, .53f) : Color.clear;
                var target = Click(hiddenScene, item.id, (item.x - item.w / 2) / 100f,
                    (item.y - item.h / 2) / 100f, item.w / 100f, item.h / 100f, tint, () => FindHidden(item));
                target.GetComponent<Button>().transition = Selectable.Transition.None;
                if (found)
                {
                    Label(target, "+", .05f, 0, .9f, 1, 38, Color.white);
                }
            }

            Label(root, "Найди на картинке", .05f, itemsY, .66f, .025f, 29, ink, TextAnchor.MiddleLeft);
            var count = PaperCard(root, "HiddenCount", .77f, itemsY, .18f, .027f, SoftGreen);
            Label(count, $"{hidden.Found.Count} / {c.targets.Length}", .03f, 0, .94f, 1, 25, green);
            for (int i = 0; i < c.targets.Length; i++)
            {
                string id = c.targets[i];
                bool found = hidden.Found.Contains(id);
                float x = .05f + i * .303f;
                var tile = PaperCard(root, "Target " + id, x, itemsY + .033f, .286f, .067f, found ? SoftGreen : Card);
                Picture(Box(tile, "Thumbnail", .17f, .04f, .66f, .59f), "find_" + id);
                Label(tile, (found ? "+ " : "") + hidden.Item(id).name, 0, .64f, 1, .34f, 24);
            }
            var progress = Rounded(Box(root, "FoundProgress", .05f, itemsY + .109f, .90f, .007f), SoftGreen);
            Rounded(Box(progress.rectTransform, "Fill", 0, 0, hidden.Found.Count / (float)c.targets.Length, 1), green);
            float feedbackY = Mathf.Max(.828f, itemsY + .12f);
            hiddenLupik = Lupik(root, .055f, feedbackY, .10f, .049f, hidden.Ready ? "happy" :
                hidden.Found.Count > 0 ? "surprised" : hidden.HintCount > 0 ? "confident" : "thinking");
            hiddenFeedback = Label(root, string.IsNullOrEmpty(status) ? "Коснись предмета на картинке." : status, .16f, feedbackY, .78f, .049f, 25, Muted, TextAnchor.MiddleLeft);
            string action = hidden.Returned ? "Следующий вызов" : hidden.Ready ? c.returnLabel : "Попросить подсказку";
            ButtonAt(action, .05f, .929f, .90f, .056f, () =>
            {
                if (hidden.Returned)
                {
                    hidden.Next();
                    reported = false;
                    status = "";
                }
                else if (hidden.Ready)
                {
                    if (hidden.Return())
                    {
                        status = "Дело закрыто. Вещи возвращены.";
                        Draw();
                        PuzzleFeedback.For(this).Play(4, PuzzleAudioGroup.Hidden);
                        PuzzleFeedback.Buzz();
                        StartCoroutine(Pop(hiddenLupik.rectTransform, 1.18f, .32f));
                        Report(c.id);
                        PuzzleRules.Victory(root, regularFont, buttonShape, "Вещи найдены!", victoryReceipt);
                        return;
                    }
                }
                else
                {
                    status = hidden.Hint().tip;
                }
                Draw();
                if (hidden.HintCount > 0)
                {
                    SetMood(hiddenLupik, "confident");
                }
            }, hidden.Returned || hidden.Ready);
        }

        private void FindHidden(HiddenItem item)
        {
            if (!hidden.Find(item.id))
            {
                if (!hidden.Returned && !hidden.Found.Contains(item.id))
                {
                    HiddenError();
                }
                return;
            }

            status = hidden.Ready ? "Все вещи найдены!" : "Найдено: " + item.name;
            Draw();
            PuzzleFeedback.For(this).Play(hidden.Ready ? 4 : 2, PuzzleAudioGroup.Hidden);
            PuzzleFeedback.Buzz();
            StartCoroutine(Spotlight(item));
        }

        private IEnumerator Spotlight(HiddenItem item)
        {
            var target = (RectTransform)hiddenScene.Find(item.id);
            var ring = Fill(Box(target, "DiscoveryGlow", 0, 0, 1, 1), Color.white);
            var sparks = new RectTransform[7];
            var colors = new Image[sparks.Length];
            for (int i = 0; i < sparks.Length; i++)
            {
                sparks[i] = Box(target, "DiscoverySpark", .5f, .5f, 0, 0);
                sparks[i].sizeDelta = Vector2.one * (i % 2 == 0 ? 15 : 9);
                sparks[i].localRotation = Quaternion.Euler(0, 0, 45);
                colors[i] = Fill(sparks[i], new Color32(255, 219, 131, 255));
            }
            yield return PuzzleFeedback.Tween(.36f, t =>
            {
                ring.rectTransform.localScale = Vector3.one * Mathf.Lerp(.75f, 1.32f, t);
                ring.color = new Color(.92f, 1, .73f, (1 - t) * .62f);
                float radius = Mathf.Max(30, Mathf.Max(target.rect.width, target.rect.height) * .7f);
                for (int i = 0; i < sparks.Length; i++)
                {
                    float angle = i * Mathf.PI * 2 / sparks.Length;
                    sparks[i].anchoredPosition = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (t * radius);
                    colors[i].color = new Color(1, .86f, .51f, 1 - t);
                }
            });
            Destroy(ring.gameObject);
            foreach (var spark in sparks)
            {
                Destroy(spark.gameObject);
            }
        }

        private void HiddenError()
        {
            hiddenFeedback.text = "Здесь ничего нет. Сверься со списком ниже.";
            SetMood(hiddenLupik, "thinking");
            PuzzleFeedback.For(this).Play(1, PuzzleAudioGroup.Hidden);
        }

        private void MissHidden(PointerEventData data)
        {
            if (hidden.Returned || hidden.Ready ||
                !RectTransformUtility.ScreenPointToLocalPointInRectangle(hiddenScene, data.position, data.pressEventCamera, out Vector2 point))
            {
                return;
            }
            HiddenError();
            if (hiddenMissAnimation != null)
            {
                StopCoroutine(hiddenMissAnimation);
            }
            if (hiddenMiss != null)
            {
                hiddenMiss.gameObject.SetActive(false);
                Destroy(hiddenMiss.gameObject);
            }
            hiddenMiss = Box(hiddenScene, "Miss", .5f, .5f, 0, 0);
            hiddenMiss.anchoredPosition = point;
            hiddenMiss.sizeDelta = Vector2.one * 66;
            Rounded(hiddenMiss, ErrorColor);
            Label(hiddenMiss, "×", 0, 0, 1, 1, 40, Color.white);
            hiddenMissAnimation = StartCoroutine(FadeHiddenMiss(hiddenMiss));
        }

        private IEnumerator FadeHiddenMiss(RectTransform marker)
        {
            var group = marker.gameObject.AddComponent<CanvasGroup>();
            yield return PuzzleFeedback.Tween(.31f, t =>
            {
                group.alpha = 1 - t;
                marker.localScale = Vector3.one * Mathf.Lerp(.85f, 1.2f, t);
            });
            Destroy(marker.gameObject);
            hiddenMissAnimation = null;
        }
    }
}
