using UnityEngine;
using UnityEngine.InputSystem;

namespace Nomad.Monsters
{
    internal static class FieldHealthBarSkin
    {
        private static Texture2D shape, diamond;
        private static int hoveredFrame = -1;
        private static SegmentedHealthBar hovered;
        private static readonly Color Gold = new Color(0.7f, 0.52f, 0.29f);
        private static readonly Color Ivory = new Color(1, 0.94f, 0.77f);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        {
            if (shape != null) Object.Destroy(shape);
            if (diamond != null) Object.Destroy(diamond);
            shape = diamond = null; hovered = null; hoveredFrame = -1;
        }

        public static bool IsHovered(SegmentedHealthBar bar, Camera camera)
        {
            if (hoveredFrame != Time.frameCount)
            {
                hoveredFrame = Time.frameCount; hovered = null;
                if (Mouse.current != null && Physics.Raycast(camera.ScreenPointToRay(Mouse.current.position.ReadValue()), out var hit, 500))
                    hovered = hit.collider.GetComponentInParent<SegmentedHealthBar>();
            }
            return hovered == bar;
        }

        public static void Draw(Rect bar, float ratio, float trail, bool elite, bool selected)
        {
            EnsureTextures();
            if (selected) Paint(new Rect(bar.x - 3, bar.y - 3, bar.width + 6, bar.height + 6), Ivory);
            Paint(bar, elite ? Gold : new Color(0.47f, 0.4f, 0.31f));
            var inner = new Rect(bar.x + 2, bar.y + 2, bar.width - 4, bar.height - 4);
            Paint(inner, new Color(0.055f, 0.04f, 0.035f, 0.96f));
            Fill(inner, trail, new Color(0.62f, 0.36f, 0.25f));
            Fill(inner, ratio, new Color(0.76f, 0.055f, 0.075f));
            if (elite)
            {
                Color old = GUI.color;
                GUI.color = Gold;
                GUI.DrawTexture(new Rect(bar.x - 10, bar.center.y - 9, 18, 18), diamond);
                GUI.color = new Color(0.08f, 0.055f, 0.025f);
                GUI.DrawTexture(new Rect(bar.x - 5, bar.center.y - 4, 8, 8), diamond);
                GUI.color = old;
            }
            if (selected)
            {
                Color old = GUI.color; GUI.color = Ivory;
                GUI.DrawTexture(new Rect(bar.center.x - 4, bar.y - 13, 8, 8), diamond);
                GUI.color = old;
            }
        }

        private static void Fill(Rect rect, float amount, Color tint)
        {
            GUI.BeginClip(new Rect(rect.x, rect.y, rect.width * Mathf.Clamp01(amount), rect.height));
            Paint(new Rect(0, 0, rect.width, rect.height), tint);
            GUI.EndClip();
        }

        private static void Paint(Rect rect, Color tint)
        {
            Color old = GUI.color; GUI.color = tint;
            GUI.DrawTexture(rect, shape); GUI.color = old;
        }

        private static void EnsureTextures()
        {
            if (shape != null) return;
            shape = Texture("Field health bevel", 128, 24, false);
            diamond = Texture("Elite health emblem", 24, 24, true);
        }

        private static Texture2D Texture(string name, int width, int height, bool isDiamond)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false)
                { name = name, filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.HideAndDontSave };
            var pixels = new Color[width * height];
            for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float edge = isDiamond ? height * 0.5f - Mathf.Abs(x + 0.5f - width * 0.5f)
                    : height * 0.5f - Mathf.Max(0, 6 - Mathf.Min(x, width - 1 - x));
                float alpha = Mathf.Clamp01(edge - Mathf.Abs(y + 0.5f - height * 0.5f) + 0.5f);
                pixels[y * width + x] = new Color(1, 1, 1, alpha);
            }
            texture.SetPixels(pixels); texture.Apply(false, true);
            return texture;
        }
    }
}
