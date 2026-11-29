using UnityEngine;

namespace Nomad.Monsters.Demo
{
    public sealed partial class DragonBossCombat
    {
        public const float BackgroundSpacing = 2.4f;
        public float BackgroundNextAt { get; private set; }
        public float ActionProgress => Mathf.Clamp01((Time.time - phaseStarted) / Mathf.Max(0.01f, phaseDuration));
        public bool BackgroundHazardsAllowed => Phase == DragonPhase.Recovery ||
            (Phase == DragonPhase.Active && (Pattern == DragonPattern.Rain || Pattern == DragonPattern.Breath));

        private void ReserveBackgroundAttack() => BackgroundNextAt = Time.time + Mathf.Max(BackgroundSpacing, Tuning.BackgroundSpacingSeconds);

        // 플레이어가 보스 쪽으로 구르거나 접근할 길과 이미 예고된 지점을 비워 둡니다.
        public bool IsSafeBackgroundPoint(Vector3 point, float radius)
        {
            Vector3 playerOffset = Vector3.ProjectOnPlane(target.transform.position - transform.position, Vector3.up);
            Vector3 offset = Vector3.ProjectOnPlane(point - transform.position, Vector3.up);
            if (Vector3.ProjectOnPlane(point - target.transform.position, Vector3.up).magnitude < radius + 1.8f) return false;
            if (playerOffset.magnitude > 1 && Vector3.Angle(offset, playerOffset) < 25) return false;

            foreach (var attack in arena.GetComponentsInChildren<BossHazard>())
                if (attack.Secondary && Vector3.ProjectOnPlane(point - attack.transform.position, Vector3.up).magnitude < radius + attack.Radius + 0.6f)
                    return false;
            return true;
        }
    }
}
