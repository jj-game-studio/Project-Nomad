using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nomad.Game
{
    internal static class FantasyUi
    {
        public static readonly Color Gold = new Color(0.66f, 0.48f, 0.27f);
        public static readonly Color Ivory = new Color(0.96f, 0.89f, 0.73f);
        public static readonly Color Muted = new Color(0.68f, 0.63f, 0.55f);
        public static readonly Color Stone = new Color(0.075f, 0.064f, 0.06f, 0.98f);
        public static readonly Color Ember = new Color(1, 0.56f, 0.12f);

        public static RectTransform Rect(Transform parent, string name, Vector2 position, Vector2 size)
        {
            var rect = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position; rect.sizeDelta = size;
            return rect;
        }

        public static FantasyFrameGraphic Frame(Transform parent, string name, Vector2 position, Vector2 size, Color fill, Color border)
        {
            var graphic = Rect(parent, name, position, size).gameObject.AddComponent<FantasyFrameGraphic>();
            graphic.color = fill; graphic.Border = border; graphic.raycastTarget = false;
            return graphic;
        }

        public static TextMeshProUGUI Label(Transform parent, string name, string text, TMP_FontAsset font,
            Vector2 position, Vector2 size, float fontSize, Color tint, TextAlignmentOptions align = TextAlignmentOptions.Center)
        {
            var label = Rect(parent, name, position, size).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font; label.fontSize = fontSize; label.color = tint; label.text = text;
            label.alignment = align; label.raycastTarget = false; label.overflowMode = TextOverflowModes.Ellipsis;
            return label;
        }

        public static Image Art(Transform parent, string name, Sprite sprite, Vector2 position, Vector2 size)
        {
            var clip = Rect(parent, name, position, size);
            clip.gameObject.AddComponent<RectMask2D>();
            var image = Rect(clip, "Illustration", Vector2.zero, size).gameObject.AddComponent<Image>();
            image.sprite = sprite; image.raycastTarget = false;
            var aspect = image.gameObject.AddComponent<AspectRatioFitter>();
            aspect.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            aspect.aspectRatio = sprite != null ? sprite.rect.width / sprite.rect.height : 1;
            return image;
        }

        public static Button Button(Transform parent, string name, Vector2 position, Vector2 size, Color fill, System.Action clicked)
        {
            var frame = Frame(parent, name, position, size, fill, Gold);
            frame.raycastTarget = true;
            var button = frame.gameObject.AddComponent<Button>();
            button.targetGraphic = frame;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            var colors = button.colors;
            colors.highlightedColor = new Color(1.3f, 1.2f, 1.05f);
            colors.pressedColor = new Color(0.75f, 0.75f, 0.75f);
            button.colors = colors;
            button.onClick.AddListener(() => clicked());
            return button;
        }

        public static Sprite Illustration(string name) => Resources.Load<Sprite>("UiArt/" + name);
    }
}
