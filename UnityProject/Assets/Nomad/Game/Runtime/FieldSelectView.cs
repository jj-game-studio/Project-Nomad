using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Nomad.Game
{
    // 카드는 후보를 선택하고, 입장 버튼/Enter가 출발을 확정합니다.
    internal sealed class FieldSelectView
    {
        private readonly GameObject root;
        private readonly RectTransform cardRow;
        private readonly TMP_FontAsset font, headingFont;
        private readonly List<TMP_FontAsset> createdFonts = new();
        private readonly List<GameObject> cards = new();
        private readonly List<FantasyFrameGraphic> frames = new();
        private readonly TextMeshProUGUI selectedTitle, description, rewards;
        private readonly Button enter;
        private IReadOnlyList<FieldPreset> choices;
        private Action<FieldPreset> choose;
        public bool IsOpen => root.activeSelf;
        public int SelectedIndex { get; private set; } = -1;

        public FieldSelectView(Transform parent, Action cancel)
        {
            root = new GameObject("FieldSelect", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(Image));
            root.transform.SetParent(parent, false);
            var canvas = root.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 240;
            var scaler = root.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            root.GetComponent<Image>().color = new Color(0.015f, 0.012f, 0.01f, 0.8f);

            TMP_FontAsset fallback = Track(TMP_FontAsset.CreateFontAsset("Malgun Gothic", "Regular"));
            fallback ??= Resources.Load<TMP_FontAsset>("NomadHudFont");
            font = WithFallback(LoadFont("ShopFonts/Pretendard-Regular"), fallback);
            headingFont = WithFallback(LoadFont("ShopFonts/Jua-Regular"), fallback);
            var panel = FantasyUi.Frame(root.transform, "Panel", Vector2.zero, new Vector2(1600, 890), FantasyUi.Stone, FantasyUi.Gold);
            FantasyUi.Label(panel.transform, "Title", "필드 선택", headingFont, new Vector2(-300, 355), new Vector2(900, 72), 48, FantasyUi.Ivory, TextAlignmentOptions.Left);
            var close = FantasyUi.Button(panel.transform, "Close", new Vector2(720, 355), new Vector2(64, 64), FantasyUi.Stone, cancel);
            FantasyUi.Label(close.transform, "Text", "X", headingFont, Vector2.zero, new Vector2(60, 60), 32, FantasyUi.Ivory);
            FantasyUi.Label(panel.transform, "Hint", "카드 또는 숫자 키로 선택 · Enter로 입장 · Esc로 돌아가기", font,
                new Vector2(0, 292), new Vector2(1440, 35), 22, FantasyUi.Muted, TextAlignmentOptions.Left);
            cardRow = FantasyUi.Rect(panel.transform, "Cards", Vector2.zero, new Vector2(1440, 520));

            var back = FantasyUi.Button(panel.transform, "Back", new Vector2(-625, -355), new Vector2(220, 68), FantasyUi.Stone, cancel);
            FantasyUi.Label(back.transform, "Text", "돌아가기", headingFont, Vector2.zero, new Vector2(210, 62), 27, FantasyUi.Ivory);
            selectedTitle = FantasyUi.Label(panel.transform, "SelectedTitle", "", headingFont, new Vector2(-40, -314), new Vector2(880, 48), 30, FantasyUi.Ivory, TextAlignmentOptions.Left);
            description = FantasyUi.Label(panel.transform, "Description", "", font, new Vector2(-40, -356), new Vector2(880, 38), 21, FantasyUi.Ivory, TextAlignmentOptions.Left);
            rewards = FantasyUi.Label(panel.transform, "Rewards", "", font, new Vector2(0, -408), new Vector2(1440, 32), 19, FantasyUi.Muted, TextAlignmentOptions.Left);
            enter = FantasyUi.Button(panel.transform, "Enter", new Vector2(600, -349), new Vector2(300, 82), new Color(0.44f, 0.18f, 0.035f), () => ConfirmSelection());
            FantasyUi.Label(enter.transform, "Text", "입장하기", headingFont, Vector2.zero, new Vector2(280, 74), 36, FantasyUi.Ivory);
            root.SetActive(false);
        }

        public void Show(IReadOnlyList<FieldPreset> presets, Action<FieldPreset> onChoose)
        {
            foreach (GameObject card in cards) { card.SetActive(false); UnityEngine.Object.Destroy(card); }
            cards.Clear(); frames.Clear(); choices = presets; choose = onChoose;
            float width = Mathf.Min(460, (1440f - Mathf.Max(0, presets.Count - 1) * 24) / Mathf.Max(1, presets.Count));
            float total = presets.Count * width + Mathf.Max(0, presets.Count - 1) * 24;
            for (int i = 0; i < presets.Count; i++) CreateCard(presets[i], i, width, -total * 0.5f + width * 0.5f + i * (width + 24));
            SelectedIndex = -1;
            enter.interactable = presets.Count > 0;
            if (presets.Count > 0) Select(0);
            else { selectedTitle.text = "선택 가능한 필드가 없습니다"; description.text = "돌아가서 다시 시도하세요"; rewards.text = ""; }
            root.SetActive(true);
        }

        public void Select(int index)
        {
            if (choices == null || index < 0 || index >= choices.Count) return;
            SelectedIndex = index;
            for (int i = 0; i < frames.Count; i++)
            {
                frames[i].Border = i == index ? FantasyUi.Ember : FantasyUi.Gold;
                frames[i].Thickness = i == index ? 5 : 2;
                frames[i].SetVerticesDirty();
            }
            FieldPreset preset = choices[index];
            selectedTitle.text = preset.Name; description.text = preset.Concept;
            rewards.text = string.Join("  ·  ", preset.Tags()) + "     |     지형은 매번 새로 생성됩니다";
        }

        public bool ConfirmSelection()
        {
            if (!IsOpen || choices == null || SelectedIndex < 0 || SelectedIndex >= choices.Count) return false;
            choose?.Invoke(choices[SelectedIndex]);
            return true;
        }

        public void Hide() => root.SetActive(false);

        private void CreateCard(FieldPreset preset, int index, float width, float x)
        {
            var button = FantasyUi.Button(cardRow, "Card-" + preset.Id, new Vector2(x, 0), new Vector2(width, 520), FantasyUi.Stone, () => Select(index));
            var frame = button.GetComponent<FantasyFrameGraphic>();
            frames.Add(frame); cards.Add(button.gameObject);
            string artwork = preset.Difficulty <= 1 ? "field-forest" : preset.Difficulty <= 2 ? "field-ruins" : "field-volcanic";
            FantasyUi.Art(button.transform, "RegionArt", FantasyUi.Illustration(artwork), new Vector2(0, 74), new Vector2(width - 16, 350));
            var number = FantasyUi.Frame(button.transform, "Number", new Vector2(-width * 0.5f + 36, 218), new Vector2(48, 42), FantasyUi.Stone, FantasyUi.Gold);
            FantasyUi.Label(number.transform, "Text", (index + 1).ToString(), headingFont, Vector2.zero, new Vector2(44, 38), 24, FantasyUi.Ivory);
            FantasyUi.Label(button.transform, "Name", preset.Name, headingFont, new Vector2(0, -138), new Vector2(width - 30, 62), width < 360 ? 31 : 38, FantasyUi.Ivory);
            FantasyUi.Label(button.transform, "Difficulty", "난이도 " + new string('★', preset.Difficulty) + new string('☆', 4 - preset.Difficulty), font,
                new Vector2(0, -188), new Vector2(width - 24, 34), 22, FantasyUi.Ember);
            FantasyUi.Label(button.transform, "Concept", preset.Concept, font, new Vector2(0, -228), new Vector2(width - 30, 44), 18, FantasyUi.Muted);
        }

        private TMP_FontAsset LoadFont(string path)
        {
            var source = Resources.Load<Font>(path);
            return source != null ? Track(TMP_FontAsset.CreateFontAsset(source)) : null;
        }

        private TMP_FontAsset Track(TMP_FontAsset asset)
        {
            if (asset != null)
                createdFonts.Add(asset);
            return asset;
        }

        private static TMP_FontAsset WithFallback(TMP_FontAsset asset, TMP_FontAsset fallback)
        {
            if (asset == null)
                return fallback;

            if (fallback != null)
                asset.fallbackFontAssetTable = new List<TMP_FontAsset> { fallback };
            return asset;
        }

        // 런타임에 만든 폰트 에셋과 아틀라스를 정리합니다.
        public void ReleaseFont()
        {
            foreach (TMP_FontAsset created in createdFonts)
            {
                foreach (Texture2D atlas in created.atlasTextures)
                    UnityEngine.Object.Destroy(atlas);

                UnityEngine.Object.Destroy(created.material);
                UnityEngine.Object.Destroy(created);
            }
            createdFonts.Clear();
        }
    }
}
