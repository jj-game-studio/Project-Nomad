using UnityEngine;

namespace Nomad.Monsters.Demo
{
    public sealed partial class DragonBossCombat
    {
        public bool AutomaticPressure { get; set; } = true;
        private float nextCloseMeteor, nextLava;
        public const float CloseMeteorInterval = 7, LavaInterval = 7;

        private void TickDistancePressure()
        {
            if (!AutomaticPressure || Phase == DragonPhase.Stunned) return;
            if (Time.time >= nextCloseMeteor)
            {
                nextCloseMeteor = Time.time + CloseMeteorInterval;
                DropCloseMeteors();
            }
            if (GetComponent<BossArmor>().BreakCount > 0 && Time.time >= nextLava)
            {
                nextLava = Time.time + LavaInterval;
                PrepareLavaEruption(Tuning.LavaEruptionWarning);
            }
        }

        public void DropCloseMeteors()
        {
            if (health == null || health.IsDead || !Introduced || !PlayerInside || EnrageTransitioning) return;
            for (int i = 0; i < 2; i++)
            {
                Vector3 heading = Quaternion.Euler(0, Random.Range(-65, 65) + i * 180, 0) * direction;
                if (heading.sqrMagnitude < 0.1f) heading = transform.forward;
                Vector3 point = ClampPoint(transform.position + heading * Random.Range(4.5f, 6.5f));
                const float warning = 1.1f;
                var hazard = BossHazard.Create(background, transform, point, Quaternion.identity, target,
                    1.7f, 360, warning, 0.15f, ScaleDamage(20));
                hazard.GroundHeight = arena.GroundHeight;
                hazard.EmitsFlame = false;
                hazard.HighlightActive = true;
                BossFireball.Launch(background, transform, target, point + Vector3.up * 14,
                    point, warning, false, damage: 0, radius: 1.1f);
            }
        }
    }
}
