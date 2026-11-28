using Nomad.Combat;
using Nomad.Equipment;
using UnityEngine;

namespace Nomad.Monsters.Demo
{
    // 원거리 추적탄이 누구를 노리는지 발사 전까지 표시합니다.
    public sealed class BossTargetMarker : MonoBehaviour
    {
        private Health target;
        private BossArena arena;
        private float until;
        private LineRenderer line;

        public static void Create(Transform parent, Health target, BossArena arena, float warning)
        {
            var marker = new GameObject("Tracking meteor target").AddComponent<BossTargetMarker>();
            marker.transform.SetParent(parent, false);
            marker.target = target; marker.arena = arena; marker.until = Time.time + warning;
            marker.line = marker.gameObject.AddComponent<LineRenderer>();
            marker.line.sharedMaterial = WeaponVfx.Plain;
            marker.line.widthMultiplier = 0.12f;
            marker.line.positionCount = 17;
            marker.line.loop = true;
            marker.line.startColor = marker.line.endColor = new Color(1, 0.75f, 0.05f);
        }

        private void Update()
        {
            if (target == null || target.IsDead || Time.time >= until) { Destroy(gameObject); return; }
            for (int i = 0; i < line.positionCount; i++)
            {
                float angle = i * Mathf.PI * 2 / line.positionCount;
                float radius = i % 4 == 0 ? 1.25f : 0.85f;
                Vector3 point = target.transform.position + new Vector3(Mathf.Sin(angle), 0, Mathf.Cos(angle)) * radius;
                point.y = arena.GroundHeight(point) + 0.35f;
                line.SetPosition(i, point);
            }
        }
    }
}
