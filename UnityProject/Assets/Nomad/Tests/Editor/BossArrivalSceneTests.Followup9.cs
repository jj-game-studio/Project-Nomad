using System.Collections;
using System.Linq;
using System.Reflection;
using Nomad.Combat;
using Nomad.Monsters.Demo;
using Nomad.Player;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Nomad.Tests
{
    public sealed partial class BossArrivalSceneTests
    {
        private void SetBossClock(string field, float value) => typeof(DragonBossCombat)
            .GetField(field, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(scene.Boss, value);

        [UnityTest]
        public IEnumerator Followup9RainIsHalfLengthAndExcludedForTwentyTwoSeconds()
        {
            var boss = scene.Boss;
            boss.GetComponent<BossArrival>().Skip();
            scene.GodMode = true; // 검사 중 사망으로 조우가 조기 종료되는 것을 방지합니다.
            PlaceHero(boss.transform.position - Vector3.forward * 5);
            boss.BeginPattern(DragonPattern.Rain);
            while (boss.Phase != DragonPhase.Active) yield return null;
            float started = Time.time;
            while (boss.Phase == DragonPhase.Active && Time.time - started < 5) yield return null;
            Assert.That(Time.time - started, Is.InRange(3.2f, 3.6f));
            Assert.That(boss.RainProjectilesSpawned, Is.EqualTo(24));
            boss.BeginPattern(DragonPattern.InnerBlast);
            for (int i = 0; i < 500; i++) Assert.That(boss.ChooseNextPattern(5), Is.Not.EqualTo(DragonPattern.Rain));
            SetBossClock("nextRainPattern", Time.time - 1);
            Assert.That(Enumerable.Range(0, 500).Any(_ => boss.ChooseNextPattern(5) == DragonPattern.Rain), Is.True);
        }

        [UnityTest]
        public IEnumerator Followup9PushHasLongTellAndOnlyHitsShortForwardSector()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            scene.Player.GetComponent<PlayerMovement>().enabled = false;
            PlaceHero(boss.transform.position + Vector3.forward * 5);
            boss.BeginPattern(DragonPattern.BodySweep);
            Assert.That(boss.Remaining, Is.GreaterThanOrEqualTo(1.6f));
            var attack = boss.Effects.GetComponentInChildren<BossHazard>();
            Assert.That(attack.Contains(boss.transform.position + Vector3.forward * 5), Is.True);
            Assert.That(attack.Contains(boss.transform.position - Vector3.forward * 5), Is.False);
            Assert.That(attack.Contains(boss.transform.position + Vector3.right * 5), Is.False);
            Assert.That(attack.Contains(boss.transform.position + Vector3.forward * 8), Is.False);
            yield return Wait(0.7f);
            PlaceHero(boss.transform.position + Vector3.right * 5);
            scene.GodMode = false; var hp = scene.Player.GetComponent<Health>(); hp.IsCombatImmune = false;
            int before = hp.CurrentHealth;
            yield return Wait(1.5f);
            Assert.That(hp.CurrentHealth, Is.EqualTo(before), "전조를 보고 옆으로 빠지면 피해 없음");
        }

        [UnityTest]
        public IEnumerator Followup9CloseMeteorsReplaceOrbitAndLandWithRealDamage()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            scene.Player.GetComponent<PlayerMovement>().enabled = false;
            Assert.That(scene.Arena.GetComponentInChildren<BossOrbitingFlames>(), Is.Null);
            boss.DropCloseMeteors();
            var attacks = scene.Arena.GetComponentsInChildren<BossHazard>();
            Assert.That(attacks.Length, Is.EqualTo(2));
            Assert.That(scene.Arena.GetComponentsInChildren<BossFireball>().Count(b => b.IsMeteor), Is.EqualTo(2));
            foreach (var attack in attacks)
                Assert.That(Vector3.ProjectOnPlane(attack.transform.position - boss.transform.position, Vector3.up).magnitude, Is.InRange(4.4f, 6.6f));
            PlaceHero(attacks[0].transform.position);
            scene.GodMode = false; var hp = scene.Player.GetComponent<Health>(); hp.IsCombatImmune = false;
            scene.Player.GetComponent<Nomad.Equipment.PlayerStats>().RandomSource = () => 0.99f;
            int before = hp.CurrentHealth;
            yield return Wait(1.35f);
            Assert.That(hp.CurrentHealth, Is.LessThan(before));
        }

        [UnityTest]
        public IEnumerator Followup9LavaContinuesAtMiddleRangeWithoutReplacingCurrentAttack()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            boss.GetComponent<BossArmor>().DamageArmor(BossArmor.DurabilityPerLayer);
            yield return Wait(3.4f);
            boss.AutomaticPressure = true;
            SetBossClock("nextCloseMeteor", Time.time + 100);
            SetBossClock("nextLava", Time.time - 1);
            boss.BeginPattern(DragonPattern.Rain);
            while (boss.Phase != DragonPhase.Active) yield return null;
            yield return null;
            var eruptions = boss.Effects.GetComponentsInChildren<BossLavaEruption>();
            Assert.That(eruptions.Length, Is.EqualTo(3));
            Assert.That(boss.Pattern, Is.EqualTo(DragonPattern.Rain));
            foreach (var eruption in eruptions)
                Assert.That(Vector3.ProjectOnPlane(eruption.transform.position - boss.transform.position, Vector3.up).magnitude, Is.InRange(8.49f, 14.01f));
            yield return Wait(1.7f);
            Assert.That(boss.Effects.GetComponentsInChildren<BossHazard>().Count(h => h.Active && h.Irregular), Is.EqualTo(3));
        }

        [UnityTest]
        public IEnumerator Followup9TrackingParryMeteorIsRangedOnlyAndMarksMovingTarget()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            PlaceHero(boss.transform.position - Vector3.forward * 5);
            int attacks = boss.AttacksStarted;
            boss.BeginPattern(DragonPattern.TrackingFireball);
            Assert.That(boss.AttacksStarted, Is.EqualTo(attacks));
            for (int i = 0; i < 300; i++) Assert.That(boss.ChooseNextPattern(5), Is.Not.EqualTo(DragonPattern.TrackingFireball));
            PlaceHero(boss.transform.position - Vector3.forward * 15);
            boss.BeginPattern(DragonPattern.TrackingFireball);
            yield return null;
            var marker = boss.Effects.GetComponentInChildren<BossTargetMarker>();
            Assert.That(marker, Is.Not.Null);
            PlaceHero(scene.Player.transform.position + Vector3.right * 3);
            yield return null;
            var line = marker.GetComponent<LineRenderer>();
            Assert.That(Vector3.ProjectOnPlane(line.GetPosition(0) - scene.Player.transform.position, Vector3.up).magnitude, Is.LessThan(1.3f));
            yield return Wait(boss.Remaining + 0.05f);
            Assert.That(boss.Effects.GetComponentInChildren<BossTargetMarker>(), Is.Null);
            Assert.That(boss.Effects.GetComponentsInChildren<BossFireball>().Count(b => b.Homing && b.Parryable), Is.EqualTo(1));
        }
    }
}
