using System;
using DeloMiniGames;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Ulybograd.Features.MiniGames
{
    public enum CaseMiniGame
    {
        HiddenObjects,
        Word,
        Match3
    }

    [RequireComponent(typeof(RectTransform), typeof(Image), typeof(MiniGamesPanel))]
    public sealed class CaseMiniGamesPanel : MonoBehaviour
    {
        private static int nextFreeSearch;

        private Action<string> onWon;
        private Action onClosed;
        private MiniGamesPanel panel;
        private bool rotateFreeSearch;

        public bool IsOpen { get; private set; }

        public static CaseMiniGamesPanel Show(RectTransform canvasRoot, TMP_FontAsset font, CaseMiniGame game,
            Action<string> onWon, Action onClosed, string puzzleId = null, string profileKey = null, Sprite buttonSprite = null)
        {
            if (canvasRoot == null) throw new ArgumentNullException(nameof(canvasRoot));
            MiniGameKind kind = game switch
            {
                CaseMiniGame.HiddenObjects => MiniGameKind.HiddenObjects,
                CaseMiniGame.Word => MiniGameKind.Word,
                CaseMiniGame.Match3 => MiniGameKind.Match3,
                _ => throw new ArgumentOutOfRangeException(nameof(game))
            };

            var overlay = new GameObject("CaseMiniGame", typeof(RectTransform), typeof(Image));
            RectTransform rect = overlay.GetComponent<RectTransform>();
            rect.SetParent(canvasRoot, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            rect.SetAsLastSibling();
            overlay.GetComponent<Image>().color = new Color32(255, 249, 239, 255);

            var session = overlay.AddComponent<CaseMiniGamesPanel>();
            session.IsOpen = true;
            session.onWon = onWon;
            session.onClosed = onClosed;
            session.rotateFreeSearch = game == CaseMiniGame.HiddenObjects && string.IsNullOrEmpty(puzzleId);
            session.panel = overlay.GetComponent<MiniGamesPanel>();
            session.panel.Completed += session.Complete;
            session.panel.CloseRequested += session.Close;
            try
            {
                int variant = session.rotateFreeSearch ? nextFreeSearch : 0;
                session.panel.OpenCity(kind, font, puzzleId, profileKey, variant, buttonSprite);
                return session;
            }
            catch
            {
                session.Dismiss();
                throw;
            }
        }

        public void Close()
        {
            if (!IsOpen) return;
            Action callback = onClosed;
            Dismiss();
            callback?.Invoke();
        }

        public void Dismiss()
        {
            if (!IsOpen) return;
            IsOpen = false;
            onClosed = null;
            onWon = null;
            panel.Completed -= Complete;
            panel.CloseRequested -= Close;
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        private void Complete(MiniGameResult result)
        {
            if (rotateFreeSearch)
            {
                nextFreeSearch = result.CaseId == "hidden_1" ? 1 : 0;
                rotateFreeSearch = false;
            }
            Action<string> callback = onWon;
            onWon = null;
            callback?.Invoke(result.CaseId);
        }
    }
}
