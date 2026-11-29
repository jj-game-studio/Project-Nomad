using System.Collections;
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
        public IEnumerator ParryTimingNormalAndSecondPhaseCueAlwaysPrecedesImpactByPointThree()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip(); scene.GodMode = true;
            scene.Player.GetComponent<Nomad.Player.PlayerMovement>().enabled = false;
            PlaceHero(boss.transform.position + boss.transform.forward * 5);
            var signal = boss.GetComponent<BossParrySignal>();
            for (int phase = 1; phase <= 2; phase++)
            {
                if (phase == 2)
                {
                    var hp = boss.GetComponent<Health>();
                    hp.TryApplyDamage(hp.CurrentHealth - hp.MaxHealth / 2, DamageKind.Fall);
                    yield return Wait(4.4f);
                    Assert.That(boss.BattlePhase, Is.EqualTo(2));
                }
                foreach (var pattern in new[] { DragonPattern.RadialFireballs, DragonPattern.BodySweep, DragonPattern.Circle })
                {
                    boss.BeginPattern(pattern);
                    Assert.That(signal.ImpactAt - signal.FlashAt, Is.EqualTo(0.3f).Within(0.0001f), phase + " / " + pattern);
                    float deadline = Time.time + 4;
                    while (signal.CueShownAt < 0 && Time.time < deadline) yield return null;
                    Assert.That(signal.CueShownAt, Is.GreaterThanOrEqualTo(0));
                    Assert.That(signal.ImpactAt - signal.CueShownAt, Is.InRange(0.27f, 0.31f), "실제 금빛 생성 시각");
                    boss.Stun(0.01f); yield return Wait(0.1f);
                }
            }
        }

        [UnityTest]
        public IEnumerator ParryTimingEnragedSignalsRetainPreviousPerPatternTiming()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip(); scene.GodMode = true;
            scene.EnterEnrage(); yield return Wait(4.4f);
            PlaceHero(boss.transform.position + boss.transform.forward * 5);
            var signal = boss.GetComponent<BossParrySignal>();
            foreach (var pattern in new[] { DragonPattern.RadialFireballs, DragonPattern.BodySweep, DragonPattern.Circle })
            {
                boss.BeginPattern(pattern);
                float expected = pattern == DragonPattern.RadialFireballs ? 0.95f : pattern == DragonPattern.BodySweep ? 0.65f : boss.LeapDuration * 0.55f;
                Assert.That(signal.ImpactAt - signal.FlashAt, Is.EqualTo(expected).Within(0.0001f), pattern.ToString());
                boss.Stun(0.01f); yield return Wait(0.1f);
            }
        }

        [UnityTest]
        public IEnumerator ParryTimingPushIsWiderLongerAndHasShorterTellForBothColors()
        {
            var boss = scene.Boss; boss.GetComponent<BossArrival>().Skip(); scene.GodMode = true;
            PlaceHero(boss.transform.position + boss.transform.forward * 5);
            foreach (var pattern in new[] { DragonPattern.BodySweep, DragonPattern.RedSweep })
            {
                boss.BeginPattern(pattern);
                Assert.That(boss.Remaining, Is.InRange(1.1f, 1.2f));
                var attack = boss.Effects.GetComponentInChildren<BossHazard>();
                Vector3 center = attack.transform.position;
                Vector3 edge = Quaternion.AngleAxis(45, Vector3.up) * attack.transform.forward * 7;
                Assert.That(attack.Contains(center + edge), Is.True, "기존 70도/6m 바깥까지 확대");
                Assert.That(attack.Contains(center + Quaternion.AngleAxis(55, Vector3.up) * attack.transform.forward * 7), Is.False);
                Assert.That(attack.Contains(center + attack.transform.forward * 7.8f), Is.False);
                boss.Stun(0.01f); yield return Wait(0.1f);
            }
        }
    }
}
