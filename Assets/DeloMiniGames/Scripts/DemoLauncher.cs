using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace DeloMiniGames
{
    // For a blank test scene. The actual game should mount MiniGamesPanel into its own Canvas.
    public sealed class DemoLauncher : MonoBehaviour
    {
        private GameObject menu;
        private MiniGamesPanel panel;
        private void Start()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                var events = new GameObject("EventSystem", typeof(EventSystem));
                // If using only the new Input System, install InputSystemUIInputModule in the scene instead.
                events.AddComponent<StandaloneInputModule>();
            }
            var canvasObj = new GameObject("Delo Demo Canvas", typeof(RectTransform), typeof(Canvas),
                typeof(CanvasScaler), typeof(GraphicRaycaster));
            Canvas canvas = canvasObj.GetComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = .5f;
            menu = new GameObject("Game menu", typeof(RectTransform));
            RectTransform rect = menu.GetComponent<RectTransform>(); Stretch(rect, canvasObj.transform);
            var fit = menu.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent; fit.aspectRatio = 1080f/1920f;
            menu.AddComponent<Image>().color = new Color32(247, 244, 226, 255);
            var content = new GameObject("MiniGamePanel", typeof(RectTransform), typeof(MiniGamesPanel));
            Stretch(content.GetComponent<RectTransform>(), canvasObj.transform);
            panel = content.GetComponent<MiniGamesPanel>();
            panel.Closed += () => menu.SetActive(true);
            panel.Completed += result => Debug.Log("Completed " + result.Kind + " / " + result.CaseId);
            AddButton(rect, "Бюро находок", MiniGameKind.HiddenObjects, .68f);
            AddButton(rect, "Витрина", MiniGameKind.Match3, .50f);
            AddButton(rect, "Шифр бюро", MiniGameKind.Word, .32f);
        }
        private static void Stretch(RectTransform rect, Transform parent)
        {
            rect.SetParent(parent, false); rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }
        private void AddButton(RectTransform parent, string name, MiniGameKind kind, float y)
        {
            var buttonObject = new GameObject(name, typeof(RectTransform), typeof(Image), typeof(Button));
            RectTransform rect = buttonObject.GetComponent<RectTransform>(); rect.SetParent(parent, false);
            rect.anchorMin = new Vector2(.12f, y); rect.anchorMax = new Vector2(.88f, y + .12f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            Image image = buttonObject.GetComponent<Image>(); image.color = new Color32(31, 103, 75, 255);
            Button button = buttonObject.GetComponent<Button>(); button.targetGraphic = image;
            var label = new GameObject("Label", typeof(RectTransform), typeof(Text));
            Stretch(label.GetComponent<RectTransform>(), rect);
            Text text = label.GetComponent<Text>(); text.text = name; text.color = Color.white;
            try { text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); }
            catch (System.ArgumentException) { text.font = Resources.GetBuiltinResource<Font>("Arial.ttf"); }
            text.alignment = TextAnchor.MiddleCenter; text.fontSize = 52; text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 28; text.resizeTextMaxSize = 52; text.raycastTarget = false;
            button.onClick.AddListener(() => { menu.SetActive(false); panel.Open(kind); });
        }
    }
}
