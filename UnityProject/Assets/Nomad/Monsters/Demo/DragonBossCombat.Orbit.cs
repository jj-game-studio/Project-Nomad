using UnityEngine;

namespace Nomad.Monsters.Demo
{
    public sealed partial class DragonBossCombat
    {
        private void PrepareOrbit(float windup) => BossRingSequence.Create(effects, this, arena, target, windup);

        private void PrepareLavaEruption(float windup)
        {
            const int count = 3;
            var points = new System.Collections.Generic.List<Vector3>();
            for (int index = 0; index < count; index++)
            {
                Vector3 point = transform.position;
                for (int attempt = 0; attempt < 48; attempt++)
                {
                    point = ClampPoint(transform.position + Quaternion.Euler(0, Random.Range(0, 360), 0) * Vector3.forward * Random.Range(8.5f, 14));
                    float distance = Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude;
                    if (distance >= 8.5f && distance <= 14 && IsSafeBackgroundPoint(point, Tuning.LavaEruptionRadius) &&
                        !points.Exists(existing => Vector3.Distance(existing, point) < Tuning.LavaEruptionRadius * 2 + 0.5f)) break;
                }
                float spacing = Vector3.ProjectOnPlane(point - transform.position, Vector3.up).magnitude;
                if (spacing < 8.5f || spacing > 14 || !IsSafeBackgroundPoint(point, Tuning.LavaEruptionRadius) ||
                    points.Exists(existing => Vector3.Distance(existing, point) < Tuning.LavaEruptionRadius * 2 + 0.5f)) continue;
                points.Add(point);
                BossHazard eruption = Area(point, Tuning.LavaEruptionRadius, 360, windup, 0.55f, 26);
                eruption.EmitsFlame = false;
                eruption.Secondary = true;
                eruption.HideWarningWhileActive = true;
                BossLavaEruption.Create(effects, point, windup, Tuning.LavaEruptionRadius);
                BossHazard pool = Area(point, Tuning.LavaEruptionRadius, 360, windup + 0.65f, 5, 8);
                pool.WarningColor = Color.clear;
                pool.Secondary = true;
            }
        }
    }
}
