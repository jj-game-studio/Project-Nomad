using System.Collections;
using System.Linq;
using Nomad.Combat;
using Nomad.Monsters.Demo;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace Nomad.Tests
{
    public sealed partial class BossArrivalSceneTests
    {
        [UnityTest]
        public IEnumerator ReadabilityCriticalTellsDeferBackgroundAndDueAttacksAreSpaced()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip(); scene.GodMode = true;
            boss.AutomaticPressure = true; boss.AutomaticRockfall = true;
            SetBossClock("nextCloseMeteor", Time.time - 1);
            SetBossClock("nextLava", Time.time - 1);
            SetBossClock("nextRockfall", Time.time - 1);
            boss.BeginPattern(DragonPattern.Circle);
            yield return Wait(0.8f);
            Assert.That(boss.BackgroundHazardsAllowed, Is.False);
            Assert.That(scene.Arena.GetComponentsInChildren<BossHazard>().Any(h => h.Secondary), Is.False);
            boss.BeginPattern(DragonPattern.Rain);
            while (boss.Phase != DragonPhase.Active) yield return null;
            yield return null;
            Assert.That(boss.BackgroundNextAt, Is.GreaterThan(Time.time + 2));
            Assert.That(boss.PendingRocks, Is.Zero, "동시에 만료되어도 낙석까지 함께 시작하지 않음");
            Assert.That(scene.Arena.GetComponentsInChildren<BossHazard>().Count(h => h.Secondary), Is.InRange(1, 2));
        }

        [UnityTest]
        public IEnumerator ReadabilityBackgroundPointsLeaveApproachCorridorAndDoNotOverlap()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            PlaceHero(boss.transform.position + Vector3.forward * 9);
            Assert.That(boss.IsSafeBackgroundPoint(boss.transform.position + Vector3.forward * 6, 1.7f), Is.False);
            Assert.That(boss.IsSafeBackgroundPoint(scene.Player.transform.position, 1.7f), Is.False);
            Assert.That(boss.IsSafeBackgroundPoint(boss.transform.position - Vector3.forward * 6, 1.7f), Is.True);
            boss.DropCloseMeteors();
            yield return null;
            var hazards = scene.Arena.GetComponentsInChildren<BossHazard>().Where(h => h.Secondary).ToArray();
            Assert.That(hazards.Length, Is.EqualTo(2));
            Assert.That(Vector3.Distance(hazards[0].transform.position, hazards[1].transform.position), Is.GreaterThan(4));
            foreach (var attack in hazards)
                Assert.That(Vector3.Angle(Vector3.ProjectOnPlane(attack.transform.position - boss.transform.position, Vector3.up), Vector3.forward), Is.GreaterThanOrEqualTo(25));
        }

        [UnityTest]
        public IEnumerator ReadabilityRoarCancelsAlreadyFallingHazardsAndResetsPressureTimers()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip(); scene.GodMode = true;
            boss.DropCloseMeteors(); boss.DropRocks();
            Assert.That(scene.Arena.GetComponentsInChildren<BossFireball>().Length, Is.GreaterThan(0));
            Health hp = boss.GetComponent<Health>();
            hp.TryApplyDamage(hp.CurrentHealth - hp.MaxHealth / 2, DamageKind.Fall);
            yield return null; yield return null;
            Assert.That(boss.EnrageTransitioning, Is.True);
            Assert.That(scene.Arena.GetComponentsInChildren<BossFireball>().Length, Is.Zero);
            Assert.That(scene.Arena.GetComponentsInChildren<BossFallingRock>().Length, Is.Zero);
            yield return Wait(4.4f);
            Assert.That(boss.BackgroundNextAt, Is.GreaterThan(Time.time + 1));
        }

        [UnityTest]
        public IEnumerator ReadabilityPrimaryWarningStaysStrongerThanBackgroundOnUnevenGround()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip();
            Vector3 point = scene.Arena.GroundPoint(boss.transform.position + Vector3.right * 10);
            var primary = BossHazard.Create(boss.Effects, boss.transform, point, Quaternion.identity,
                scene.Player.GetComponent<Health>(), 3, 360, 3, 0.1f, 0);
            var secondary = BossHazard.Create(boss.Effects, boss.transform, point + Vector3.right * 7, Quaternion.identity,
                scene.Player.GetComponent<Health>(), 3, 360, 3, 0.1f, 0);
            primary.GroundHeight = secondary.GroundHeight = scene.Arena.GroundHeight;
            secondary.Secondary = true;
            yield return null;
            Assert.That(primary.GetComponentInChildren<LineRenderer>().widthMultiplier,
                Is.GreaterThan(secondary.GetComponentInChildren<LineRenderer>().widthMultiplier));
            var block = new MaterialPropertyBlock();
            primary.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(block); float strong = block.GetColor("_BaseColor").a;
            secondary.GetComponentInChildren<MeshRenderer>().GetPropertyBlock(block);
            Assert.That(block.GetColor("_BaseColor").a, Is.LessThan(strong));
            foreach (var filter in primary.GetComponentsInChildren<MeshFilter>())
            foreach (Vector3 vertex in filter.sharedMesh.vertices)
            {
                Vector3 world = filter.transform.TransformPoint(vertex);
                Assert.That(world.y - scene.Arena.GroundHeight(world), Is.GreaterThan(0.23f));
            }
        }

        [UnityTest]
        public IEnumerator ReadabilityParryUsesDistinctChimeAndReleasesItsClip()
        {
            BossJustGuardVfx.Success(scene.Player.transform, scene.Player.transform.position + Vector3.up);
            yield return null;
            var chime = Object.FindFirstObjectByType<BossGuardChime>();
            Assert.That(chime, Is.Not.Null);
            Assert.That(chime.GetComponent<AudioSource>().isPlaying, Is.True);
            Assert.That(Object.FindObjectsByType<AudioClip>(FindObjectsSortMode.None).Any(c => c.name == "Just guard clear metallic accent"), Is.True);
            yield return Wait(0.5f);
            Assert.That(Object.FindFirstObjectByType<BossGuardChime>(), Is.Null);
        }
    }
}
