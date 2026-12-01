using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

namespace Nomad.Game.Tests
{
    public sealed class FieldUiArtTests
    {
        private GameObject host;
        private FieldSelectView select;
        private RegionTransitionView transition;
        private GameManager integrationManager;
        private HashSet<Scene> existingScenes;
        private Scene previousScene;

        [SetUp]
        public void Setup() { host = new GameObject("UI test host"); }

        [UnityTearDown]
        public IEnumerator Cleanup()
        {
            select?.ReleaseFont(); transition?.ReleaseFont();
            Object.Destroy(host); yield return null;
            if (integrationManager != null) { Object.Destroy(integrationManager.gameObject); yield return null; }
            if (existingScenes != null)
            {
                if (previousScene.IsValid() && previousScene.isLoaded) SceneManager.SetActiveScene(previousScene);
                for (int i = SceneManager.sceneCount - 1; i >= 0; i--)
                {
                    Scene scene = SceneManager.GetSceneAt(i);
                    if (!existingScenes.Contains(scene)) yield return SceneManager.UnloadSceneAsync(scene);
                }
            }
        }

        [Test]
        public void ArtworkIsImportedAsRuntimeSprites()
        {
            foreach (string name in new[] { "loading-illustration", "field-forest", "field-ruins", "field-volcanic" })
            {
                var sprite = FantasyUi.Illustration(name);
                Assert.That(sprite, Is.Not.Null, name);
                Assert.That(sprite.rect.width, Is.GreaterThan(1000));
            }
        }

