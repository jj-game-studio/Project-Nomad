using System.Collections;
using System.Linq;
using Nomad.Combat;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.TestTools;

namespace Nomad.Monsters.Tests
{
    public sealed class FieldHealthUiTests
    {
        [UnityTest]
        public IEnumerator FieldDamageTrailCatchesUpAndHealingDoesNotLeaveAnOldTrail()
        {
            var root = new GameObject("Field monster UI test");
            var health = root.AddComponent<Health>(); root.AddComponent<MonsterIdentity>().Configure(MonsterRank.Elite);
            var bar = root.AddComponent<SegmentedHealthBar>();
            health.TryApplyDamage(20); yield return new WaitForSeconds(0.1f);
            float ratio = (float)health.CurrentHealth / health.MaxHealth;
            Assert.That(bar.DamageTrailRatio, Is.GreaterThan(ratio));
            yield return new WaitForSeconds(1);
            Assert.That(bar.DamageTrailRatio, Is.EqualTo(ratio).Within(0.001f));
            health.Heal(10); yield return null;
            Assert.That(bar.DamageTrailRatio, Is.EqualTo((float)health.CurrentHealth / health.MaxHealth));
            Object.Destroy(root); yield return null;
        }

        [UnityTest]
        public IEnumerator ActualMouseRayTargetsOneMonsterAndDeadOrHiddenBarsAreNotSelected()
        {
            var cameraRoot = new GameObject("UI ray camera"); var camera = cameraRoot.AddComponent<Camera>(); cameraRoot.tag = "MainCamera";
            var previousCameras = Object.FindObjectsByType<Camera>(FindObjectsSortMode.None).Select(c => (Camera: c, Tag: c.tag)).ToArray();
            foreach (var other in previousCameras) if (other.Camera != camera && other.Tag == "MainCamera") other.Camera.tag = "Untagged";
            Vector3 center = new Vector3(1000, 1000, 1000);
            camera.transform.position = center + new Vector3(0, 0, -6); camera.transform.LookAt(center);
            var root = GameObject.CreatePrimitive(PrimitiveType.Cube); var hp = root.AddComponent<Health>();
            root.AddComponent<MonsterIdentity>().Configure(MonsterRank.Normal); var bar = root.AddComponent<SegmentedHealthBar>();
            root.transform.position = center;
            Mouse previous = Mouse.current; Mouse mouse = InputSystem.AddDevice<Mouse>(); mouse.MakeCurrent();
            bool background = Application.runInBackground;
            var inputBackground = InputSystem.settings.backgroundBehavior;
            var editorInput = InputSystem.settings.editorInputBehaviorInPlayMode;
            Application.runInBackground = true;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            InputSystem.EnableDevice(mouse);
            try
            {
                yield return null; // 카메라의 첫 화면 영역이 정해진 뒤 포인터를 투영합니다.
                Physics.SyncTransforms(); InputSystem.QueueStateEvent(mouse, new MouseState { position = camera.WorldToScreenPoint(center) });
                yield return null; yield return null;
                Assert.That(Camera.main, Is.SameAs(camera), "테스트 주 카메라");
                Assert.That(Mouse.current, Is.SameAs(mouse), "테스트 포인터 장치");
                Assert.That(Physics.Raycast(camera.ScreenPointToRay(mouse.position.ReadValue()), out var hovered, 500), Is.True,
                    "화면 포인터의 실제 광선 " + mouse.position.ReadValue() + " center=" + camera.WorldToScreenPoint(center));
                Assert.That(hovered.collider.gameObject, Is.SameAs(root));
                Assert.That(bar.IsTargeted, Is.True);
                bar.enabled = false; Assert.That(bar.IsTargeted, Is.False);
                bar.enabled = true; hp.TryApplyDamage(10000); Assert.That(bar.IsTargeted, Is.False);
            }
            finally
            {
                InputSystem.RemoveDevice(mouse); previous?.MakeCurrent();
                Application.runInBackground = background;
                InputSystem.settings.backgroundBehavior = inputBackground;
                InputSystem.settings.editorInputBehaviorInPlayMode = editorInput;
                foreach (var other in previousCameras) if (other.Camera != null && other.Camera != camera) other.Camera.tag = other.Tag;
                Object.Destroy(root); Object.Destroy(cameraRoot);
            }
            yield return null;
        }
    }
}