        [UnityTest]
        public IEnumerator CardClickSelectsAndEntryConfirmsExactlyOneExistingPreset()
        {
            FieldPreset chosen = null; int count = 0;
            select = new FieldSelectView(host.transform, () => select.Hide());
            var presets = FieldPreset.All.Take(4).ToArray();
            select.Show(presets, p => { chosen = p; count++; select.Hide(); });
            yield return null;
            host.transform.Find("FieldSelect/Panel/Cards/Card-" + presets[2].Id).GetComponent<Button>().onClick.Invoke();
            Assert.That(select.SelectedIndex, Is.EqualTo(2));
            Assert.That(chosen, Is.Null, "선택만으로 출발하지 않음");
            host.transform.Find("FieldSelect/Panel/Enter").GetComponent<Button>().onClick.Invoke();
            Assert.That(chosen, Is.SameAs(presets[2]));
            Assert.That(select.ConfirmSelection(), Is.False);
            Assert.That(count, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ThreeAndFourCardsStayWithinPanelAndKeepTheirArtwork()
        {
            select = new FieldSelectView(host.transform, () => select.Hide());
            foreach (int count in new[] { 3, 4 })
            {
                select.Show(FieldPreset.All.Take(count).ToArray(), _ => {});
                yield return null; Canvas.ForceUpdateCanvases();
                var panel = (RectTransform)host.transform.Find("FieldSelect/Panel");
                var cards = panel.Find("Cards").GetComponentsInChildren<Button>();
                Assert.That(cards.Length, Is.EqualTo(count));
                foreach (var card in cards)
                {
                    Assert.That(card.GetComponent<CanvasRenderer>(), Is.Not.Null, "프레임 렌더러");
                    Assert.That(card.GetComponent<CanvasRenderer>().GetMesh().vertexCount, Is.GreaterThan(0), "보이는 프레임 메시");
                    Vector3[] corners = new Vector3[4]; ((RectTransform)card.transform).GetWorldCorners(corners);
                    foreach (Vector3 corner in corners) Assert.That(panel.rect.Contains(panel.InverseTransformPoint(corner)), Is.True);
                    Assert.That(card.transform.Find("RegionArt/Illustration").GetComponent<Image>().sprite, Is.Not.Null);
                }
            }
        }

        [UnityTest]
        public IEnumerator CancelAndEmptyChoicesNeverEnterAField()
        {
            int cancelled = 0, chosen = 0;
            select = new FieldSelectView(host.transform, () => { cancelled++; select.Hide(); });
            select.Show(FieldPreset.All.Take(3).ToArray(), _ => chosen++);
            host.transform.Find("FieldSelect/Panel/Close").GetComponent<Button>().onClick.Invoke();
            Assert.That(cancelled, Is.EqualTo(1)); Assert.That(chosen, Is.Zero);
            select.Show(new FieldPreset[0], _ => chosen++);
            Assert.That(host.transform.Find("FieldSelect/Panel/Enter").GetComponent<Button>().interactable, Is.False);
            Assert.That(select.ConfirmSelection(), Is.False);
            yield return null;
        }

        [UnityTest]
        public IEnumerator LoadingArtAndProgressRespectFadeAndFailureFlow()
        {
            transition = new RegionTransitionView(host.transform);
            transition.Show();
            var root = host.transform.Find("RegionTransition");
            Assert.That(root.Find("Message").gameObject.activeSelf, Is.False);
            Assert.That(root.Find("LoadingDetails").gameObject.activeSelf, Is.False);
            yield return transition.FadeTo(1, 0.02f);
            transition.ShowDestination("Field", "버려진 외곽");
            transition.SetProgress(0.4f, "지형 준비");
            Assert.That(transition.Progress, Is.EqualTo(0.4f));
            Assert.That(root.Find("LoadingDetails/ProgressTrack/ProgressFill").GetComponent<RectTransform>().sizeDelta.x, Is.EqualTo(641.6f).Within(0.1f));
            Assert.That(root.Find("LoadingIllustration/Illustration").GetComponent<Image>().sprite, Is.Not.Null);
            transition.ShowFieldFailure();
            Assert.That(root.Find("Message").gameObject.activeSelf, Is.True);
            transition.Hide();
            Assert.That(root.gameObject.activeSelf, Is.False);
            Assert.That(root.GetComponent<CanvasGroup>().blocksRaycasts, Is.False);
        }

#if UNITY_EDITOR
        [UnityTest]
        public IEnumerator ActualNumberThenEnterChoosesAndLoadsThatFieldWithTimeRestored()
        {
            previousScene = SceneManager.GetActiveScene();
            existingScenes = new HashSet<Scene>(Enumerable.Range(0, SceneManager.sceneCount).Select(SceneManager.GetSceneAt));
            yield return UnityEditor.SceneManagement.EditorSceneManager.LoadSceneAsyncInPlayMode("Assets/Nomad/Game/Game.unity", new LoadSceneParameters(LoadSceneMode.Additive));
            float until = Time.realtimeSinceStartup + 90;
            while ((GameManager.Instance == null || GameManager.Instance.IsLoading || GameManager.Instance.CurrentRegion.name != "Village") && Time.realtimeSinceStartup < until) yield return null;
            integrationManager = GameManager.Instance;
            Assert.That(integrationManager, Is.Not.Null);
            Assert.That(integrationManager.CurrentRegion.name, Is.EqualTo("Village"));
            Keyboard previous = Keyboard.current; var keyboard = InputSystem.AddDevice<Keyboard>();
            var background = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            keyboard.MakeCurrent(); InputSystem.EnableDevice(keyboard);
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            try
            {
                integrationManager.OpenFieldSelect("Field");
                FieldPreset expected = integrationManager.FieldChoices[1];
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Digit2)); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState()); yield return null;
                Assert.That(integrationManager.IsChoosingField, Is.True, "숫자 선택만으로 지역 이동하지 않음");
                InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.Enter)); yield return null;
                InputSystem.QueueStateEvent(keyboard, new KeyboardState());
                Assert.That(integrationManager.SelectedField, Is.SameAs(expected));
                Assert.That(Time.timeScale, Is.EqualTo(1));
                while (integrationManager.IsLoading && Time.realtimeSinceStartup < until) yield return null;
                Assert.That(integrationManager.CurrentRegion.name, Is.EqualTo("Field"));
                Assert.That(integrationManager.Player.activeInHierarchy, Is.True);
            }
            finally
            {
                InputSystem.RemoveDevice(keyboard); previous?.MakeCurrent();
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                Time.timeScale = 1;
            }
        }
#endif
    }
}
